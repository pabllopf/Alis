// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ModuleInitializerAttribute.cs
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

#if (NETSTANDARD || NETFRAMEWORK || NETCOREAPP) && !NET5_0_OR_GREATER && !ALIS_LEGACY_TEST_LIBRARY
// ReSharper disable once CheckNamespace
namespace System.Runtime.CompilerServices
{
    /// <summary>
    ///     Used to indicate to the compiler that a method should be called
    ///     in its containing module's initializer.
    /// </summary>
    /// <remarks>
    ///     When one or more valid methods
    ///     with this attribute are found in a compilation, the compiler will
    ///     emit a module initializer which calls each of the attributed methods.
    ///     Certain requirements are imposed on any method targeted with this attribute:
    ///     - The method must be `static`.
    ///     - The method must be an ordinary member method, as opposed to a property accessor, constructor, local function,
    ///     etc.
    ///     - The method must be parameterless.
    ///     - The method must return `void`.
    ///     - The method must not be generic or be contained in a generic type.
    ///     - The method's effective accessibility must be `internal` or `public`.
    ///     The specification for module initializers in the .NET runtime can be found here:
    ///     https://github.com/dotnet/runtime/blob/main/docs/design/specs/Ecma-335-Augments.md#module-initializer
    /// </remarks>
    [AttributeUsage(AttributeTargets.Method, Inherited = false)]
    internal sealed class ModuleInitializerAttribute : Attribute
    {
        /// <summary>
        /// </summary>
        public ModuleInitializerAttribute()
        {
        }
    }
}

#endif