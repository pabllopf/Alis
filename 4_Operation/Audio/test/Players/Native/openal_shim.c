/*
 * Test-only deterministic OpenAL shim for BrowserPlayer coverage tests.
 * Mode 0: normal success; 1: device open fails; 2: context creation fails;
 * 3: making the context current fails.
 */

static int g_mode = 0;
static int g_device_token = 1;
static int g_context_token = 2;
static unsigned int g_next_source = 100;
static unsigned int g_next_buffer = 200;

void alis_openal_shim_set_mode(int mode)
{
    g_mode = mode;
}

int alis_openal_shim_get_mode(void)
{
    return g_mode;
}

void* alcOpenDevice(const char* devicename)
{
    (void) devicename;
    if (g_mode == 1)
    {
        return 0;
    }

    return &g_device_token;
}

void* alcCreateContext(void* device, void* attrlist)
{
    (void) attrlist;
    if (device == 0 || g_mode == 2)
    {
        return 0;
    }

    return &g_context_token;
}

int alcMakeContextCurrent(void* context)
{
    if (context == 0 || g_mode == 3)
    {
        return 0;
    }

    return 1;
}

int alcCloseDevice(void* device)
{
    (void) device;
    return 1;
}

void alGenSources(int n, unsigned int* sources)
{
    if (sources != 0)
    {
        *sources = n > 0 ? g_next_source++ : 0;
    }
}

void alDeleteSources(int n, unsigned int* sources)
{
    (void) n;
    if (sources != 0)
    {
        *sources = 0;
    }
}

void alSourcePlay(unsigned int source)
{
    (void) source;
}

void alSourceStop(unsigned int source)
{
    (void) source;
}

void alSourcePause(unsigned int source)
{
    (void) source;
}

void alGenBuffers(int n, unsigned int* buffers)
{
    if (buffers != 0)
    {
        *buffers = n > 0 ? g_next_buffer++ : 0;
    }
}

void alDeleteBuffers(int n, unsigned int* buffers)
{
    (void) n;
    if (buffers != 0)
    {
        *buffers = 0;
    }
}

void alBufferData(unsigned int buffer, int format, void* data, int size, int freq)
{
    (void) buffer;
    (void) format;
    (void) data;
    (void) size;
    (void) freq;
}

void alSourcei(unsigned int source, int param, int value)
{
    (void) source;
    (void) param;
    (void) value;
}

void alSourceQueueBuffers(unsigned int source, int nb, unsigned int* buffers)
{
    (void) source;
    (void) nb;
    (void) buffers;
}

void alSourcef(unsigned int source, int param, float value)
{
    (void) source;
    (void) param;
    (void) value;
}

void alisSetSourceGain(unsigned int source, int percent)
{
    (void) source;
    (void) percent;
}

void alGetSourcei(unsigned int source, int param, int* value)
{
    (void) source;
    if (value != 0)
    {
        *value = param == 0x1010 ? 0x1012 : 0;
    }
}
