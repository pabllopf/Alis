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

async function boot() {
    if (!canvas) {
        throw new Error('The game canvas is missing from index.html');
    }

    canvas.addEventListener('contextmenu', event => event.preventDefault());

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
