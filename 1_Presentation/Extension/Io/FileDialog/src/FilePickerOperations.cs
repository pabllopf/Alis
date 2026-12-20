// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:FilePickerOperations.cs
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
using Alis.Core.Aspect.Logging;

namespace Alis.Extension.Io.FileDialog
{
    /// <summary>
    ///     Shared execution wrapper for file picker operations.
    /// </summary>
    internal static class FilePickerOperations
    {
        /// <summary>
        /// Runs the options
        /// </summary>
        /// <param name="options">The options</param>
        /// <param name="methodName">The method name</param>
        /// <param name="itemName">The item name</param>
        /// <param name="allowMultiple">The allow multiple</param>
        /// <param name="execute">The execute</param>
        /// <returns>The file picker result</returns>
        internal static FilePickerResult Run(FilePickerOptions options, string methodName, string itemName,
            bool? allowMultiple, Func<FilePickerResult> execute)
        {
            Logger.Trace($"{methodName}() called with options - Title: {options?.Title}");

            if (options == null)
            {
                return FilePickerResult.CreateError("Options cannot be null.");
            }

            try
            {
                FilePickerValidator.ValidateOptions(options);

                if (allowMultiple.HasValue)
                {
                    options.AllowMultiple = allowMultiple.Value;
                }

                return execute();
            }
            catch (Exception ex)
            {
                Logger.Error($"Error in {methodName}(): {ex.Message}");
                return FilePickerResult.CreateError($"Error picking {itemName}: {ex.Message}");
            }
        }
    }
}
