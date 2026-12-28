// Native Emscripten bridge for Alis.Core.Graphic web builds.
// Implements the functions called through EmscriptenWeb's P/Invoke table so the
// game can run inside a browser WebGL2 canvas without a separate JS library.

#include <emscripten.h>
#include <emscripten/html5.h>
#include <AL/al.h>
#include <AL/alc.h>

#include <stdint.h>
#include <stdlib.h>
#include <string.h>

static void (*g_onKeyDown)(int, int);
static void (*g_onKeyUp)(int, int);
static void (*g_onCharInput)(unsigned int);
static void (*g_onMouseMove)(int, int, int, int);
static void (*g_onMouseDown)(int, int, int, int, int);
static void (*g_onMouseUp)(int, int, int, int, int);
static void (*g_onMouseWheel)(int, int);
static void (*g_onGamepadConnect)(int);
static void (*g_onGamepadDisconnect)(int);
static void (*g_onWindowResize)(int, int);
static void (*g_onWindowClose)(void);
static void (*g_onWindowFocus)(int);

static int g_modifierFlags = 0;
static int g_windowWidth = 1280;
static int g_windowHeight = 720;

// Track WebGL context loss/restore on the game canvas. Calling preventDefault() on
// webglcontextlost is required for the browser to deliver webglcontextrestored.
EM_JS(void, alis_install_webgl_context_callbacks_js, (), {
    if (window.__alisWebGLContextHooksInstalled) return;
    window.__alisWebGLContextHooksInstalled = true;
    window.__alisWebGLContextLost = 0;
    window.__alisWebGLContextRestoreCount = 0;
    const attach = function (canvas) {
        if (!canvas) return false;
        if (canvas.__alisWebGLContextHooks) return true;
        canvas.__alisWebGLContextHooks = true;
        canvas.addEventListener('webglcontextlost', function (event) {
            if (event && event.preventDefault) event.preventDefault();
            window.__alisWebGLContextLost = 1;
        }, false);
        canvas.addEventListener('webglcontextrestored', function () {
            window.__alisWebGLContextLost = 0;
            window.__alisWebGLContextRestoreCount = (window.__alisWebGLContextRestoreCount || 0) + 1;
        }, false);
        return true;
    };
    if (!attach(document.getElementById('canvas')) && typeof MutationObserver !== 'undefined') {
        const observer = new MutationObserver(function () {
            if (attach(document.getElementById('canvas'))) observer.disconnect();
        });
        observer.observe(document.documentElement || document, { childList: true, subtree: true });
    }
});

EM_JS(int, alis_webgl_context_lost_js, (), {
    return window.__alisWebGLContextLost ? 1 : 0;
});

EM_JS(int, alis_webgl_context_restore_count_js, (), {
    return window.__alisWebGLContextRestoreCount || 0;
});

EM_JS(int, alis_get_connected_gamepads_js, (), {
    try {
        const pads = navigator.getGamepads ? navigator.getGamepads() : [];
        let count = 0;
        for (let i = 0; i < pads.length; i++) {
            if (pads[i] && pads[i].connected) count++;
        }
        const ptr = _malloc(4 + count * 4);
        if (!ptr) return 0;
        HEAP32[ptr >> 2] = count;
        let slot = 1;
        for (let i = 0; i < pads.length; i++) {
            if (pads[i] && pads[i].connected) HEAP32[(ptr >> 2) + slot++] = i;
        }
        return ptr;
    } catch (e) {
        return 0;
    }
});

EM_JS(int, alis_get_gamepad_axes_js, (int gamepadIndex), {
    try {
        const pads = navigator.getGamepads ? navigator.getGamepads() : [];
        const pad = pads[gamepadIndex];
        if (!pad || !pad.connected) return 0;
        const axes = pad.axes || [];
        const count = Math.min(axes.length, 32);
        const ptr = _malloc(4 + count * 4);
        if (!ptr) return 0;
        HEAP32[ptr >> 2] = count;
        for (let i = 0; i < count; i++) HEAPF32[(ptr >> 2) + 1 + i] = axes[i] || 0;
        return ptr;
    } catch (e) {
        return 0;
    }
});

EM_JS(int, alis_get_gamepad_buttons_js, (int gamepadIndex), {
    try {
        const pads = navigator.getGamepads ? navigator.getGamepads() : [];
        const pad = pads[gamepadIndex];
        if (!pad || !pad.connected) return 0;
        const buttons = pad.buttons || [];
        const count = Math.min(buttons.length, 64);
        const ptr = _malloc(4 + count * 4);
        if (!ptr) return 0;
        HEAP32[ptr >> 2] = count;
        for (let i = 0; i < count; i++) {
            const button = buttons[i];
            const pressed = typeof button === 'number' ? button > 0.5 : !!(button && button.pressed);
            HEAP32[(ptr >> 2) + 1 + i] = pressed ? 1 : 0;
        }
        return ptr;
    } catch (e) {
        return 0;
    }
});

EM_JS(void, alis_console_log, (const char* msg), {
    console.log(UTF8ToString(msg));
});

EM_JS(void, alis_console_warn, (const char* msg), {
    console.warn(UTF8ToString(msg));
});

EM_JS(void, alis_console_error, (const char* msg), {
    console.error(UTF8ToString(msg));
});

EM_JS(void, alis_set_title, (const char* title), {
    document.title = UTF8ToString(title);
});

EM_JS(void, alis_set_icon, (const char* iconPath), {
    const href = UTF8ToString(iconPath);
    let link = document.querySelector("link[rel~='icon']");
    if (!link) {
        link = document.createElement('link');
        link.rel = 'icon';
        document.head.appendChild(link);
    }
    link.href = href;
});

EM_JS(int, alis_open_url, (const char* url), {
    try {
        window.open(UTF8ToString(url), '_blank', 'noopener');
        return 1;
    } catch (e) {
        return 0;
    }
});

EM_JS(void, alis_show_canvas, (), {
    const canvas = document.getElementById('canvas');
    if (canvas) canvas.style.display = 'block';
    const loading = document.getElementById('loading');
    if (loading) loading.style.display = 'none';
});

EM_JS(void, alis_hide_canvas, (), {
    const canvas = document.getElementById('canvas');
    if (canvas) canvas.style.display = 'none';
});

EM_JS(void, alis_set_cursor_visible, (int visible), {
    const canvas = document.getElementById('canvas');
    if (canvas) canvas.style.cursor = visible ? 'default' : 'none';
});

EM_JS(void, alis_set_canvas_size, (int width, int height), {
    const canvas = document.getElementById('canvas');
    if (!canvas) return;
    const dpr = window.devicePixelRatio || 1;
    canvas.width = Math.max(1, Math.round(width * dpr));
    canvas.height = Math.max(1, Math.round(height * dpr));
    canvas.style.width = width + 'px';
    canvas.style.height = height + 'px';
    canvas.dataset.logicalWidth = String(width);
    canvas.dataset.logicalHeight = String(height);
});

EM_JS(int, alis_get_viewport_width, (), {
    return Math.max(1, Math.round(window.innerWidth || document.documentElement.clientWidth || 1));
});

EM_JS(int, alis_get_viewport_height, (), {
    return Math.max(1, Math.round(window.innerHeight || document.documentElement.clientHeight || 1));
});

EM_JS(void, alis_sync_canvas_to_viewport, (), {
    const canvas = document.getElementById('canvas');
    if (!canvas) return;
    const cssWidth = Math.max(1, Math.round(window.innerWidth || document.documentElement.clientWidth || 1));
    const cssHeight = Math.max(1, Math.round(window.innerHeight || document.documentElement.clientHeight || 1));
    const dpr = Math.max(0.5, Math.min(window.devicePixelRatio || 1, 2));
    const pixelWidth = Math.max(1, Math.round(cssWidth * dpr));
    const pixelHeight = Math.max(1, Math.round(cssHeight * dpr));
    if (canvas.width !== pixelWidth) canvas.width = pixelWidth;
    if (canvas.height !== pixelHeight) canvas.height = pixelHeight;
    const styleWidth = cssWidth + 'px';
    const styleHeight = cssHeight + 'px';
    if (canvas.style.width !== styleWidth) canvas.style.width = styleWidth;
    if (canvas.style.height !== styleHeight) canvas.style.height = styleHeight;
    canvas.dataset.logicalWidth = String(cssWidth);
    canvas.dataset.logicalHeight = String(cssHeight);
    canvas.dataset.pixelWidth = String(pixelWidth);
    canvas.dataset.pixelHeight = String(pixelHeight);
});

EM_JS(int, alis_get_canvas_pixel_width, (), {
    const canvas = document.getElementById('canvas');
    return canvas ? Math.max(1, canvas.width) : 1;
});

EM_JS(int, alis_get_canvas_pixel_height, (), {
    const canvas = document.getElementById('canvas');
    return canvas ? Math.max(1, canvas.height) : 1;
});

EM_JS(float, alis_get_dpr, (), {
    return window.devicePixelRatio || 1.0;
});

EM_JS(int, alis_get_window_x, (), {
    return Math.round(window.screenX || 0);
});

EM_JS(int, alis_get_window_y, (), {
    return Math.round(window.screenY || 0);
});

EM_JS(int, alis_request_fullscreen, (), {
    const el = document.getElementById('canvas') || document.documentElement;
    try {
        if (!el) return 0;
        if (document.fullscreenElement || document.webkitFullscreenElement) return 1;
        const request = el.requestFullscreen || el.webkitRequestFullscreen;
        if (!request) return 0;
        const result = request.call(el);
        if (result && typeof result.catch === 'function') result.catch(function() {});
        return 1;
    } catch (e) {
        return 0;
    }
});

EM_JS(int, alis_exit_fullscreen, (), {
    try {
        // Exiting when no element is fullscreen is a successful no-op; calling
        // document.exitFullscreen() anyway rejects with "Document not active" in Chrome.
        if (!(document.fullscreenElement || document.webkitFullscreenElement)) return 1;
        const exit = document.exitFullscreen || document.webkitExitFullscreen;
        if (!exit) return 0;
        const result = exit.call(document);
        if (result && typeof result.catch === 'function') result.catch(function() {});
        return 1;
    } catch (e) {
        return 0;
    }
});

EM_JS(int, alis_is_fullscreen, (), {
    return !!(document.fullscreenElement || document.webkitFullscreenElement);
});

EM_JS(int, alis_lock_pointer, (), {
    const el = document.getElementById('canvas');
    if (!el) return 0;
    try {
        if (document.pointerLockElement || document.webkitPointerLockElement) return 1;
        const lock = el.requestPointerLock || el.webkitRequestPointerLock;
        if (!lock) return 0;
        const result = lock.call(el);
        if (result && typeof result.catch === 'function') result.catch(function() {});
        return 1;
    } catch (e) {
        return 0;
    }
});

EM_JS(int, alis_unlock_pointer, (), {
    try {
        if (!(document.pointerLockElement || document.webkitPointerLockElement)) return 1;
        const unlock = document.exitPointerLock || document.webkitExitPointerLock;
        if (!unlock) return 0;
        const result = unlock.call(document);
        if (result && typeof result.catch === 'function') result.catch(function() {});
        return 1;
    } catch (e) {
        return 0;
    }
});

EM_JS(int, alis_is_pointer_locked, (), {
    return !!(document.pointerLockElement || document.webkitPointerLockElement);
});

EM_JS(int, alis_vibrate_gamepad, (int index, float left, float right, float duration), {
    try {
        const pads = navigator.getGamepads ? navigator.getGamepads() : [];
        const pad = pads[index];
        if (pad && pad.vibrationActuator && pad.vibrationActuator.playEffect) {
            pad.vibrationActuator.playEffect('dual-rumble', {
                startDelay: 0,
                duration: Math.max(1, duration * 1000),
                weakMagnitude: left,
                strongMagnitude: right
            });
            return 1;
        }
    } catch (e) {}
    return 0;
});

EM_JS(int, alis_alert, (const char* msg), {
    window.alert(UTF8ToString(msg));
    return 1;
});

EM_JS(int, alis_confirm, (const char* msg), {
    return window.confirm(UTF8ToString(msg)) ? 1 : 0;
});

EM_JS(int, alis_online, (), {
    return navigator.onLine ? 1 : 0;
});

EM_JS(int, alis_orientation, (), {
    return window.innerHeight > window.innerWidth ? 0 : 1;
});

EM_JS(int, alis_locale, (), {
    return 0;
});

EM_JS(const char*, alis_storage_get, (const char* key), {
    try {
        const name = UTF8ToString(key);
        const fs = window.alisLocalFs;
        if (fs) {
            const mapped = fs.storageGet(name);
            if (mapped !== undefined) {
                if (mapped === null) return 0;
                const mappedLength = lengthBytesUTF8(mapped) + 1;
                const mappedPtr = _malloc(mappedLength);
                stringToUTF8(mapped, mappedPtr, mappedLength);
                return mappedPtr;
            }
        }
        const value = localStorage.getItem('alis:' + name);
        if (value === null) return 0;
        const length = lengthBytesUTF8(value) + 1;
        const ptr = _malloc(length);
        stringToUTF8(value, ptr, length);
        return ptr;
    } catch (e) {
        return 0;
    }
});

EM_JS(int, alis_storage_set, (const char* key, const char* value), {
    try {
        const name = UTF8ToString(key);
        const text = UTF8ToString(value);
        const fs = window.alisLocalFs;
        if (fs) {
            const mapped = fs.storageSet(name, text);
            if (mapped !== undefined) return mapped ? 1 : 0;
        }
        localStorage.setItem('alis:' + name, text);
        return 1;
    } catch (e) {
        return 0;
    }
});

EM_JS(void, alis_storage_remove, (const char* key), {
    try {
        const name = UTF8ToString(key);
        const fs = window.alisLocalFs;
        if (fs) {
            const mapped = fs.storageRemove(name);
            if (mapped !== undefined) return;
        }
        localStorage.removeItem('alis:' + name);
    } catch (e) {
    }
});

EM_JS(const char*, alis_storage_keys, (const char* prefix), {
    try {
        const prefixText = UTF8ToString(prefix);
        const fs = window.alisLocalFs;
        if (fs) {
            const mapped = fs.storageKeys(prefixText);
            if (mapped !== undefined) {
                const mappedText = mapped.join('\n');
                const mappedLength = lengthBytesUTF8(mappedText) + 1;
                const mappedPtr = _malloc(mappedLength);
                stringToUTF8(mappedText, mappedPtr, mappedLength);
                return mappedPtr;
            }
        }
        const fullPrefix = 'alis:' + prefixText;
        const keys = [];
        for (let i = 0; i < localStorage.length; i++) {
            const key = localStorage.key(i);
            if (key && key.startsWith(fullPrefix)) {
                keys.push(key.substring(5));
            }
        }
        keys.sort();
        const text = keys.join('\n');
        const length = lengthBytesUTF8(text) + 1;
        const ptr = _malloc(length);
        stringToUTF8(text, ptr, length);
        return ptr;
    } catch (e) {
        return 0;
    }
});

// ---------------------------------------------------------------------------
// Local computer project folders for browser builds (File System Access API)
// ---------------------------------------------------------------------------
EM_JS(int, alis_fs_supported_js, (), {
    return (window.alisLocalFs && window.alisLocalFs.isSupported()) ? 1 : 0;
});

EM_JS(const char*, alis_fs_status_text_js, (), {
    try {
        const fs = window.alisLocalFs;
        const text = fs ? fs.statusText() : 'supported=0';
        const length = lengthBytesUTF8(text) + 1;
        const ptr = _malloc(length);
        stringToUTF8(text, ptr, length);
        return ptr;
    } catch (e) {
        return 0;
    }
});

EM_JS(int, alis_fs_pick_project_js, (), {
    try {
        return (window.alisLocalFs && window.alisLocalFs.pickProject()) ? 1 : 0;
    } catch (e) {
        return 0;
    }
});

EM_JS(int, alis_fs_request_permission_js, (), {
    try {
        return (window.alisLocalFs && window.alisLocalFs.requestPermission()) ? 1 : 0;
    } catch (e) {
        return 0;
    }
});

EM_JS(int, alis_fs_open_project_js, (const char* id), {
    try {
        return (window.alisLocalFs && window.alisLocalFs.openProject(UTF8ToString(id))) ? 1 : 0;
    } catch (e) {
        return 0;
    }
});

EM_JS(int, alis_fs_forget_project_js, (const char* id), {
    try {
        return (window.alisLocalFs && window.alisLocalFs.forgetProject(UTF8ToString(id))) ? 1 : 0;
    } catch (e) {
        return 0;
    }
});

EM_JS(const char*, alis_fs_read_text_js, (const char* path), {
    try {
        const fs = window.alisLocalFs;
        if (!fs) return 0;
        const value = fs.readText(UTF8ToString(path));
        if (value === null || value === undefined) return 0;
        const length = lengthBytesUTF8(value) + 1;
        const ptr = _malloc(length);
        stringToUTF8(value, ptr, length);
        return ptr;
    } catch (e) {
        return 0;
    }
});

EM_JS(const char*, alis_fs_read_base64_js, (const char* path), {
    try {
        const fs = window.alisLocalFs;
        if (!fs) return 0;
        const value = fs.readBase64(UTF8ToString(path));
        if (value === null || value === undefined) return 0;
        const length = lengthBytesUTF8(value) + 1;
        const ptr = _malloc(length);
        stringToUTF8(value, ptr, length);
        return ptr;
    } catch (e) {
        return 0;
    }
});

EM_JS(int, alis_fs_write_text_js, (const char* path, const char* content), {
    try {
        const fs = window.alisLocalFs;
        return (fs && fs.writeText(UTF8ToString(path), UTF8ToString(content))) ? 1 : 0;
    } catch (e) {
        return 0;
    }
});

EM_JS(int, alis_fs_delete_js, (const char* path), {
    try {
        const fs = window.alisLocalFs;
        return (fs && fs.deleteFile(UTF8ToString(path))) ? 1 : 0;
    } catch (e) {
        return 0;
    }
});

EM_JS(int, alis_fs_create_directory_js, (const char* path), {
    try {
        const fs = window.alisLocalFs;
        return (fs && fs.createDirectory(UTF8ToString(path))) ? 1 : 0;
    } catch (e) {
        return 0;
    }
});

EM_JS(const char*, alis_fs_file_list_js, (), {
    try {
        const fs = window.alisLocalFs;
        const text = fs ? fs.fileListText() : String();
        const length = lengthBytesUTF8(text) + 1;
        const ptr = _malloc(length);
        stringToUTF8(text, ptr, length);
        return ptr;
    } catch (e) {
        return 0;
    }
});

static void update_modifiers(int shift, int ctrl, int alt, int meta)
{
    int flags = 0;
    if (shift) flags |= 1;
    if (ctrl) flags |= 2;
    if (alt) flags |= 4;
    if (meta) flags |= 8;
    g_modifierFlags = flags;
}

static int is_modifier_key(int keyCode)
{
    return keyCode == 16 || keyCode == 17 || keyCode == 18 || keyCode == 91 || keyCode == 92 || keyCode == 93;
}

static unsigned int decode_first_utf8_codepoint(const char* text)
{
    if (!text || text[0] == 0)
    {
        return 0;
    }

    const unsigned char* bytes = (const unsigned char*) text;
    if (bytes[0] < 0x80)
    {
        return bytes[0];
    }

    if ((bytes[0] & 0xE0) == 0xC0 && bytes[1] != 0)
    {
        return ((unsigned int) (bytes[0] & 0x1F) << 6) | (unsigned int) (bytes[1] & 0x3F);
    }

    if ((bytes[0] & 0xF0) == 0xE0 && bytes[1] != 0 && bytes[2] != 0)
    {
        return ((unsigned int) (bytes[0] & 0x0F) << 12) |
               ((unsigned int) (bytes[1] & 0x3F) << 6) |
               (unsigned int) (bytes[2] & 0x3F);
    }

    if ((bytes[0] & 0xF8) == 0xF0 && bytes[1] != 0 && bytes[2] != 0 && bytes[3] != 0)
    {
        return ((unsigned int) (bytes[0] & 0x07) << 18) |
               ((unsigned int) (bytes[1] & 0x3F) << 12) |
               ((unsigned int) (bytes[2] & 0x3F) << 6) |
               (unsigned int) (bytes[3] & 0x3F);
    }

    return 0;
}

static int is_special_key_name(const char* key)
{
    return strcmp(key, "Dead") == 0 || strcmp(key, "Process") == 0 ||
           strcmp(key, "Unidentified") == 0 || strcmp(key, "Compose") == 0;
}

static EM_BOOL on_key_down(int eventType, const EmscriptenKeyboardEvent* e, void* userData)
{
    (void) eventType;
    (void) userData;
    update_modifiers(e->shiftKey, e->ctrlKey, e->altKey, e->metaKey);

    if (!is_modifier_key((int) e->keyCode) && g_onKeyDown)
    {
        g_onKeyDown((int) e->keyCode, (int) e->location);
    }

    if (g_onCharInput && e->key[0] != 0 && !is_special_key_name(e->key) &&
        !is_modifier_key((int) e->keyCode) && !e->ctrlKey && !e->metaKey && !e->altKey)
    {
        unsigned int codePoint = decode_first_utf8_codepoint(e->key);
        if (codePoint >= 32 && codePoint != 127)
        {
            g_onCharInput(codePoint);
        }
    }

    if (e->ctrlKey && !(e->keyCode >= 48 && e->keyCode <= 57))
    {
        return EM_FALSE;
    }

    return EM_TRUE;
}

static EM_BOOL on_key_up(int eventType, const EmscriptenKeyboardEvent* e, void* userData)
{
    (void) eventType;
    (void) userData;
    update_modifiers(e->shiftKey, e->ctrlKey, e->altKey, e->metaKey);

    if (!is_modifier_key((int) e->keyCode) && g_onKeyUp)
    {
        g_onKeyUp((int) e->keyCode, (int) e->location);
    }

    return EM_TRUE;
}

static int to_logical_x(int targetX)
{
    double cssWidth = 0.0;
    double cssHeight = 0.0;
    if (emscripten_get_element_css_size("#canvas", &cssWidth, &cssHeight) == EMSCRIPTEN_RESULT_SUCCESS && cssWidth > 0.5)
    {
        return (int) (targetX * (double) g_windowWidth / cssWidth);
    }

    return targetX;
}

static int to_logical_y(int targetY)
{
    double cssWidth = 0.0;
    double cssHeight = 0.0;
    if (emscripten_get_element_css_size("#canvas", &cssWidth, &cssHeight) == EMSCRIPTEN_RESULT_SUCCESS && cssHeight > 0.5)
    {
        return (int) (targetY * (double) g_windowHeight / cssHeight);
    }

    return targetY;
}

static int map_mouse_button(int button)
{
    if (button == 0) return 0; // left
    if (button == 2) return 1; // right
    if (button == 1) return 2; // middle
    if (button == 3) return 3; // aux1
    if (button == 4) return 4; // aux2
    return button;
}

static EM_BOOL on_mouse_move(int eventType, const EmscriptenMouseEvent* e, void* userData)
{
    (void) eventType;
    (void) userData;
    update_modifiers(e->shiftKey, e->ctrlKey, e->altKey, e->metaKey);
    if (g_onMouseMove)
    {
        int x = to_logical_x(e->targetX);
        int y = to_logical_y(e->targetY);
        g_onMouseMove(x, y, x, y);
    }

    return EM_FALSE;
}

static EM_BOOL on_mouse_down(int eventType, const EmscriptenMouseEvent* e, void* userData)
{
    (void) eventType;
    (void) userData;
    update_modifiers(e->shiftKey, e->ctrlKey, e->altKey, e->metaKey);
    if (g_onMouseDown)
    {
        int x = to_logical_x(e->targetX);
        int y = to_logical_y(e->targetY);
        g_onMouseDown(map_mouse_button((int) e->button), x, y, x, y);
    }

    return EM_TRUE;
}

static EM_BOOL on_mouse_up(int eventType, const EmscriptenMouseEvent* e, void* userData)
{
    (void) eventType;
    (void) userData;
    update_modifiers(e->shiftKey, e->ctrlKey, e->altKey, e->metaKey);
    if (g_onMouseUp)
    {
        int x = to_logical_x(e->targetX);
        int y = to_logical_y(e->targetY);
        g_onMouseUp(map_mouse_button((int) e->button), x, y, x, y);
    }

    return EM_TRUE;
}

static EM_BOOL on_mouse_wheel(int eventType, const EmscriptenWheelEvent* e, void* userData)
{
    (void) eventType;
    (void) userData;
    update_modifiers(e->mouse.shiftKey, e->mouse.ctrlKey, e->mouse.altKey, e->mouse.metaKey);
    if (g_onMouseWheel)
    {
        int x = to_logical_x(e->mouse.targetX);
        int y = to_logical_y(e->mouse.targetY);
        g_onMouseMove(x, y, x, y);

        double deltaY = e->deltaY;
        if (e->deltaMode == 1)
        {
            deltaY /= 3.0;
        }
        else if (e->deltaMode == 2)
        {
            deltaY /= 1.0;
        }
        else
        {
            deltaY /= 100.0;
        }

        if (deltaY > 3.0) deltaY = 3.0;
        if (deltaY < -3.0) deltaY = -3.0;
        int wheel = (int) (-deltaY * 100.0);
        if (wheel == 0 && deltaY != 0.0)
        {
            wheel = deltaY > 0.0 ? -1 : 1;
        }

        g_onMouseWheel(0, wheel);
    }

    return EM_TRUE;
}

static EM_BOOL on_focus(int eventType, const EmscriptenFocusEvent* e, void* userData)
{
    (void) eventType;
    (void) e;
    (void) userData;
    if (g_onWindowFocus) g_onWindowFocus(1);
    return EM_FALSE;
}

static EM_BOOL on_blur(int eventType, const EmscriptenFocusEvent* e, void* userData)
{
    (void) eventType;
    (void) e;
    (void) userData;
    g_modifierFlags = 0;
    if (g_onWindowFocus) g_onWindowFocus(0);
    return EM_FALSE;
}

static const char* on_before_unload(int eventType, const void* reserved, void* userData)
{
    (void) eventType;
    (void) reserved;
    (void) userData;
    if (g_onWindowClose) g_onWindowClose();
    return NULL;
}

static EM_BOOL on_window_resize(int eventType, const EmscriptenUiEvent* e, void* userData)
{
    (void) eventType;
    (void) userData;
    if (e && g_onWindowResize && e->windowInnerWidth > 0 && e->windowInnerHeight > 0)
    {
        g_onWindowResize(e->windowInnerWidth, e->windowInnerHeight);
    }
    return EM_FALSE;
}


// ---------------------------------------------------------------------------
// EmscriptenWeb P/Invoke entry points
// ---------------------------------------------------------------------------

void registerKeyboardCallbacks(int onKeyDown, int onKeyUp, int onCharInput)
{
    g_onKeyDown = (void (*)(int, int)) onKeyDown;
    g_onKeyUp = (void (*)(int, int)) onKeyUp;
    g_onCharInput = (void (*)(unsigned int)) onCharInput;

    emscripten_set_keydown_callback(EMSCRIPTEN_EVENT_TARGET_WINDOW, NULL, EM_TRUE, on_key_down);
    emscripten_set_keyup_callback(EMSCRIPTEN_EVENT_TARGET_WINDOW, NULL, EM_TRUE, on_key_up);
}

void registerMouseCallbacks(int onMouseMove, int onMouseDown, int onMouseUp, int onMouseWheel)
{
    g_onMouseMove = (void (*)(int, int, int, int)) onMouseMove;
    g_onMouseDown = (void (*)(int, int, int, int, int)) onMouseDown;
    g_onMouseUp = (void (*)(int, int, int, int, int)) onMouseUp;
    g_onMouseWheel = (void (*)(int, int)) onMouseWheel;

    emscripten_set_mousemove_callback("#canvas", NULL, EM_TRUE, on_mouse_move);
    emscripten_set_mousedown_callback("#canvas", NULL, EM_TRUE, on_mouse_down);
    emscripten_set_mouseup_callback("#canvas", NULL, EM_TRUE, on_mouse_up);
    emscripten_set_wheel_callback("#canvas", NULL, EM_TRUE, on_mouse_wheel);
}

void registerGamepadCallbacks(int onGamepadConnect, int onGamepadDisconnect)
{
    g_onGamepadConnect = (void (*)(int)) onGamepadConnect;
    g_onGamepadDisconnect = (void (*)(int)) onGamepadDisconnect;
}

void registerWindowCallbacks(int onWindowResize, int onWindowClose, int onWindowFocus)
{
    g_onWindowResize = (void (*)(int, int)) onWindowResize;
    g_onWindowClose = (void (*)(void)) onWindowClose;
    g_onWindowFocus = (void (*)(int)) onWindowFocus;

    emscripten_set_focus_callback(EMSCRIPTEN_EVENT_TARGET_WINDOW, NULL, EM_TRUE, on_focus);
    emscripten_set_blur_callback(EMSCRIPTEN_EVENT_TARGET_WINDOW, NULL, EM_TRUE, on_blur);
    emscripten_set_resize_callback(EMSCRIPTEN_EVENT_TARGET_WINDOW, NULL, EM_TRUE, on_window_resize);
    emscripten_set_beforeunload_callback(NULL, on_before_unload);
}

int getModifierFlags(void)
{
    return g_modifierFlags;
}

void installWebGLContextCallbacks(void)
{
    alis_install_webgl_context_callbacks_js();
}

int isWebGLContextLost(void)
{
    return alis_webgl_context_lost_js();
}

int getWebGLContextRestoreCount(void)
{
    return alis_webgl_context_restore_count_js();
}

void* getConnectedGamepads(void)
{
    return (void*) (uintptr_t) alis_get_connected_gamepads_js();
}

void* getGamepadAxes(int gamepadIndex)
{
    return (void*) (uintptr_t) alis_get_gamepad_axes_js(gamepadIndex);
}

void* getGamepadButtons(int gamepadIndex)
{
    return (void*) (uintptr_t) alis_get_gamepad_buttons_js(gamepadIndex);
}

int getArrayLength(void* arrayPtr)
{
    if (!arrayPtr)
    {
        return 0;
    }

    return ((int*) arrayPtr)[0];
}

int getArrayIntElement(void* arrayPtr, int index)
{
    if (!arrayPtr || index < 0 || index >= getArrayLength(arrayPtr))
    {
        return 0;
    }

    return ((int*) arrayPtr)[1 + index];
}

float getArrayFloatElement(void* arrayPtr, int index)
{
    if (!arrayPtr || index < 0 || index >= getArrayLength(arrayPtr))
    {
        return 0.0f;
    }

    return ((float*) (((int*) arrayPtr) + 1))[index];
}

int getArrayBoolElement(void* arrayPtr, int index)
{
    return getArrayIntElement(arrayPtr, index) != 0 ? 1 : 0;
}

void freeArray(void* arrayPtr)
{
    if (arrayPtr)
    {
        free(arrayPtr);
    }
}

void showCanvas(void)
{
    alis_show_canvas();
}

void hideCanvas(void)
{
    alis_hide_canvas();
}

void setWindowTitle(const char* title)
{
    alis_set_title(title);
}

void setCursorVisible(int visible)
{
    alis_set_cursor_visible(visible ? 1 : 0);
}

void setCanvasSize(int width, int height)
{
    if (width > 0) g_windowWidth = width;
    if (height > 0) g_windowHeight = height;
    alis_set_canvas_size(width > 0 ? width : g_windowWidth, height > 0 ? height : g_windowHeight);
}

void syncCanvasToViewport(void)
{
    alis_sync_canvas_to_viewport();
    g_windowWidth = alis_get_viewport_width();
    g_windowHeight = alis_get_viewport_height();
}

int getViewportWidth(void)
{
    return alis_get_viewport_width();
}

int getViewportHeight(void)
{
    return alis_get_viewport_height();
}

int getCanvasPixelWidth(void)
{
    return alis_get_canvas_pixel_width();
}

int getCanvasPixelHeight(void)
{
    return alis_get_canvas_pixel_height();
}

void setWindowIcon(const char* iconPath)
{
    alis_set_icon(iconPath);
}

int getWindowPositionX(void)
{
    return alis_get_window_x();
}

int getWindowPositionY(void)
{
    return alis_get_window_y();
}

float getDevicePixelRatio(void)
{
    return alis_get_dpr();
}

int requestFullscreen(void)
{
    return alis_request_fullscreen();
}

int exitFullscreen(void)
{
    return alis_exit_fullscreen();
}

int isFullscreenEnabled(void)
{
    return alis_is_fullscreen();
}

int lockPointer(void)
{
    return alis_lock_pointer();
}

int unlockPointer(void)
{
    return alis_unlock_pointer();
}

int isPointerLocked(void)
{
    return alis_is_pointer_locked();
}

int vibrateGamepad(int gamepadIndex, float leftMotor, float rightMotor, float duration)
{
    return alis_vibrate_gamepad(gamepadIndex, leftMotor, rightMotor, duration);
}

double getSystemTimeMs(void)
{
    return emscripten_get_now();
}

void* openFileDialog(const char* mimeTypes)
{
    (void) mimeTypes;
    return NULL;
}

int saveFile(const char* filename, const unsigned char* data, int dataLength)
{
    (void) filename;
    (void) data;
    (void) dataLength;
    return 0;
}

EM_JS(int, alis_copy_to_clipboard, (const char* text), {
    const value = UTF8ToString(text);
    try {
        if (navigator.clipboard && navigator.clipboard.writeText) {
            const result = navigator.clipboard.writeText(value);
            if (result && typeof result.catch === 'function') result.catch(function() {});
            return 1;
        }
        const area = document.createElement('textarea');
        area.value = value;
        area.setAttribute("readonly", "");
        area.style.position = 'fixed';
        area.style.left = '-10000px';
        area.style.top = '-10000px';
        document.body.appendChild(area);
        area.select();
        const copied = document.execCommand && document.execCommand('copy');
        document.body.removeChild(area);
        return copied ? 1 : 0;
    } catch (e) {
        return 0;
    }
});

int copyToClipboard(const char* text)
{
    return alis_copy_to_clipboard(text);
}

void* pasteFromClipboard(void)
{
    return NULL;
}

void showAlert(const char* message)
{
    (void) alis_alert(message);
}

int openUrl(const char* url)
{
    return alis_open_url(url);
}

int showConfirm(const char* message)
{
    return alis_confirm(message);
}

const char* getLanguage(void)
{
    static char language[] = "en";
    return language;
}

int isOnline(void)
{
    return alis_online();
}

float getBatteryLevel(void)
{
    return 1.0f;
}

int isCharging(void)
{
    return 0;
}

int getOrientation(void)
{
    return alis_orientation();
}

int requestCameraPermission(void)
{
    return 0;
}

int requestMicrophonePermission(void)
{
    return 0;
}

void consoleLog(const char* message)
{
    alis_console_log(message);
}

void consoleWarn(const char* message)
{
    alis_console_warn(message);
}

void consoleError(const char* message)
{
    alis_console_error(message);
}

// P/Invoke wrapper for OpenAL source gain using integer-only wasm arguments.
void alisSetSourceGain(unsigned int source, int percent)
{
    if (percent < 0) percent = 0;
    if (percent > 100) percent = 100;
    alSourcef((ALuint) source, AL_GAIN, (ALfloat) (percent / 100.0f));
}

// Persistent browser storage bridge backed by window.localStorage.
const char* alisStorageGet(const char* key)
{
    return alis_storage_get(key);
}

int alisStorageSet(const char* key, const char* value)
{
    return alis_storage_set(key, value);
}

void alisStorageRemove(const char* key)
{
    alis_storage_remove(key);
}

const char* alisStorageKeys(const char* prefix)
{
    return alis_storage_keys(prefix);
}

void alisStorageFree(const char* pointer)
{
    free((void*) pointer);
}

int alisFsSupported(void)
{
    return alis_fs_supported_js();
}

const char* alisFsStatusText(void)
{
    return alis_fs_status_text_js();
}

int alisFsPickProject(void)
{
    return alis_fs_pick_project_js();
}

int alisFsRequestPermission(void)
{
    return alis_fs_request_permission_js();
}

int alisFsOpenProject(const char* id)
{
    return alis_fs_open_project_js(id);
}

int alisFsForgetProject(const char* id)
{
    return alis_fs_forget_project_js(id);
}

const char* alisFsReadText(const char* relativePath)
{
    return alis_fs_read_text_js(relativePath);
}

const char* alisFsReadBase64(const char* relativePath)
{
    return alis_fs_read_base64_js(relativePath);
}

int alisFsWriteText(const char* relativePath, const char* content)
{
    return alis_fs_write_text_js(relativePath, content);
}

int alisFsDelete(const char* relativePath)
{
    return alis_fs_delete_js(relativePath);
}

int alisFsCreateDirectory(const char* relativePath)
{
    return alis_fs_create_directory_js(relativePath);
}

const char* alisFsFileList(void)
{
    return alis_fs_file_list_js();
}

void alisFsFree(void* pointer)
{
    free(pointer);
}

// ---------------------------------------------------------------------------
// Integrated media preview bridge (hidden native media element + canvas frames)
// ---------------------------------------------------------------------------

EM_JS(void, alis_media_ensure, (), {
    if (window.alisMedia) return;
    const media = {
        video: null,
        audio: null,
        revoke: function(obj) {
            if (obj && obj.url) {
                try { URL.revokeObjectURL(obj.url); } catch (e) {}
            }
        },
        mimeFor: function(code) {
            switch (code) {
                case 1: return 'video/webm';
                case 2: return 'video/quicktime';
                case 3: return 'video/ogg';
                case 4: return 'video/x-matroska';
                case 5: return 'video/x-msvideo';
                case 10: return 'audio/wav';
                case 11: return 'audio/mpeg';
                case 12: return 'audio/ogg';
                case 13: return 'audio/flac';
                case 14: return 'audio/mp4';
                case 15: return 'audio/aac';
                case 16: return 'audio/aiff';
                case 20: return 'application/octet-stream';
                default: return 'video/mp4';
            }
        },
        closeVideo: function() {
            const state = this.video;
            if (!state) return;
            try { state.video.pause(); } catch (e) {}
            try { state.video.removeAttribute('src'); state.video.load(); } catch (e) {}
            try { if (state.video.parentNode) state.video.parentNode.removeChild(state.video); } catch (e) {}
            this.revoke(state);
            this.video = null;
        },
        closeAudio: function() {
            const state = this.audio;
            if (!state) return;
            try { state.audio.pause(); } catch (e) {}
            try { state.audio.removeAttribute('src'); state.audio.load(); } catch (e) {}
            try { if (state.audio.parentNode) state.audio.parentNode.removeChild(state.audio); } catch (e) {}
            this.revoke(state);
            this.audio = null;
        },
        openVideo: function(dataPtr, len, mime) {
            this.closeVideo();
            const bytes = HEAPU8.slice(dataPtr, dataPtr + len);
            const type = this.mimeFor(mime);
            const url = URL.createObjectURL(new Blob([bytes], { type: type }));
            const video = document.createElement('video');
            video.preload = 'auto';
            video.playsInline = true;
            video.style.position = 'fixed';
            video.style.left = '-10000px';
            video.style.top = '-10000px';
            video.style.width = '1px';
            video.style.height = '1px';
            video.style.opacity = '0';
            video.style.pointerEvents = 'none';
            document.body.appendChild(video);
            const canvas = document.createElement('canvas');
            const state = {
                video: video,
                url: url,
                canvas: canvas,
                ctx: canvas.getContext('2d', { willReadFrequently: true }),
                framePtr: 0,
                frameCap: 0,
                width: 0,
                height: 0,
                revision: 0,
                lastTime: -1,
                lastError: false
            };
            video.addEventListener('error', function() { state.lastError = true; });
            video.src = url;
            video.load();
            this.video = state;
            return 1;
        },
        pollVideo: function() {
            const state = this.video;
            if (!state) return 0;
            const video = state.video;
            if (video.readyState < 2) return 0;
            const maxWidth = 480;
            const maxHeight = 270;
            const vw = video.videoWidth;
            const vh = video.videoHeight;
            if (!vw || !vh) return 0;
            const scale = Math.min(1, maxWidth / vw, maxHeight / vh);
            const dw = Math.max(1, Math.round(vw * scale));
            const dh = Math.max(1, Math.round(vh * scale));
            if (state.lastTime === video.currentTime && state.width === dw && state.height === dh) return 0;
            if (state.canvas.width !== dw) state.canvas.width = dw;
            if (state.canvas.height !== dh) state.canvas.height = dh;
            try {
                state.ctx.drawImage(video, 0, 0, dw, dh);
                const frame = state.ctx.getImageData(0, 0, dw, dh);
                if (state.framePtr && frame.data.length <= state.frameCap) {
                    HEAPU8.set(frame.data, state.framePtr);
                }
                state.width = dw;
                state.height = dh;
                state.lastTime = video.currentTime;
                state.revision++;
                return 1;
            } catch (e) {
                state.lastError = true;
                return 0;
            }
        },
        openAudio: function(dataPtr, len, mime) {
            this.closeAudio();
            const bytes = HEAPU8.slice(dataPtr, dataPtr + len);
            const type = this.mimeFor(mime);
            const url = URL.createObjectURL(new Blob([bytes], { type: type }));
            const audio = document.createElement('audio');
            audio.preload = 'auto';
            audio.style.position = 'fixed';
            audio.style.left = '-10000px';
            audio.style.top = '-10000px';
            audio.style.width = '1px';
            audio.style.height = '1px';
            audio.style.opacity = '0';
            audio.style.pointerEvents = 'none';
            document.body.appendChild(audio);
            const state = { audio: audio, url: url, lastError: false };
            audio.addEventListener('error', function() { state.lastError = true; });
            audio.src = url;
            audio.load();
            this.audio = state;
            return 1;
        }
    };
    window.alisMedia = media;
});

EM_JS(int, alis_media_video_open_js, (const unsigned char* data, int len, int mime), {
    return window.alisMedia.openVideo(data, len, mime);
});

EM_JS(int, alis_media_video_poll_js, (), {
    return window.alisMedia.pollVideo();
});

EM_JS(void, alis_media_video_set_frame_buffer_js, (unsigned char* ptr, int cap), {
    if (window.alisMedia.video) {
        window.alisMedia.video.framePtr = ptr;
        window.alisMedia.video.frameCap = cap;
    }
});

EM_JS(int, alis_media_video_play_js, (), {
    const state = window.alisMedia.video;
    if (!state) return 0;
    state.lastError = false;
    try {
        const promise = state.video.play();
        if (promise && promise.catch) {
            promise.catch(function() { state.lastError = true; });
        }
        return 1;
    } catch (e) {
        state.lastError = true;
        return 0;
    }
});

EM_JS(int, alis_media_video_pause_js, (), {
    const state = window.alisMedia.video;
    if (!state) return 0;
    try { state.video.pause(); return 1; } catch (e) { return 0; }
});

EM_JS(int, alis_media_video_stop_js, (), {
    const state = window.alisMedia.video;
    if (!state) return 0;
    try {
        state.video.pause();
        state.video.currentTime = 0;
        state.lastTime = -1;
        return 1;
    } catch (e) { return 0; }
});

EM_JS(int, alis_media_video_seek_js, (int milliseconds), {
    const state = window.alisMedia.video;
    if (!state) return 0;
    try {
        state.video.currentTime = Math.max(0, milliseconds / 1000.0);
        state.lastTime = -1;
        return 1;
    } catch (e) { return 0; }
});

EM_JS(void, alis_media_video_set_loop_js, (int loop), {
    const state = window.alisMedia.video;
    if (state) state.video.loop = loop !== 0;
});

EM_JS(void, alis_media_video_set_volume_js, (int percent), {
    const state = window.alisMedia.video;
    if (state) state.video.volume = Math.max(0, Math.min(100, percent)) / 100.0;
});

EM_JS(void, alis_media_video_set_muted_js, (int muted), {
    const state = window.alisMedia.video;
    if (state) state.video.muted = muted !== 0;
});

EM_JS(int, alis_media_video_is_playing_js, (), {
    const state = window.alisMedia.video;
    return (state && !state.video.paused && !state.video.ended && state.video.readyState >= 2) ? 1 : 0;
});

EM_JS(int, alis_media_video_is_ended_js, (), {
    const state = window.alisMedia.video;
    return (state && state.video.ended) ? 1 : 0;
});

EM_JS(int, alis_media_video_has_error_js, (), {
    const state = window.alisMedia.video;
    return (!state || state.lastError) ? 1 : 0;
});

EM_JS(int, alis_media_video_duration_ms_js, (), {
    const state = window.alisMedia.video;
    if (!state || !isFinite(state.video.duration)) return 0;
    return Math.round(state.video.duration * 1000.0);
});

EM_JS(int, alis_media_video_position_ms_js, (), {
    const state = window.alisMedia.video;
    return state ? Math.round((state.video.currentTime || 0.0) * 1000.0) : 0;
});

EM_JS(int, alis_media_video_width_js, (), {
    const state = window.alisMedia.video;
    return state ? state.width : 0;
});

EM_JS(int, alis_media_video_height_js, (), {
    const state = window.alisMedia.video;
    return state ? state.height : 0;
});

EM_JS(int, alis_media_audio_open_js, (const unsigned char* data, int len, int mime), {
    return window.alisMedia.openAudio(data, len, mime);
});

EM_JS(int, alis_media_audio_play_js, (), {
    const state = window.alisMedia.audio;
    if (!state) return 0;
    state.lastError = false;
    try {
        const promise = state.audio.play();
        if (promise && promise.catch) {
            promise.catch(function() { state.lastError = true; });
        }
        return 1;
    } catch (e) {
        state.lastError = true;
        return 0;
    }
});

EM_JS(int, alis_media_audio_pause_js, (), {
    const state = window.alisMedia.audio;
    if (!state) return 0;
    try { state.audio.pause(); return 1; } catch (e) { return 0; }
});

EM_JS(int, alis_media_audio_stop_js, (), {
    const state = window.alisMedia.audio;
    if (!state) return 0;
    try { state.audio.pause(); state.audio.currentTime = 0; return 1; } catch (e) { return 0; }
});

EM_JS(int, alis_media_audio_seek_js, (int milliseconds), {
    const state = window.alisMedia.audio;
    if (!state) return 0;
    try { state.audio.currentTime = Math.max(0, milliseconds / 1000.0); return 1; } catch (e) { return 0; }
});

EM_JS(void, alis_media_audio_set_loop_js, (int loop), {
    const state = window.alisMedia.audio;
    if (state) state.audio.loop = loop !== 0;
});

EM_JS(void, alis_media_audio_set_volume_js, (int percent), {
    const state = window.alisMedia.audio;
    if (state) state.audio.volume = Math.max(0, Math.min(100, percent)) / 100.0;
});

EM_JS(void, alis_media_audio_set_muted_js, (int muted), {
    const state = window.alisMedia.audio;
    if (state) state.audio.muted = muted !== 0;
});

EM_JS(int, alis_media_audio_is_playing_js, (), {
    const state = window.alisMedia.audio;
    return (state && !state.audio.paused && !state.audio.ended) ? 1 : 0;
});

EM_JS(int, alis_media_audio_is_ended_js, (), {
    const state = window.alisMedia.audio;
    return (state && state.audio.ended) ? 1 : 0;
});

EM_JS(int, alis_media_audio_has_error_js, (), {
    const state = window.alisMedia.audio;
    return (!state || state.lastError) ? 1 : 0;
});

EM_JS(int, alis_media_audio_duration_ms_js, (), {
    const state = window.alisMedia.audio;
    if (!state || !isFinite(state.audio.duration)) return 0;
    return Math.round(state.audio.duration * 1000.0);
});

EM_JS(void, alis_media_video_close_js, (), {
    if (window.alisMedia) window.alisMedia.closeVideo();
});

EM_JS(void, alis_media_audio_close_js, (), {
    if (window.alisMedia) window.alisMedia.closeAudio();
});

EM_JS(int, alis_media_audio_position_ms_js, (), {
    const state = window.alisMedia.audio;
    return state ? Math.round((state.audio.currentTime || 0.0) * 1000.0) : 0;
});

int alisMediaVideoOpen(const unsigned char* data, int length, int mime)
{
    alis_media_ensure();
    return alis_media_video_open_js(data, length, mime);
}

int alisMediaVideoPoll(void)
{
    alis_media_ensure();
    return alis_media_video_poll_js();
}

void alisMediaVideoSetFrameBuffer(unsigned char* buffer, int capacity)
{
    alis_media_ensure();
    alis_media_video_set_frame_buffer_js(buffer, capacity);
}

int alisMediaVideoWidth(void) { alis_media_ensure(); return alis_media_video_width_js(); }
int alisMediaVideoHeight(void) { alis_media_ensure(); return alis_media_video_height_js(); }
int alisMediaVideoPlay(void) { alis_media_ensure(); return alis_media_video_play_js(); }
int alisMediaVideoPause(void) { alis_media_ensure(); return alis_media_video_pause_js(); }
int alisMediaVideoStop(void) { alis_media_ensure(); return alis_media_video_stop_js(); }
int alisMediaVideoSeek(int milliseconds) { alis_media_ensure(); return alis_media_video_seek_js(milliseconds); }

void alisMediaVideoSetLoop(int loop)
{
    alis_media_ensure();
    alis_media_video_set_loop_js(loop);
}

void alisMediaVideoSetVolume(int percent)
{
    alis_media_ensure();
    alis_media_video_set_volume_js(percent);
}

void alisMediaVideoSetMuted(int muted)
{
    alis_media_ensure();
    alis_media_video_set_muted_js(muted);
}

int alisMediaVideoIsPlaying(void) { alis_media_ensure(); return alis_media_video_is_playing_js(); }
int alisMediaVideoIsEnded(void) { alis_media_ensure(); return alis_media_video_is_ended_js(); }
int alisMediaVideoHasError(void) { alis_media_ensure(); return alis_media_video_has_error_js(); }
int alisMediaVideoDurationMs(void) { alis_media_ensure(); return alis_media_video_duration_ms_js(); }
int alisMediaVideoPositionMs(void) { alis_media_ensure(); return alis_media_video_position_ms_js(); }

int alisMediaAudioOpen(const unsigned char* data, int length, int mime)
{
    alis_media_ensure();
    return alis_media_audio_open_js(data, length, mime);
}

int alisMediaAudioPlay(void) { alis_media_ensure(); return alis_media_audio_play_js(); }
int alisMediaAudioPause(void) { alis_media_ensure(); return alis_media_audio_pause_js(); }
int alisMediaAudioStop(void) { alis_media_ensure(); return alis_media_audio_stop_js(); }
int alisMediaAudioSeek(int milliseconds) { alis_media_ensure(); return alis_media_audio_seek_js(milliseconds); }

void alisMediaAudioSetLoop(int loop)
{
    alis_media_ensure();
    alis_media_audio_set_loop_js(loop);
}

void alisMediaAudioSetVolume(int percent)
{
    alis_media_ensure();
    alis_media_audio_set_volume_js(percent);
}

void alisMediaAudioSetMuted(int muted)
{
    alis_media_ensure();
    alis_media_audio_set_muted_js(muted);
}

int alisMediaAudioIsPlaying(void) { alis_media_ensure(); return alis_media_audio_is_playing_js(); }
int alisMediaAudioIsEnded(void) { alis_media_ensure(); return alis_media_audio_is_ended_js(); }
int alisMediaAudioHasError(void) { alis_media_ensure(); return alis_media_audio_has_error_js(); }
int alisMediaAudioDurationMs(void) { alis_media_ensure(); return alis_media_audio_duration_ms_js(); }
int alisMediaAudioPositionMs(void) { alis_media_ensure(); return alis_media_audio_position_ms_js(); }

void alisMediaVideoClose(void)
{
    alis_media_ensure();
    alis_media_video_close_js();
}

void alisMediaAudioClose(void)
{
    alis_media_ensure();
    alis_media_audio_close_js();
}
