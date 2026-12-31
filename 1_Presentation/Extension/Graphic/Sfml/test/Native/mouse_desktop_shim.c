// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:mouse_desktop_shim.c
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

/*
 * Test-only native shim for the desktop mouse entry point. The production wrapper
 * declares the CSFML 2.x mouse setter with a managed vector signature while the
 * installed CSFML library expects an integer vector and an optional window pointer.
 * This shim provides the same exported symbol without touching the cursor so the
 * managed wrapper can be verified deterministically.
 */

static int g_mouseSetPositionCalls = 0;

void sfMouse_setPosition(void)
{
    g_mouseSetPositionCalls++;
}

int alis_mouse_shim_set_position_calls(void)
{
    return g_mouseSetPositionCalls;
}

void alis_mouse_shim_reset(void)
{
    g_mouseSetPositionCalls = 0;
}
