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

static int g_p7_plot_histogram_calls;
static int g_p7_plot_lines_calls;
static int g_p7_selectable_calls;
static int g_p7_drag_payload_calls;
static int g_p7_allocator_calls;

void igPlotHistogram_FloatPtr(void)
{
    g_p7_plot_histogram_calls++;
}

void igPlotLines_FloatPtr(void)
{
    g_p7_plot_lines_calls++;
}

unsigned char igSelectable_BoolPtr(void)
{
    g_p7_selectable_calls++;
    return 0;
}

unsigned char igSetDragDropPayload(void)
{
    g_p7_drag_payload_calls++;
    return 0;
}

void igSetAllocatorFunctions(void)
{
    g_p7_allocator_calls++;
}

void alis_imgui_p7_shim_reset_counts(void)
{
    g_p7_plot_histogram_calls = 0;
    g_p7_plot_lines_calls = 0;
    g_p7_selectable_calls = 0;
    g_p7_drag_payload_calls = 0;
    g_p7_allocator_calls = 0;
}

int alis_imgui_p7_shim_get_count(int which)
{
    switch (which)
    {
        case 0: return g_p7_plot_histogram_calls;
        case 1: return g_p7_plot_lines_calls;
        case 2: return g_p7_selectable_calls;
        case 3: return g_p7_drag_payload_calls;
        case 4: return g_p7_allocator_calls;
        default: return -1;
    }
}

unsigned char igDragFloat4(void)
{
    return 0;
}

void ImFontAtlas_GetTexDataAsAlpha8(void)
{
}

void ImFontAtlas_GetTexDataAsRGBA32(void)
{
}

const char* igTableGetColumnName_Int(int columnN)
{
    (void) columnN;
    return "";
}

void igDockBuilderSetNodeFlags(unsigned int dockspaceId, int dockNodeFlags)
{
    (void) dockspaceId;
    (void) dockNodeFlags;
}

void igEndDragDropSource(void)
{
}

void igEndDragDropTarget(void)
{
}

void igEndTabItem(void)
{
}
