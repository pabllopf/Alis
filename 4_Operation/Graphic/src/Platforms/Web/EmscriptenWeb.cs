// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:EmscriptenWeb.cs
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

using System;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Alis.Core.Graphic.Platforms.Web
{
    /// <summary>
    ///     EmscriptenWeb provides JavaScript interop for WebAssembly applications
    ///     Handles communication with JavaScript functions for DOM manipulation,
    ///     input event handling, and browser APIs
    /// </summary>
    
    [ExcludeFromCodeCoverage]
    public static class EmscriptenWeb
    {
        /// <summary>
        /// The emscripten lib
        /// </summary>
        private const string EmscriptenLib = "emscripten";

        // =====================================================================

        /// <summary>
        /// Registers the keyboard callbacks native using the specified on key down callback
        /// </summary>
        /// <param name="onKeyDownCallback">The on key down callback</param>
        /// <param name="onKeyUpCallback">The on key up callback</param>
        /// <param name="onCharInputCallback">The on char input callback</param>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "registerKeyboardCallbacks", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern void RegisterKeyboardCallbacksNative(
            IntPtr onKeyDownCallback,
            IntPtr onKeyUpCallback,
            IntPtr onCharInputCallback);

        /// <summary>
        /// Registers the mouse callbacks native using the specified on mouse move callback
        /// </summary>
        /// <param name="onMouseMoveCallback">The on mouse move callback</param>
        /// <param name="onMouseDownCallback">The on mouse down callback</param>
        /// <param name="onMouseUpCallback">The on mouse up callback</param>
        /// <param name="onMouseWheelCallback">The on mouse wheel callback</param>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "registerMouseCallbacks", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern void RegisterMouseCallbacksNative(
            IntPtr onMouseMoveCallback,
            IntPtr onMouseDownCallback,
            IntPtr onMouseUpCallback,
            IntPtr onMouseWheelCallback);

        /// <summary>
        /// Registers the gamepad callbacks native using the specified on gamepad connect callback
        /// </summary>
        /// <param name="onGamepadConnectCallback">The on gamepad connect callback</param>
        /// <param name="onGamepadDisconnectCallback">The on gamepad disconnect callback</param>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "registerGamepadCallbacks", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern void RegisterGamepadCallbacksNative(
            IntPtr onGamepadConnectCallback,
            IntPtr onGamepadDisconnectCallback);

        /// <summary>
        /// Registers the window callbacks native using the specified on window resize callback
        /// </summary>
        /// <param name="onWindowResizeCallback">The on window resize callback</param>
        /// <param name="onWindowCloseCallback">The on window close callback</param>
        /// <param name="onWindowFocusCallback">The on window focus callback</param>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "registerWindowCallbacks", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern void RegisterWindowCallbacksNative(
            IntPtr onWindowResizeCallback,
            IntPtr onWindowCloseCallback,
            IntPtr onWindowFocusCallback);

        /// <summary>Installs JavaScript listeners for WebGL context loss and restoration.</summary>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "installWebGLContextCallbacks", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern void InstallWebGLContextCallbacksNative();

        /// <summary>Returns non-zero when the canvas WebGL context is currently lost.</summary>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "isWebGLContextLost", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern int IsWebGLContextLostNative();

        /// <summary>Returns how many times the canvas WebGL context has been restored.</summary>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "getWebGLContextRestoreCount", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern int GetWebGLContextRestoreCountNative();

        /// <summary>
        /// Gets the connected gamepads native
        /// </summary>
        /// <returns>The int ptr</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "getConnectedGamepads", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern IntPtr GetConnectedGamepadsNative();

        /// <summary>
        /// Gets the gamepad axes native using the specified gamepad index
        /// </summary>
        /// <param name="gamepadIndex">The gamepad index</param>
        /// <returns>The int ptr</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "getGamepadAxes", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern IntPtr GetGamepadAxesNative(int gamepadIndex);

        /// <summary>
        /// Gets the gamepad buttons native using the specified gamepad index
        /// </summary>
        /// <param name="gamepadIndex">The gamepad index</param>
        /// <returns>The int ptr</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "getGamepadButtons", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern IntPtr GetGamepadButtonsNative(int gamepadIndex);

        /// <summary>
        /// Gets the array length using the specified array ptr
        /// </summary>
        /// <param name="arrayPtr">The array ptr</param>
        /// <returns>The int</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "getArrayLength", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern int GetArrayLength(IntPtr arrayPtr);

        /// <summary>
        /// Gets the array int element using the specified array ptr
        /// </summary>
        /// <param name="arrayPtr">The array ptr</param>
        /// <param name="index">The index</param>
        /// <returns>The int</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "getArrayIntElement", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern int GetArrayIntElement(IntPtr arrayPtr, int index);

        /// <summary>
        /// Gets the array float element using the specified array ptr
        /// </summary>
        /// <param name="arrayPtr">The array ptr</param>
        /// <param name="index">The index</param>
        /// <returns>The float</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "getArrayFloatElement", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern float GetArrayFloatElement(IntPtr arrayPtr, int index);

        /// <summary>
        /// Gets the array bool element using the specified array ptr
        /// </summary>
        /// <param name="arrayPtr">The array ptr</param>
        /// <param name="index">The index</param>
        /// <returns>The bool</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "getArrayBoolElement", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern bool GetArrayBoolElement(IntPtr arrayPtr, int index);

        /// <summary>
        /// Frees the array using the specified array ptr
        /// </summary>
        /// <param name="arrayPtr">The array ptr</param>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "freeArray", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern void FreeArray(IntPtr arrayPtr);

        /// <summary>
        /// Shows the canvas native
        /// </summary>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "showCanvas", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern void ShowCanvasNative();

        /// <summary>
        /// Hides the canvas native
        /// </summary>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "hideCanvas", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern void HideCanvasNative();

        /// <summary>
        /// Sets the window title native using the specified title
        /// </summary>
        /// <param name="title">The title</param>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "setWindowTitle", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern void SetWindowTitleNative(string title);

        /// <summary>Sets whether the browser pointer is visible over the canvas.</summary>
        /// <param name="visible">Non-zero to show the pointer, zero to hide it.</param>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "setCursorVisible", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern void SetCursorVisibleNative(int visible);

        /// <summary>
        /// Sets the canvas size native using the specified width
        /// </summary>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "setCanvasSize", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern void SetCanvasSizeNative(int width, int height);

        /// <summary>
        ///     Resizes the canvas backing store to match the current browser viewport.
        /// </summary>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "syncCanvasToViewport", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern void SyncCanvasToViewportNative();

        /// <summary>
        ///     Gets the viewport width native.
        /// </summary>
        /// <returns>The viewport width in CSS pixels.</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "getViewportWidth", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern int GetViewportWidthNative();

        /// <summary>
        ///     Gets the viewport height native.
        /// </summary>
        /// <returns>The viewport height in CSS pixels.</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "getViewportHeight", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern int GetViewportHeightNative();

        /// <summary>
        ///     Gets the canvas backing-store width native.
        /// </summary>
        /// <returns>The canvas width in physical pixels.</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "getCanvasPixelWidth", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern int GetCanvasPixelWidthNative();

        /// <summary>
        ///     Gets the canvas backing-store height native.
        /// </summary>
        /// <returns>The canvas height in physical pixels.</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "getCanvasPixelHeight", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern int GetCanvasPixelHeightNative();

        /// <summary>
        /// Sets the window icon native using the specified icon path
        /// </summary>
        /// <param name="iconPath">The icon path</param>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "setWindowIcon", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern void SetWindowIconNative(string iconPath);

        /// <summary>
        /// Gets the window position x native
        /// </summary>
        /// <returns>The int</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "getWindowPositionX", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern int GetWindowPositionXNative();

        /// <summary>
        /// Gets the window position y native
        /// </summary>
        /// <returns>The int</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "getWindowPositionY", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern int GetWindowPositionYNative();

        /// <summary>
        /// Gets the device pixel ratio native
        /// </summary>
        /// <returns>The float</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "getDevicePixelRatio", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern float GetDevicePixelRatioNative();

        /// <summary>
        /// Requests the fullscreen native
        /// </summary>
        /// <returns>The bool</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "requestFullscreen", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern bool RequestFullscreenNative();

        /// <summary>
        /// Exits the fullscreen native
        /// </summary>
        /// <returns>The bool</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "exitFullscreen", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern bool ExitFullscreenNative();

        /// <summary>
        /// Ises the fullscreen enabled native
        /// </summary>
        /// <returns>The bool</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "isFullscreenEnabled", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern bool IsFullscreenEnabledNative();

        /// <summary>
        /// Locks the pointer native
        /// </summary>
        /// <returns>The bool</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "lockPointer", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern bool LockPointerNative();

        /// <summary>
        /// Unlocks the pointer native
        /// </summary>
        /// <returns>The bool</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "unlockPointer", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern bool UnlockPointerNative();

        /// <summary>
        /// Ises the pointer locked native
        /// </summary>
        /// <returns>The bool</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "isPointerLocked", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern bool IsPointerLockedNative();

        /// <summary>
        /// Vibrates the gamepad native using the specified gamepad index
        /// </summary>
        /// <param name="gamepadIndex">The gamepad index</param>
        /// <param name="leftMotor">The left motor</param>
        /// <param name="rightMotor">The right motor</param>
        /// <param name="duration">The duration</param>
        /// <returns>The bool</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "vibrateGamepad", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern bool VibrateGamepadNative(int gamepadIndex, float leftMotor, float rightMotor, float duration);

        /// <summary>
        /// Gets the system time ms native
        /// </summary>
        /// <returns>The double</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "getSystemTimeMs", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern double GetSystemTimeMsNative();

        /// <summary>
        /// Opens the file dialog native using the specified mime types
        /// </summary>
        /// <param name="mimeTypes">The mime types</param>
        /// <returns>The int ptr</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "openFileDialog", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern IntPtr OpenFileDialogNative(string mimeTypes);

        /// <summary>
        /// Saves the file native using the specified filename
        /// </summary>
        /// <param name="filename">The filename</param>
        /// <param name="data">The data</param>
        /// <param name="dataLength">The data length</param>
        /// <returns>The bool</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "saveFile", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern bool SaveFileNative(string filename, byte[] data, int dataLength);

        /// <summary>
        /// Reads a persistent browser storage value.
        /// </summary>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "alisStorageGet", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern IntPtr StorageGetNative(string key);

        /// <summary>
        /// Writes a persistent browser storage value.
        /// </summary>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "alisStorageSet", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern int StorageSetNative(string key, string value);

        /// <summary>
        /// Removes a persistent browser storage value.
        /// </summary>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "alisStorageRemove", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern void StorageRemoveNative(string key);

        /// <summary>
        /// Reads the keys matching a prefix from persistent browser storage.
        /// </summary>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "alisStorageKeys", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern IntPtr StorageKeysNative(string prefix);

        /// <summary>
        /// Releases a string allocated by the browser storage bridge.
        /// </summary>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "alisStorageFree", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern void StorageFreeNative(IntPtr pointer);

        /// <summary>
        /// Copies the to clipboard native using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <returns>The bool</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "copyToClipboard", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern bool CopyToClipboardNative(string text);

        /// <summary>
        /// Pastes the from clipboard native
        /// </summary>
        /// <returns>The int ptr</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "pasteFromClipboard", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern IntPtr PasteFromClipboardNative();

        /// <summary>
        /// Shows the alert native using the specified message
        /// </summary>
        /// <param name="message">The message</param>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "showAlert", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern void ShowAlertNative(string message);

        /// <summary>
        /// Shows the confirm native using the specified message
        /// </summary>
        /// <param name="message">The message</param>
        /// <returns>The bool</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "showConfirm", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern bool ShowConfirmNative(string message);

        /// <summary>
        /// Gets the language native
        /// </summary>
        /// <returns>The int ptr</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "getLanguage", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern IntPtr GetLanguageNative();

        /// <summary>
        /// Ises the online native
        /// </summary>
        /// <returns>The bool</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "isOnline", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern bool IsOnlineNative();

        /// <summary>
        /// Gets the battery level native
        /// </summary>
        /// <returns>The float</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "getBatteryLevel", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern float GetBatteryLevelNative();

        /// <summary>
        /// Ises the charging native
        /// </summary>
        /// <returns>The bool</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "isCharging", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern bool IsChargingNative();

        /// <summary>
        /// Gets the orientation native
        /// </summary>
        /// <returns>The int</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "getOrientation", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern int GetOrientationNative();

        /// <summary>
        /// Requests the camera permission native
        /// </summary>
        /// <returns>The bool</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "requestCameraPermission", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern bool RequestCameraPermissionNative();

        /// <summary>
        /// Requests the microphone permission native
        /// </summary>
        /// <returns>The bool</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "requestMicrophonePermission", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern bool RequestMicrophonePermissionNative();

        /// <summary>
        /// Consoles the log native using the specified message
        /// </summary>
        /// <param name="message">The message</param>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "consoleLog", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern void ConsoleLogNative(string message);

        /// <summary>
        /// Consoles the warn native using the specified message
        /// </summary>
        /// <param name="message">The message</param>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "consoleWarn", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern void ConsoleWarnNative(string message);

        /// <summary>
        /// Consoles the error native using the specified message
        /// </summary>
        /// <param name="message">The message</param>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "consoleError", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern void ConsoleErrorNative(string message);

        /// <summary>
        /// Opens the URL native using the specified url
        /// </summary>
        /// <param name="url">The URL</param>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "openUrl", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern void OpenUrlNative(string url);

        // =====================================================================

        /// <summary>
        /// Gets the current keyboard modifier flags (Shift=1, Control=2, Alt=4)
        /// </summary>
        /// <returns>The modifier bit mask</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(EmscriptenLib, EntryPoint = "getModifierFlags", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static extern int GetModifierFlagsNative();

        /// <summary>
        ///     Wrapper for the Emscripten keyboard modifier flags.
        /// </summary>
        /// <returns>Bit mask where 1 is Shift, 2 is Control and 4 is Alt.</returns>
        public static int GetModifierFlags()
        {
            return GetModifierFlagsNative();
        }

        /// <summary>
        ///     Registers keyboard event callbacks with JavaScript handler
        /// </summary>
        public static void RegisterKeyboardCallbacks(
            IntPtr onKeyDownCallback,
            IntPtr onKeyUpCallback,
            IntPtr onCharInputCallback)
        {
            RegisterKeyboardCallbacksNative(onKeyDownCallback, onKeyUpCallback, onCharInputCallback);
        }

        /// <summary>
        ///     Registers mouse event callbacks with JavaScript handler
        /// </summary>
        public static void RegisterMouseCallbacks(
            IntPtr onMouseMoveCallback,
            IntPtr onMouseDownCallback,
            IntPtr onMouseUpCallback,
            IntPtr onMouseWheelCallback)
        {
            RegisterMouseCallbacksNative(onMouseMoveCallback, onMouseDownCallback, onMouseUpCallback, onMouseWheelCallback);
        }

        /// <summary>
        ///     Registers gamepad event callbacks with JavaScript handler
        /// </summary>
        public static void RegisterGamepadCallbacks(
            IntPtr onGamepadConnectCallback,
            IntPtr onGamepadDisconnectCallback)
        {
            RegisterGamepadCallbacksNative(onGamepadConnectCallback, onGamepadDisconnectCallback);
        }

        /// <summary>
        ///     Registers window event callbacks with JavaScript handler
        /// </summary>
        public static void RegisterWindowCallbacks(
            IntPtr onWindowResizeCallback,
            IntPtr onWindowCloseCallback,
            IntPtr onWindowFocusCallback)
        {
            RegisterWindowCallbacksNative(onWindowResizeCallback, onWindowCloseCallback, onWindowFocusCallback);
        }

        /// <summary>
        ///     Wrapper to safely get connected gamepads as a managed array
        /// </summary>
        public static int[] GetConnectedGamepads()
        {
            IntPtr nativeArray = GetConnectedGamepadsNative();
            if (nativeArray == IntPtr.Zero)
            {
                return Array.Empty<int>();
            }

            int length = GetArrayLength(nativeArray);
            int[] result = new int[length];

            for (int i = 0; i < length; i++)
            {
                result[i] = GetArrayIntElement(nativeArray, i);
            }

            FreeArray(nativeArray);
            return result;
        }

        /// <summary>
        ///     Copies the connected gamepad indices into the supplied destination span.
        /// </summary>
        /// <param name="destination">The destination span for connected gamepad indices.</param>
        /// <returns>The total number of connected gamepads.</returns>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public static int GetConnectedGamepads(Span<int> destination)
        {
            IntPtr nativeArray = GetConnectedGamepadsNative();
            if (nativeArray == IntPtr.Zero)
            {
                return 0;
            }

            int length = GetArrayLength(nativeArray);
            int copyLength = Math.Min(length, destination.Length);
            for (int i = 0; i < copyLength; i++)
            {
                destination[i] = GetArrayIntElement(nativeArray, i);
            }

            FreeArray(nativeArray);
            return length;
        }

        /// <summary>
        ///     Wrapper to safely get gamepad axes as a managed array
        /// </summary>
        public static float[] GetGamepadAxes(int gamepadIndex)
        {
            IntPtr nativeArray = GetGamepadAxesNative(gamepadIndex);
            if (nativeArray == IntPtr.Zero)
            {
                return Array.Empty<float>();
            }

            int length = GetArrayLength(nativeArray);
            float[] result = new float[length];

            for (int i = 0; i < length; i++)
            {
                result[i] = GetArrayFloatElement(nativeArray, i);
            }

            FreeArray(nativeArray);
            return result;
        }

        /// <summary>
        ///     Copies the gamepad axes into the supplied destination span.
        /// </summary>
        /// <param name="gamepadIndex">The gamepad index.</param>
        /// <param name="destination">The destination span for axis values.</param>
        /// <returns>The total number of axes.</returns>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public static int GetGamepadAxes(int gamepadIndex, Span<float> destination)
        {
            IntPtr nativeArray = GetGamepadAxesNative(gamepadIndex);
            if (nativeArray == IntPtr.Zero)
            {
                return 0;
            }

            int length = GetArrayLength(nativeArray);
            int copyLength = Math.Min(length, destination.Length);
            for (int i = 0; i < copyLength; i++)
            {
                destination[i] = GetArrayFloatElement(nativeArray, i);
            }

            FreeArray(nativeArray);
            return length;
        }

        /// <summary>
        ///     Wrapper to safely get gamepad buttons as a managed array
        /// </summary>
        public static bool[] GetGamepadButtons(int gamepadIndex)
        {
            IntPtr nativeArray = GetGamepadButtonsNative(gamepadIndex);
            if (nativeArray == IntPtr.Zero)
            {
                return Array.Empty<bool>();
            }

            int length = GetArrayLength(nativeArray);
            bool[] result = new bool[length];

            for (int i = 0; i < length; i++)
            {
                result[i] = GetArrayBoolElement(nativeArray, i);
            }

            FreeArray(nativeArray);
            return result;
        }

        /// <summary>
        ///     Copies the gamepad buttons into the supplied destination span.
        /// </summary>
        /// <param name="gamepadIndex">The gamepad index.</param>
        /// <param name="destination">The destination span for button states.</param>
        /// <returns>The total number of buttons.</returns>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public static int GetGamepadButtons(int gamepadIndex, Span<bool> destination)
        {
            IntPtr nativeArray = GetGamepadButtonsNative(gamepadIndex);
            if (nativeArray == IntPtr.Zero)
            {
                return 0;
            }

            int length = GetArrayLength(nativeArray);
            int copyLength = Math.Min(length, destination.Length);
            for (int i = 0; i < copyLength; i++)
            {
                destination[i] = GetArrayBoolElement(nativeArray, i);
            }

            FreeArray(nativeArray);
            return length;
        }

        /// <summary>Installs WebGL context loss/restore listeners on the canvas.</summary>
        public static void InstallWebGLContextCallbacks()
        {
            InstallWebGLContextCallbacksNative();
        }

        /// <summary>Gets whether the canvas WebGL context is currently lost.</summary>
        public static bool IsWebGLContextLost()
        {
            return IsWebGLContextLostNative() != 0;
        }

        /// <summary>Gets the number of completed WebGL context restorations.</summary>
        public static int GetWebGLContextRestoreCount()
        {
            return GetWebGLContextRestoreCountNative();
        }

        /// <summary>
        ///     Shows the canvas element
        /// </summary>
        public static void ShowCanvas()
        {
            ShowCanvasNative();
        }

        /// <summary>
        ///     Hides the canvas element
        /// </summary>
        public static void HideCanvas()
        {
            HideCanvasNative();
        }

        /// <summary>
        ///     Sets the window title
        /// </summary>
        public static void SetWindowTitle(string title)
        {
            SetWindowTitleNative(title);
        }

        /// <summary>Shows or hides the browser pointer over the canvas.</summary>
        /// <param name="visible">True to show the default pointer, false to hide it.</param>
        public static void SetCursorVisible(bool visible)
        {
            SetCursorVisibleNative(visible ? 1 : 0);
        }

        /// <summary>
        ///     Sets the canvas size
        /// </summary>
        public static void SetCanvasSize(int width, int height)
        {
            SetCanvasSizeNative(width, height);
        }

        /// <summary>
        ///     Sizes the canvas backing store to the browser viewport and fits its CSS box to the
        ///     viewport so the whole game remains visible.
        /// </summary>
        public static void SyncCanvasToViewport()
        {
            SyncCanvasToViewportNative();
        }

        /// <summary>
        ///     Gets the browser viewport width in CSS pixels.
        /// </summary>
        /// <returns>The viewport width.</returns>
        public static int GetViewportWidth()
        {
            return GetViewportWidthNative();
        }

        /// <summary>
        ///     Gets the browser viewport height in CSS pixels.
        /// </summary>
        /// <returns>The viewport height.</returns>
        public static int GetViewportHeight()
        {
            return GetViewportHeightNative();
        }

        /// <summary>
        ///     Gets the canvas backing-store width in physical pixels.
        /// </summary>
        /// <returns>The canvas pixel width.</returns>
        public static int GetCanvasPixelWidth()
        {
            return GetCanvasPixelWidthNative();
        }

        /// <summary>
        ///     Gets the canvas backing-store height in physical pixels.
        /// </summary>
        /// <returns>The canvas pixel height.</returns>
        public static int GetCanvasPixelHeight()
        {
            return GetCanvasPixelHeightNative();
        }

        /// <summary>
        ///     Sets the window icon from a data URI
        /// </summary>
        public static void SetWindowIcon(string iconPath)
        {
            SetWindowIconNative(iconPath);
        }

        /// <summary>
        ///     Gets the window position X
        /// </summary>
        public static int GetWindowPositionX()
        {
            return GetWindowPositionXNative();
        }

        /// <summary>
        ///     Gets the window position Y
        /// </summary>
        public static int GetWindowPositionY()
        {
            return GetWindowPositionYNative();
        }

        /// <summary>
        ///     Gets the device pixel ratio for high DPI displays
        /// </summary>
        public static float GetDevicePixelRatio()
        {
            return GetDevicePixelRatioNative();
        }

        /// <summary>
        ///     Requests the browser to enter fullscreen mode
        /// </summary>
        public static bool RequestFullscreen()
        {
            return RequestFullscreenNative();
        }

        /// <summary>
        ///     Exits fullscreen mode
        /// </summary>
        public static bool ExitFullscreen()
        {
            return ExitFullscreenNative();
        }

        /// <summary>
        ///     Checks if the browser is currently in fullscreen mode
        /// </summary>
        public static bool IsFullscreenEnabled()
        {
            return IsFullscreenEnabledNative();
        }

        /// <summary>
        ///     Locks the pointer and hides the cursor
        /// </summary>
        public static bool LockPointer()
        {
            return LockPointerNative();
        }

        /// <summary>
        ///     Unlocks the pointer and shows the cursor
        /// </summary>
        public static bool UnlockPointer()
        {
            return UnlockPointerNative();
        }

        /// <summary>
        ///     Checks if the pointer is currently locked
        /// </summary>
        public static bool IsPointerLocked()
        {
            return IsPointerLockedNative();
        }

        /// <summary>
        ///     Vibrates the gamepad (if supported by hardware)
        /// </summary>
        public static bool VibrateGamepad(int gamepadIndex, float leftMotor, float rightMotor, float duration)
        {
            return VibrateGamepadNative(gamepadIndex, leftMotor, rightMotor, duration);
        }

        /// <summary>
        ///     Gets the current system time in milliseconds
        /// </summary>
        public static double GetSystemTimeMs()
        {
            return GetSystemTimeMsNative();
        }

        /// <summary>
        ///     Managed wrapper for file picker dialog
        /// </summary>
        public static string OpenFileDialog(string mimeTypes = "*/*")
        {
            IntPtr resultPtr = OpenFileDialogNative(mimeTypes ?? "*/*");
            if (resultPtr == IntPtr.Zero)
            {
                return null;
            }

            return Marshal.PtrToStringAnsi(resultPtr);
        }

        /// <summary>
        ///     Saves a file to the user's downloads folder
        /// </summary>
        public static bool SaveFile(string filename, byte[] data, int dataLength)
        {
            return SaveFileNative(filename, data, dataLength);
        }

        /// <summary>
        ///     Gets a persistent value from browser storage, or null when missing.
        /// </summary>
        public static string StorageGet(string key)
        {
            IntPtr pointer = StorageGetNative(key ?? string.Empty);
            if (pointer == IntPtr.Zero)
            {
                return null;
            }

            try
            {
                return ReadUtf8NullTerminated(pointer);
            }
            finally
            {
                StorageFreeNative(pointer);
            }
        }

        /// <summary>
        ///     Sets a persistent value in browser storage.
        /// </summary>
        public static bool StorageSet(string key, string value)
        {
            return StorageSetNative(key ?? string.Empty, value ?? string.Empty) != 0;
        }

        /// <summary>
        ///     Removes a persistent value from browser storage.
        /// </summary>
        public static void StorageRemove(string key)
        {
            StorageRemoveNative(key ?? string.Empty);
        }

        /// <summary>
        ///     Gets the keys in browser storage that start with the given prefix.
        /// </summary>
        public static string[] StorageKeys(string prefix)
        {
            IntPtr pointer = StorageKeysNative(prefix ?? string.Empty);
            if (pointer == IntPtr.Zero)
            {
                return Array.Empty<string>();
            }

            try
            {
                string text = ReadUtf8NullTerminated(pointer);
                if (string.IsNullOrEmpty(text))
                {
                    return Array.Empty<string>();
                }

                return text.Split(new[] {'\n'}, StringSplitOptions.RemoveEmptyEntries);
            }
            finally
            {
                StorageFreeNative(pointer);
            }
        }

        /// <summary>
        /// Reads the utf 8 null terminated using the specified pointer
        /// </summary>
        /// <param name="pointer">The pointer</param>
        /// <returns>The string</returns>
        private static string ReadUtf8NullTerminated(IntPtr pointer)
        {
            if (pointer == IntPtr.Zero)
            {
                return null;
            }

            System.Collections.Generic.List<byte> bytes = new System.Collections.Generic.List<byte>(32);
            int offset = 0;
            while (true)
            {
                byte value = Marshal.ReadByte(pointer, offset++);
                if (value == 0)
                {
                    break;
                }

                bytes.Add(value);
            }

            return System.Text.Encoding.UTF8.GetString(bytes.ToArray());
        }

        /// <summary>
        ///     Copies text to the clipboard
        /// </summary>
        public static bool CopyToClipboard(string text)
        {
            return CopyToClipboardNative(text);
        }

        /// <summary>
        ///     Managed wrapper for clipboard paste
        /// </summary>
        public static string PasteFromClipboard()
        {
            IntPtr resultPtr = PasteFromClipboardNative();
            if (resultPtr == IntPtr.Zero)
            {
                return null;
            }

            return Marshal.PtrToStringAnsi(resultPtr);
        }

        /// <summary>
        ///     Shows an alert dialog
        /// </summary>
        public static void ShowAlert(string message)
        {
            ShowAlertNative(message);
        }

        /// <summary>
        ///     Shows a confirmation dialog and returns true if user clicks OK
        /// </summary>
        public static bool ShowConfirm(string message)
        {
            return ShowConfirmNative(message);
        }

        /// <summary>
        ///     Managed wrapper for getting browser language
        /// </summary>
        public static string GetLanguage()
        {
            IntPtr resultPtr = GetLanguageNative();
            if (resultPtr == IntPtr.Zero)
            {
                return "en";
            }

            string result = Marshal.PtrToStringAnsi(resultPtr);
            return result ?? "en";
        }

        /// <summary>
        ///     Checks if the browser is online
        /// </summary>
        public static bool IsOnline()
        {
            return IsOnlineNative();
        }

        /// <summary>
        ///     Gets the battery status (if available)
        /// </summary>
        public static float GetBatteryLevel()
        {
            return GetBatteryLevelNative();
        }

        /// <summary>
        ///     Checks if the device is charging
        /// </summary>
        public static bool IsCharging()
        {
            return IsChargingNative();
        }

        /// <summary>
        ///     Gets the device orientation (portrait or landscape)
        /// </summary>
        public static int GetOrientation()
        {
            return GetOrientationNative();
        }

        /// <summary>
        ///     Requests permission to use the camera
        /// </summary>
        public static bool RequestCameraPermission()
        {
            return RequestCameraPermissionNative();
        }

        /// <summary>
        ///     Requests permission to use the microphone
        /// </summary>
        public static bool RequestMicrophonePermission()
        {
            return RequestMicrophonePermissionNative();
        }

        /// <summary>
        ///     Logs a message to the browser console
        /// </summary>
        public static void ConsoleLog(string message)
        {
            ConsoleLogNative(message);
        }

        /// <summary>
        ///     Logs a warning to the browser console
        /// </summary>
        public static void ConsoleWarn(string message)
        {
            ConsoleWarnNative(message);
        }

        /// <summary>
        ///     Logs an error to the browser console
        /// </summary>
        public static void ConsoleError(string message)
        {
            ConsoleErrorNative(message);
        }

        /// <summary>
        ///     Opens a URL in a new browser tab.
        /// </summary>
        /// <param name="url">The URL to open.</param>
        public static void OpenUrl(string url)
        {
            OpenUrlNative(url);
        }
    }
}
