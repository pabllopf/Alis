/*
 * Test-only native shim for the legacy CSFML 2.x sprite constructor entry points.
 * The installed CSFML 3.0 library expects an extra texture argument in sfSprite_create,
 * so these stubs let the managed constructors execute their managed bodies safely.
 */

#include <stdlib.h>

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
