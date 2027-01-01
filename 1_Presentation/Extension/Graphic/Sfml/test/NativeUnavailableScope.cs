// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:NativeUnavailableScope.cs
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
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using Alis.Extension.Graphic.Sfml.Systems;

namespace Alis.Extension.Graphic.Sfml.Test
{
    /// <summary>
    ///     Provides a scoped, re-entrant seam that simulates an unavailable native CSFML library.
    ///     The resolver only rejects the requested library inside the calling asynchronous flow
    ///     and delegates every other resolution to the runtime default loader.
    /// </summary>
    internal static class NativeUnavailableScope
    {
        /// <summary>
        ///     The library blocked in the current asynchronous flow, or null for default resolution.
        /// </summary>
        private static readonly AsyncLocal<string> BlockedLibrary = new AsyncLocal<string>();

        /// <summary>
        ///     The library blocked for every thread, or null for default resolution.
        /// </summary>
        private static volatile string myGloballyBlockedLibrary;

        /// <summary>
        ///     The library redirected in the current asynchronous flow, or null for default resolution.
        /// </summary>
        private static readonly AsyncLocal<string> RedirectedLibrary = new AsyncLocal<string>();

        /// <summary>
        ///     The native handle returned for the redirected library in the current asynchronous flow.
        /// </summary>
        private static readonly AsyncLocal<IntPtr> RedirectedHandle = new AsyncLocal<IntPtr>();

        /// <summary>
        ///     Guards the one-time resolver registration.
        /// </summary>
        private static readonly object RegistrationGate = new object();

        /// <summary>
        ///     Indicates whether the resolver has already been registered on the production assembly.
        /// </summary>
        private static bool myRegistered;

        /// <summary>
        ///     Starts a scope in which resolving the named native library fails with
        ///     <see cref="DllNotFoundException" /> before any native code executes.
        /// </summary>
        /// <param name="libraryName">The native library name to reject.</param>
        /// <returns>A disposable scope restoring the previous resolution behavior.</returns>
        internal static IDisposable Block(string libraryName)
        {
            EnsureRegistered();
            return new Scope(libraryName);
        }

        /// <summary>
        ///     Starts a process-wide scope in which resolving the named native library fails with
        ///     <see cref="DllNotFoundException" />, including from finalizer threads.
        /// </summary>
        /// <param name="libraryName">The native library name to reject.</param>
        /// <returns>A disposable scope restoring the previous resolution behavior.</returns>
        internal static IDisposable BlockAllThreads(string libraryName)
        {
            EnsureRegistered();
            return new GlobalScope(libraryName);
        }

        /// <summary>
        ///     Starts a scope in which resolving the named native library returns the supplied
        ///     native library handle instead of using the default loader.
        /// </summary>
        /// <param name="libraryName">The native library name to redirect.</param>
        /// <param name="libraryPath">The path of the native library to load.</param>
        /// <returns>A disposable scope restoring the previous resolution behavior.</returns>
        internal static IDisposable Redirect(string libraryName, string libraryPath)
        {
            EnsureRegistered();
            IntPtr handle = NativeLibrary.Load(libraryPath);
            return new RedirectScope(libraryName, handle);
        }

        /// <summary>
        ///     Creates an instance of the type without running its constructor so missing-native
        ///     wrapper entry points can be verified without touching a native handle.
        /// </summary>
        /// <typeparam name="T">The reference type to instantiate.</typeparam>
        /// <returns>The uninitialized instance.</returns>
        internal static T CreateWithoutConstructor<T>()
            where T : class
            => (T) RuntimeHelpers.GetUninitializedObject(typeof(T));

        /// <summary>
        ///     Registers the library resolver once on the production and test SFML assemblies.
        /// </summary>
        private static void EnsureRegistered()
        {
            lock (RegistrationGate)
            {
                if (myRegistered)
                {
                    return;
                }

                DllImportResolver resolver = Resolve;
                NativeLibrary.SetDllImportResolver(typeof(ObjectBase).Assembly, resolver);
                NativeLibrary.SetDllImportResolver(typeof(NativeUnavailableScope).Assembly, resolver);
                myRegistered = true;
            }
        }

        /// <summary>
        ///     Resolves a native library reference for the current asynchronous flow.
        /// </summary>
        /// <param name="libraryName">The native library name requested by the runtime.</param>
        /// <param name="assembly">The assembly declaring the native import.</param>
        /// <param name="searchPath">The search path requested by the runtime.</param>
        /// <returns>The redirected handle, or zero to let the runtime use the default loader.</returns>
        private static IntPtr Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
        {
            string blocked = BlockedLibrary.Value ?? myGloballyBlockedLibrary;
            if (blocked != null && string.Equals(blocked, libraryName, StringComparison.Ordinal))
            {
                throw new DllNotFoundException("Simulated unavailable native library '" + libraryName + "'.");
            }

            string redirected = RedirectedLibrary.Value;
            if (redirected != null && string.Equals(redirected, libraryName, StringComparison.Ordinal))
            {
                return RedirectedHandle.Value;
            }

            return IntPtr.Zero;
        }

        /// <summary>
        ///     Restores the previous blocked library when disposed.
        /// </summary>
        private sealed class Scope : IDisposable
        {
            /// <summary>
            ///     The previously blocked library in this asynchronous flow.
            /// </summary>
            private readonly string myPrevious;

            /// <summary>
            ///     Indicates whether the scope has been disposed.
            /// </summary>
            private bool myDisposed;

            /// <summary>
            ///     Initializes a new instance of the <see cref="Scope" /> class.
            /// </summary>
            /// <param name="libraryName">The library to block.</param>
            internal Scope(string libraryName)
            {
                myPrevious = BlockedLibrary.Value;
                BlockedLibrary.Value = libraryName;
            }

            /// <summary>
            ///     Restores the previous blocked library.
            /// </summary>
            public void Dispose()
            {
                if (myDisposed)
                {
                    return;
                }

                BlockedLibrary.Value = myPrevious;
                myDisposed = true;
            }
        }

        /// <summary>
        ///     Restores the previous process-wide blocked library when disposed.
        /// </summary>
        private sealed class GlobalScope : IDisposable
        {
            /// <summary>
            ///     The previously blocked library.
            /// </summary>
            private readonly string myPrevious;

            /// <summary>
            ///     Indicates whether the scope has been disposed.
            /// </summary>
            private bool myDisposed;

            /// <summary>
            ///     Initializes a new instance of the <see cref="GlobalScope" /> class.
            /// </summary>
            /// <param name="libraryName">The library to block on every thread.</param>
            internal GlobalScope(string libraryName)
            {
                myPrevious = myGloballyBlockedLibrary;
                myGloballyBlockedLibrary = libraryName;
            }

            /// <summary>
            ///     Restores the previous process-wide blocked library.
            /// </summary>
            public void Dispose()
            {
                if (myDisposed)
                {
                    return;
                }

                myGloballyBlockedLibrary = myPrevious;
                myDisposed = true;
            }
        }

        /// <summary>
        ///     Restores the previous redirected library when disposed.
        /// </summary>
        private sealed class RedirectScope : IDisposable
        {
            /// <summary>
            ///     The previously redirected library in this asynchronous flow.
            /// </summary>
            private readonly string myPreviousLibrary;

            /// <summary>
            ///     The previously redirected native handle in this asynchronous flow.
            /// </summary>
            private readonly IntPtr myPreviousHandle;

            /// <summary>
            ///     Indicates whether the scope has been disposed.
            /// </summary>
            private bool myDisposed;

            /// <summary>
            ///     Initializes a new instance of the <see cref="RedirectScope" /> class.
            /// </summary>
            /// <param name="libraryName">The library to redirect.</param>
            /// <param name="handle">The native handle to return for the library.</param>
            internal RedirectScope(string libraryName, IntPtr handle)
            {
                myPreviousLibrary = RedirectedLibrary.Value;
                myPreviousHandle = RedirectedHandle.Value;
                RedirectedLibrary.Value = libraryName;
                RedirectedHandle.Value = handle;
            }

            /// <summary>
            ///     Restores the previous redirected library and handle.
            /// </summary>
            public void Dispose()
            {
                if (myDisposed)
                {
                    return;
                }

                RedirectedLibrary.Value = myPreviousLibrary;
                RedirectedHandle.Value = myPreviousHandle;
                myDisposed = true;
            }
        }
    }
}
