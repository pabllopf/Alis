// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:glfw_joystick_shim.c
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

#include <dlfcn.h>
#include <stddef.h>

#define SYNTHETIC_JOYSTICK_ID 42

static const unsigned char SYNTHETIC_HATS[] = {0x01, 0x08};
static const char SYNTHETIC_GUID[] = "03000000010000000000000000000000";
static const char SYNTHETIC_GAMEPAD_NAME[] = "Alis Synthetic Gamepad";
static const float SYNTHETIC_AXES[] = {0.25f, -0.5f};
static const unsigned char SYNTHETIC_BUTTONS[] = {0x01, 0x00, 0x01};

static char g_x11SelectionString[256];
static int g_x11SelectionStringSet = 0;
static float g_windowOpacity = 0.5f;

float glfwGetWindowOpacity(void* window)
{
    (void) window;
    return g_windowOpacity;
}

void glfwSetWindowOpacity(void* window, float opacity)
{
    (void) window;
    g_windowOpacity = opacity;
}

typedef const unsigned char* (*JoystickHatsFunction)(int, int*);
typedef const char* (*JoystickGuidFunction)(int);
typedef const char* (*GamepadNameFunction)(int);
typedef const float* (*JoystickAxesFunction)(int, int*);
typedef const unsigned char* (*JoystickButtonsFunction)(int, int*);

static void* ResolveRealSymbol(const char* name)
{
    return dlsym(RTLD_NEXT, name);
}

const unsigned char* glfwGetJoystickHats(int joystickId, int* count)
{
    if (joystickId == SYNTHETIC_JOYSTICK_ID)
    {
        if (count != NULL)
        {
            *count = (int) (sizeof(SYNTHETIC_HATS) / sizeof(SYNTHETIC_HATS[0]));
        }

        return SYNTHETIC_HATS;
    }

    JoystickHatsFunction realFunction = (JoystickHatsFunction) ResolveRealSymbol("glfwGetJoystickHats");
    if (realFunction != NULL)
    {
        return realFunction(joystickId, count);
    }

    if (count != NULL)
    {
        *count = 0;
    }

    return NULL;
}

const char* glfwGetJoystickGUID(int joystickId)
{
    if (joystickId == SYNTHETIC_JOYSTICK_ID)
    {
        return SYNTHETIC_GUID;
    }

    JoystickGuidFunction realFunction = (JoystickGuidFunction) ResolveRealSymbol("glfwGetJoystickGUID");
    return realFunction != NULL ? realFunction(joystickId) : NULL;
}

const char* glfwGetGamepadName(int joystickId)
{
    if (joystickId == SYNTHETIC_JOYSTICK_ID)
    {
        return SYNTHETIC_GAMEPAD_NAME;
    }

    GamepadNameFunction realFunction = (GamepadNameFunction) ResolveRealSymbol("glfwGetGamepadName");
    return realFunction != NULL ? realFunction(joystickId) : NULL;
}

const float* glfwGetJoystickAxes(int joystickId, int* count)
{
    if (joystickId == SYNTHETIC_JOYSTICK_ID)
    {
        if (count != NULL)
        {
            *count = (int) (sizeof(SYNTHETIC_AXES) / sizeof(SYNTHETIC_AXES[0]));
        }

        return SYNTHETIC_AXES;
    }

    JoystickAxesFunction realFunction = (JoystickAxesFunction) ResolveRealSymbol("glfwGetJoystickAxes");
    if (realFunction != NULL)
    {
        return realFunction(joystickId, count);
    }

    if (count != NULL)
    {
        *count = 0;
    }

    return NULL;
}

const unsigned char* glfwGetJoystickButtons(int joystickId, int* count)
{
    if (joystickId == SYNTHETIC_JOYSTICK_ID)
    {
        if (count != NULL)
        {
            *count = (int) (sizeof(SYNTHETIC_BUTTONS) / sizeof(SYNTHETIC_BUTTONS[0]));
        }

        return SYNTHETIC_BUTTONS;
    }

    JoystickButtonsFunction realFunction = (JoystickButtonsFunction) ResolveRealSymbol("glfwGetJoystickButtons");
    if (realFunction != NULL)
    {
        return realFunction(joystickId, count);
    }

    if (count != NULL)
    {
        *count = 0;
    }

    return NULL;
}

const char* glfwGetX11SelectionString(void)
{
    if (g_x11SelectionStringSet == 0)
    {
        return NULL;
    }

    return g_x11SelectionString;
}

void glfwSetX11SelectionString(const char* str)
{
    if (str == NULL)
    {
        g_x11SelectionStringSet = 0;
        g_x11SelectionString[0] = '\0';
        return;
    }

    size_t index = 0;
    while (str[index] != '\0' && index < sizeof(g_x11SelectionString) - 1)
    {
        g_x11SelectionString[index] = str[index];
        index++;
    }

    g_x11SelectionString[index] = '\0';
    g_x11SelectionStringSet = 1;
}
