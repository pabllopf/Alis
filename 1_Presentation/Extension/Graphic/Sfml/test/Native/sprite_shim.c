/*
 * Test-only native shim for the legacy CSFML 2.x sprite constructor entry points.
 * The installed CSFML 3.0 library expects an extra texture argument in sfSprite_create,
 * so these stubs let the managed constructors execute their managed bodies safely.
 */

#include <stdlib.h>
#include <string.h>
#include <dlfcn.h>

typedef struct
{
    int left;
    int top;
    int width;
    int height;
} IntRect;

void* sfSprite_create(void)
{
    return malloc(16);
}

void* sfSprite_copy(void* sprite)
{
    (void) sprite;
    return malloc(16);
}

void sfSprite_destroy(void* sprite)
{
    free(sprite);
}

void sfSprite_setTexture(void* sprite, void* texture, int adjustToNewSize)
{
    (void) sprite;
    (void) texture;
    (void) adjustToNewSize;
}

void sfSprite_setTextureRect(void* sprite, IntRect rect)
{
    (void) sprite;
    (void) rect;
}

void sfRenderWindow_drawVertexBuffer(void* window, void* vertexBuffer, void* states)
{
    (void) window;
    (void) vertexBuffer;
    (void) states;
}

void sfRenderTexture_drawVertexBuffer(void* target, void* vertexBuffer, void* states)
{
    (void) target;
    (void) vertexBuffer;
    (void) states;
}

void sfRenderWindow_drawVertexArray(void* window, void* vertexArray, void* states)
{
    (void) window;
    (void) vertexArray;
    (void) states;
}

void sfRenderTexture_drawVertexArray(void* target, void* vertexArray, void* states)
{
    (void) target;
    (void) vertexArray;
    (void) states;
}

void sfRenderWindow_drawText(void* window, void* text, void* states)
{
    (void) window;
    (void) text;
    (void) states;
}

void sfRenderTexture_drawText(void* target, void* text, void* states)
{
    (void) target;
    (void) text;
    (void) states;
}

static int g_shader_token = 77;
static void* g_real_create_from_stream;
static int g_real_create_resolved;
void* sfShader_createFromStream(void* vertex, void* geometry, void* fragment);

static void resolve_real_create_from_stream(void)
{
    if (g_real_create_resolved)
    {
        return;
    }

    g_real_create_resolved = 1;
    Dl_info info;
    if (dladdr((void*) &sfShader_createFromStream, &info) == 0 || info.dli_fname == 0)
    {
        return;
    }

    const char* slash = strrchr(info.dli_fname, '/');
    if (slash == 0)
    {
        return;
    }

    char path[4096];
    size_t dir_len = (size_t) (slash - info.dli_fname) + 1;
    if (dir_len + sizeof("libcsfml-graphics.dylib") >= sizeof(path))
    {
        return;
    }

    memcpy(path, info.dli_fname, dir_len);
    strcpy(path + dir_len, "libcsfml-graphics.dylib");
    void* library = dlopen(path, RTLD_NOW | RTLD_LOCAL);
    if (library != 0)
    {
        g_real_create_from_stream = dlsym(library, "sfShader_createFromStream");
    }
}

void* sfShader_createFromStream(void* vertex, void* geometry, void* fragment)
{
    if (geometry != 0)
    {
        return &g_shader_token;
    }

    resolve_real_create_from_stream();
    if (g_real_create_from_stream == 0)
    {
        return 0;
    }

    void* (*create)(void*, void*, void*) = (void* (*)(void*, void*, void*)) g_real_create_from_stream;
    return create(vertex, geometry, fragment);
}

void sfShader_destroy(void)
{
}

void sfShader_setFloatParameter(void)
{
}

void sfShader_setFloat2Parameter(void)
{
}

void sfShader_setFloat3Parameter(void)
{
}

void sfShader_setFloat4Parameter(void)
{
}

void sfShader_setColorParameter(void)
{
}

void sfShader_setTransformParameter(void)
{
}

void sfShader_setTextureParameter(void)
{
}

void sfShader_setCurrentTextureParameter(void)
{
}
