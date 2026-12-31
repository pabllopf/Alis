/*
 * Test-only cimgui shim for ImGuiP5 wrappers whose legacy P/Invoke signatures are ABI
 * incompatible with the installed cimgui library. Returning neutral values lets the managed
 * wrappers execute without touching the native context.
 */

typedef struct
{
    float x;
    float y;
    float z;
} Vec3;

typedef struct
{
    float x;
    float y;
    float z;
    float w;
} Vec4;

unsigned char igSliderFloat4(const void* label, const void* v, float vMin, float vMax, const void* format, int flags)
{
    (void) label;
    (void) v;
    (void) vMin;
    (void) vMax;
    (void) format;
    (void) flags;
    return 0;
}

void* igAcceptDragDropPayload(const void* type, int flags)
{
    (void) type;
    (void) flags;
    return 0;
}

unsigned char igColorEdit3(const void* label, Vec3 color, int flags)
{
    (void) label;
    (void) color;
    (void) flags;
    return 0;
}

unsigned char igColorPicker3(const void* label, Vec3 color, int flags)
{
    (void) label;
    (void) color;
    (void) flags;
    return 0;
}

unsigned char igColorPicker4(const void* label, Vec4 color, int flags, float refCol)
{
    (void) label;
    (void) color;
    (void) flags;
    (void) refCol;
    return 0;
}

unsigned char igCheckboxFlags_IntPtr(const void* label, int flags, int flagsValue)
{
    (void) label;
    (void) flags;
    (void) flagsValue;
    return 0;
}

unsigned char igCheckboxFlags_UintPtr(const void* label, unsigned int flags, unsigned int flagsValue)
{
    (void) label;
    (void) flags;
    (void) flagsValue;
    return 0;
}

unsigned char igCollapsingHeader_BoolPtr(const void* label, int visible, int flags)
{
    (void) label;
    (void) visible;
    (void) flags;
    return 0;
}
