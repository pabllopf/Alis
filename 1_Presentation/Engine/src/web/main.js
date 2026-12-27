import { dotnet } from './_framework/dotnet.js';

const canvas = document.getElementById('canvas');
const loading = document.getElementById('loading');

function showError(error) {
    if (window.alisShowError) {
        window.alisShowError(error && (error.stack || error.message) || String(error));
    }
    if (loading) {
        loading.style.display = 'none';
    }
}

// ---------------------------------------------------------------------------
// Browser local project filesystem bridge (File System Access API + IndexedDB)
// ---------------------------------------------------------------------------
const AlisLocalFs = (() => {
    const supported = typeof window.showDirectoryPicker === 'function';
    const encoder = new TextEncoder();
    const decoder = new TextDecoder();
    const ignoredDirectories = new Set(['.git', 'bin', 'obj', 'node_modules']);
    const databaseName = 'alis-local-fs';
    const projectsStore = 'projects';
    const metaStore = 'meta';

    const state = {
        supported,
        busy: false,
        error: '',
        notice: '',
        pickCancelled: false,
        hasProject: false,
        id: '',
        name: '',
        permission: 'none',
        ready: false,
        revision: 0,
        handle: null,
        files: new Map(),
        sizes: new Map(),
        projects: []
    };

    let activeOperations = 0;
    let diskQueue = Promise.resolve();

    function beginOperation() {
        activeOperations++;
        state.busy = true;
    }

    function endOperation() {
        activeOperations = Math.max(0, activeOperations - 1);
        state.busy = activeOperations > 0;
    }

    function openDatabase() {
        if (!('indexedDB' in window)) {
            return Promise.reject(new Error('IndexedDB is unavailable in this browser.'));
        }
        return new Promise((resolve, reject) => {
            const request = indexedDB.open(databaseName, 1);
            request.onupgradeneeded = () => {
                const db = request.result;
                if (!db.objectStoreNames.contains(projectsStore)) {
                    db.createObjectStore(projectsStore);
                }
                if (!db.objectStoreNames.contains(metaStore)) {
                    db.createObjectStore(metaStore);
                }
            };
            request.onsuccess = () => resolve(request.result);
            request.onerror = () => reject(request.error || new Error('Could not open browser project storage.'));
        });
    }

    function idbGet(db, store, key) {
        return new Promise((resolve, reject) => {
            const request = db.transaction(store, 'readonly').objectStore(store).get(key);
            request.onsuccess = () => resolve(request.result);
            request.onerror = () => reject(request.error || new Error('IndexedDB read failed.'));
        });
    }

    function idbSet(db, store, key, value) {
        return new Promise((resolve, reject) => {
            const transaction = db.transaction(store, 'readwrite');
            transaction.objectStore(store).put(value, key);
            transaction.oncomplete = () => resolve();
            transaction.onerror = () => reject(transaction.error || new Error('IndexedDB write failed.'));
            transaction.onabort = () => reject(transaction.error || new Error('IndexedDB write aborted.'));
        });
    }

    function idbDelete(db, store, key) {
        return new Promise((resolve, reject) => {
            const transaction = db.transaction(store, 'readwrite');
            transaction.objectStore(store).delete(key);
            transaction.oncomplete = () => resolve();
            transaction.onerror = () => reject(transaction.error || new Error('IndexedDB delete failed.'));
        });
    }

    function idbEntries(db, store) {
        return new Promise((resolve, reject) => {
            const request = db.transaction(store, 'readonly').objectStore(store).openCursor();
            const entries = [];
            request.onsuccess = () => {
                const cursor = request.result;
                if (!cursor) {
                    resolve(entries);
                    return;
                }
                entries.push({ key: cursor.key, value: cursor.value });
                cursor.continue();
            };
            request.onerror = () => reject(request.error || new Error('IndexedDB list failed.'));
        });
    }

    function sanitize(value) {
        return String(value == null ? '' : value).replace(/[\t\r\n]+/g, ' ').trim();
    }

    function summarize(value, maxLength) {
        const text = sanitize(value);
        return text.length > maxLength ? text.substring(0, maxLength - 3) + '...' : text;
    }

    function normalizePath(path) {
        return String(path == null ? '' : path).replace(/\\/g, '/').replace(/^\/+/, '');
    }

    function bytesToBase64(bytes) {
        let binary = '';
        const chunk = 0x8000;
        for (let i = 0; i < bytes.length; i += chunk) {
            binary += String.fromCharCode.apply(null, bytes.subarray(i, i + chunk));
        }
        return btoa(binary);
    }

    function base64ToBytes(base64) {
        const binary = atob(base64 || '');
        const bytes = new Uint8Array(binary.length);
        for (let i = 0; i < binary.length; i++) {
            bytes[i] = binary.charCodeAt(i);
        }
        return bytes;
    }

    function splitRelativePath(path) {
        const parts = normalizePath(path).split('/').filter(Boolean);
        for (const part of parts) {
            if (part === '.' || part === '..') {
                return null;
            }
        }
        return parts;
    }

    async function preloadDirectory(handle) {
        const files = new Map();
        const sizes = new Map();
        const maxFiles = 20000;
        const maxFileBytes = 64 * 1024 * 1024;
        const maxTotalBytes = 256 * 1024 * 1024;
        const errors = [];
        let totalBytes = 0;

        async function walk(directory, prefix) {
            try {
                for await (const entry of directory.values()) {
                    if (files.size >= maxFiles || totalBytes >= maxTotalBytes) {
                        break;
                    }
                    if (entry.kind === 'directory') {
                        if (ignoredDirectories.has(entry.name)) {
                            continue;
                        }
                        await walk(entry, prefix + entry.name + '/');
                    } else if (entry.kind === 'file') {
                        try {
                            const file = await entry.getFile();
                            if (file.size > maxFileBytes || totalBytes + file.size > maxTotalBytes) {
                                continue;
                            }
                            const buffer = await file.arrayBuffer();
                            const relative = prefix + entry.name;
                            files.set(relative, new Uint8Array(buffer));
                            sizes.set(relative, file.size);
                            totalBytes += file.size;
                        } catch {
                            // Skip unreadable entries without blocking project access.
                        }
                    }
                }
            } catch (error) {
                if (errors.length < 8) {
                    errors.push((error && error.message ? error.message : String(error)) || 'Unreadable folder');
                }
            }
        }

        await walk(handle, '');
        state.files = files;
        state.sizes = sizes;
        state.revision++;
        if (errors.length > 0) {
            state.error = 'Some project files could not be read: ' + errors[0];
        }
    }

    async function writeFileToDisk(handle, path, bytes) {
        if (!handle) {
            throw new Error('No local project folder is open.');
        }
        const parts = splitRelativePath(path);
        if (!parts || parts.length === 0) {
            throw new Error('Invalid project file path: ' + path);
        }
        let directory = handle;
        for (let i = 0; i < parts.length - 1; i++) {
            directory = await directory.getDirectoryHandle(parts[i], { create: true });
        }
        const fileHandle = await directory.getFileHandle(parts[parts.length - 1], { create: true });
        const writable = await fileHandle.createWritable();
        try {
            await writable.write(bytes);
            await writable.close();
        } catch (error) {
            try {
                await writable.abort();
            } catch {
                // The writable stream may already be closed or aborted.
            }
            throw error;
        }
    }

    async function deleteFileFromDisk(handle, path) {
        if (!handle) {
            throw new Error('No local project folder is open.');
        }
        const parts = splitRelativePath(path);
        if (!parts || parts.length === 0) {
            return;
        }
        let directory = handle;
        for (let i = 0; i < parts.length - 1; i++) {
            directory = await directory.getDirectoryHandle(parts[i]);
        }
        await directory.removeEntry(parts[parts.length - 1]);
    }

    async function createDirectoryOnDisk(handle, path) {
        if (!handle) {
            throw new Error('No local project folder is open.');
        }
        const parts = splitRelativePath(path);
        if (!parts || parts.length === 0) {
            throw new Error('Invalid project folder path: ' + path);
        }
        let directory = handle;
        for (let i = 0; i < parts.length; i++) {
            directory = await directory.getDirectoryHandle(parts[i], { create: true });
        }
    }

    function enqueueDiskOperation(label, path, handle, operation, ignoreNotFound) {
        if (!handle) {
            state.error = 'No local project folder is open.';
            return false;
        }
        beginOperation();
        diskQueue = diskQueue
            .then(operation)
            .catch(error => {
                if (ignoreNotFound && error && error.name === 'NotFoundError') {
                    return;
                }
                state.error = 'Could not ' + label + ' ' + path + ': ' +
                    (error && error.message ? error.message : String(error));
            })
            .finally(() => {
                endOperation();
            });
        return true;
    }

    function queueWrite(path, bytes) {
        const handle = state.handle;
        enqueueDiskOperation('write', path, handle, () => writeFileToDisk(handle, path, bytes), false);
    }

    function queueDelete(path) {
        const handle = state.handle;
        enqueueDiskOperation('delete', path, handle, () => deleteFileFromDisk(handle, path), true);
    }

    function queueCreateDirectory(path) {
        const handle = state.handle;
        enqueueDiskOperation('create folder', path, handle, () => createDirectoryOnDisk(handle, path), false);
    }

    async function refreshProjects() {
        try {
            const db = await openDatabase();
            const entries = await idbEntries(db, projectsStore);
            const projects = [];
            for (const entry of entries) {
                const handle = entry.value;
                if (!handle) {
                    continue;
                }
                let permission = 'none';
                try {
                    permission = await handle.queryPermission({ mode: 'readwrite' });
                } catch {
                    permission = 'none';
                }
                projects.push({
                    id: String(entry.key),
                    name: handle.name || String(entry.key),
                    permission: permission || 'none',
                    active: String(entry.key) === state.id
                });
            }
            projects.sort((left, right) => left.name.localeCompare(right.name));
            state.projects = projects;
        } catch (error) {
            state.error = error && error.message ? error.message : String(error);
        }
    }

    async function activateHandle(handle, id, permission) {
        state.handle = handle;
        state.id = id;
        state.name = handle.name || id;
        state.hasProject = true;
        state.permission = permission || 'none';
        state.ready = false;
        state.files = new Map();
        state.sizes = new Map();
        if (state.permission === 'granted') {
            await preloadDirectory(handle);
            state.ready = true;
        }
        await refreshProjects();
    }

    async function pickProjectAsync() {
        try {
            if (!supported) {
                throw new Error('This browser does not support File System Access API directory pickers.');
            }
            const handle = await window.showDirectoryPicker({ mode: 'readwrite', id: 'alis-project' });
            let permission = await handle.queryPermission({ mode: 'readwrite' });
            if (permission !== 'granted') {
                try {
                    permission = await handle.requestPermission({ mode: 'readwrite' });
                } catch {
                    permission = await handle.queryPermission({ mode: 'readwrite' });
                }
            }
            if (permission !== 'granted') {
                throw new Error('Folder read/write permission was not granted.');
            }
            const id = handle.name || 'local-project';
            await activateHandle(handle, id, permission);
            try {
                const db = await openDatabase();
                await idbSet(db, projectsStore, id, handle);
                await idbSet(db, metaStore, 'active', id);
            } catch (persistError) {
                // The folder still works for this session even when IndexedDB persistence is unavailable.
                state.notice = 'Folder opened for this session, but it could not be remembered: ' +
                    (persistError && persistError.message ? persistError.message : String(persistError));
            }
            await refreshProjects();
            state.pickCancelled = false;
        } catch (error) {
            if (error && error.name === 'AbortError') {
                // The user closed the browser folder dialog: not an error condition.
                state.error = '';
                state.notice = 'Folder selection cancelled.';
                state.pickCancelled = true;
            } else {
                state.error = error && error.message ? error.message : String(error);
                state.notice = '';
                state.pickCancelled = false;
                if (error && error.name === 'SecurityError') {
                    showPickerOverlay();
                }
            }
        } finally {
            endOperation();
        }
    }

    function pickProject() {
        if (!supported) {
            state.error = 'This browser does not support File System Access API directory pickers.';
            state.notice = '';
            return 0;
        }
        beginOperation();
        state.error = '';
        state.notice = '';
        state.pickCancelled = false;
        pickProjectAsync();
        return 1;
    }

    function showPickerOverlay() {
        if (document.getElementById('alis-fs-picker')) {
            return;
        }
        const button = document.createElement('button');
        button.id = 'alis-fs-picker';
        button.textContent = 'Select local project folder';
        button.style.position = 'fixed';
        button.style.left = '50%';
        button.style.top = '18px';
        button.style.transform = 'translateX(-50%)';
        button.style.zIndex = '1000';
        button.style.padding = '10px 18px';
        button.style.background = '#3574f0';
        button.style.color = '#ffffff';
        button.style.border = '1px solid #5a8df5';
        button.style.borderRadius = '6px';
        button.style.font = '14px sans-serif';
        button.style.cursor = 'pointer';
        button.addEventListener('click', () => {
            button.remove();
            beginOperation();
            state.error = '';
            state.notice = '';
            state.pickCancelled = false;
            pickProjectAsync();
        });
        document.body.appendChild(button);
    }

    function requestPermission() {
        if (!state.handle) {
            state.error = 'No local project folder is selected.';
            return 0;
        }
        beginOperation();
        state.error = '';
        state.notice = '';
        state.pickCancelled = false;
        (async () => {
            try {
                const permission = await state.handle.requestPermission({ mode: 'readwrite' });
                state.permission = permission || 'denied';
                if (state.permission === 'granted') {
                    await preloadDirectory(state.handle);
                    state.ready = true;
                    state.notice = '';
                } else {
                    state.ready = false;
                    state.error = 'Permission to read/write this folder is required.';
                }
                await refreshProjects();
            } catch (error) {
                state.error = error && error.message ? error.message : String(error);
            } finally {
                endOperation();
            }
        })();
        return 1;
    }

    function openProject(id) {
        if (!id) {
            state.error = 'Project id is required.';
            return 0;
        }
        beginOperation();
        state.error = '';
        state.notice = '';
        state.pickCancelled = false;
        (async () => {
            try {
                const db = await openDatabase();
                const handle = await idbGet(db, projectsStore, id);
                if (!handle) {
                    throw new Error('Local project folder is not remembered: ' + id);
                }
                let permission = await handle.queryPermission({ mode: 'readwrite' });
                if (permission !== 'granted') {
                    try {
                        permission = await handle.requestPermission({ mode: 'readwrite' });
                    } catch {
                        permission = await handle.queryPermission({ mode: 'readwrite' });
                    }
                }
                await idbSet(db, metaStore, 'active', id);
                await activateHandle(handle, id, permission);
                if (permission !== 'granted') {
                    state.error = 'Permission to read/write this folder is required.';
                }
                state.notice = '';
            } catch (error) {
                state.error = error && error.message ? error.message : String(error);
            } finally {
                endOperation();
            }
        })();
        return 1;
    }

    function forgetProject(id) {
        if (!id) {
            return 0;
        }
        beginOperation();
        state.error = '';
        state.notice = '';
        state.pickCancelled = false;
        (async () => {
            try {
                const db = await openDatabase();
                await idbDelete(db, projectsStore, id);
                if (state.id === id) {
                    await idbDelete(db, metaStore, 'active');
                    state.handle = null;
                    state.id = '';
                    state.name = '';
                    state.hasProject = false;
                    state.ready = false;
                    state.permission = 'none';
                    state.files = new Map();
                    state.sizes = new Map();
                    state.revision++;
                }
                await refreshProjects();
                state.error = '';
                state.notice = '';
            } catch (error) {
                state.error = error && error.message ? error.message : String(error);
            } finally {
                endOperation();
            }
        })();
        return 1;
    }

    async function restore() {
        beginOperation();
        state.error = '';
        state.notice = '';
        state.pickCancelled = false;
        try {
            const db = await openDatabase();
            const activeId = await idbGet(db, metaStore, 'active');
            if (activeId) {
                const handle = await idbGet(db, projectsStore, activeId);
                if (handle) {
                    const permission = await handle.queryPermission({ mode: 'readwrite' });
                    await activateHandle(handle, activeId, permission);
                }
            }
            await refreshProjects();
            if (state.permission === 'granted' && state.handle) {
                state.ready = true;
            }
        } catch (error) {
            state.error = error && error.message ? error.message : String(error);
        } finally {
            endOperation();
        }
        return statusText();
    }

    function statusText() {
        const lines = [
            'supported=' + (state.supported ? '1' : '0'),
            'hasProject=' + (state.hasProject ? '1' : '0'),
            'ready=' + (state.ready ? '1' : '0'),
            'busy=' + (state.busy ? '1' : '0'),
            'id=' + sanitize(state.id),
            'name=' + sanitize(state.name),
            'permission=' + sanitize(state.permission),
            'error=' + summarize(state.error, 300),
            'notice=' + summarize(state.notice, 300),
            'pickCancelled=' + (state.pickCancelled ? '1' : '0'),
            'revision=' + state.revision
        ];
        for (const project of state.projects) {
            lines.push('project=' + sanitize(project.id) + '\t' + sanitize(project.name) + '\t' +
                sanitize(project.permission) + '\t' + (project.active ? '1' : '0'));
        }
        return lines.join('\n');
    }

    function projectPathForStorageKey(key) {
        if (!state.ready || !state.handle || !state.hasProject) {
            return null;
        }
        if (key.startsWith('script.')) {
            return normalizePath(key.substring('script.'.length));
        }
        if (key.startsWith('scene.')) {
            return 'Assets/Scenes/' + key.substring('scene.'.length) + '.scene.json';
        }
        if (key.startsWith('project.extensions.')) {
            return 'project.extensions.json';
        }
        if (key.startsWith('project.agent.')) {
            return 'project.agent.json';
        }
        return null;
    }

    function storageGet(key) {
        const path = projectPathForStorageKey(key);
        if (path === null) {
            return undefined;
        }
        const bytes = state.files.get(path);
        if (!bytes) {
            return null;
        }
        return decoder.decode(bytes);
    }

    function storageSet(key, value) {
        const path = projectPathForStorageKey(key);
        if (path === null) {
            return undefined;
        }
        const bytes = encoder.encode(String(value == null ? '' : value));
        state.files.set(path, bytes);
        state.sizes.set(path, bytes.length);
        state.revision++;
        queueWrite(path, bytes);
        return true;
    }

    function storageRemove(key) {
        const path = projectPathForStorageKey(key);
        if (path === null) {
            return undefined;
        }
        state.files.delete(path);
        state.sizes.delete(path);
        state.revision++;
        queueDelete(path);
        return true;
    }

    function storageKeys(prefix) {
        if (!state.ready || !state.handle || !state.hasProject) {
            return undefined;
        }
        if (prefix === 'script.') {
            const keys = [];
            for (const path of state.files.keys()) {
                if (path.toLowerCase().endsWith('.cs')) {
                    keys.push('script.' + path);
                }
            }
            keys.sort();
            return keys;
        }
        if (prefix === 'scene.') {
            const keys = [];
            const base = 'Assets/Scenes/';
            for (const path of state.files.keys()) {
                if (path.startsWith(base) && path.toLowerCase().endsWith('.scene.json')) {
                    const name = path.substring(base.length, path.length - '.scene.json'.length);
                    keys.push('scene.' + name);
                }
            }
            keys.sort();
            return keys;
        }
        if (prefix.startsWith('project.extensions.') || prefix.startsWith('project.agent.')) {
            return [];
        }
        return undefined;
    }

    function readText(path) {
        if (!state.ready) {
            return undefined;
        }
        const bytes = state.files.get(normalizePath(path));
        return bytes ? decoder.decode(bytes) : null;
    }

    function readBase64(path) {
        if (!state.ready) {
            return undefined;
        }
        const bytes = state.files.get(normalizePath(path));
        return bytes ? bytesToBase64(bytes) : null;
    }

    function writeText(path, content) {
        if (!state.ready || !state.handle) {
            return false;
        }
        const normalized = normalizePath(path);
        const bytes = encoder.encode(String(content == null ? '' : content));
        state.files.set(normalized, bytes);
        state.sizes.set(normalized, bytes.length);
        state.revision++;
        queueWrite(normalized, bytes);
        return true;
    }

    function deleteFile(path) {
        if (!state.ready || !state.handle) {
            return false;
        }
        const normalized = normalizePath(path);
        if (!state.files.has(normalized) && !state.sizes.has(normalized)) {
            return false;
        }
        state.files.delete(normalized);
        state.sizes.delete(normalized);
        state.revision++;
        queueDelete(normalized);
        return true;
    }

    function createDirectory(path) {
        if (!state.ready || !state.handle) {
            return false;
        }
        const normalized = normalizePath(path);
        if (!normalized) {
            return false;
        }
        state.revision++;
        queueCreateDirectory(normalized);
        return true;
    }

    function fileListText() {
        if (!state.ready) {
            return '';
        }
        const lines = [];
        for (const [path, bytes] of state.files.entries()) {
            lines.push(path + '\t' + String(bytes.length));
        }
        lines.sort();
        return lines.join('\n');
    }

    return {
        restore,
        isSupported: () => state.supported,
        statusText,
        pickProject,
        requestPermission,
        openProject,
        forgetProject,
        storageGet,
        storageSet,
        storageRemove,
        storageKeys,
        readText,
        readBase64,
        writeText,
        deleteFile,
        createDirectory,
        fileListText
    };
})();

window.alisLocalFs = AlisLocalFs;

async function boot() {
    if (!canvas) {
        throw new Error('The game canvas is missing from index.html');
    }

    canvas.addEventListener('contextmenu', event => event.preventDefault());

    await AlisLocalFs.restore();

    const runtime = await dotnet
        .withDiagnosticTracing(false)
        .withApplicationArgumentsFromQuery()
        .withModuleConfig({ canvas })
        .create();

    try {
        if (runtime.Module) {
            runtime.Module.canvas = canvas;
        }
    } catch {
        // Module is created lazily by some runtime revisions; the config above still carries the canvas.
    }

    // Keep keyboard focus on the canvas so game shortcuts reach the engine.
    canvas.addEventListener('pointerdown', () => canvas.focus());
    canvas.focus();

    const config = runtime.getConfig();
    const applicationArguments = new URLSearchParams(window.location.search).getAll('arg');
    await runtime.runMain(config.mainAssemblyName, applicationArguments);

    if (loading) {
        loading.style.display = 'none';
    }
}

boot().catch(showError);
