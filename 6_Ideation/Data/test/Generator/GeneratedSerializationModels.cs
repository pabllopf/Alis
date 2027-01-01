// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:GeneratedSerializationModels.cs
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
using System.Collections.Generic;
using Alis.Core.Aspect.Data.Json;

namespace Alis.Core.Aspect.Data.Test.Generator
{
    /// <summary>
    ///     Base model used to verify generated base property support.
    /// </summary>
    [Serializable]
    public partial class GeneratedSerializationBase
    {
        /// <summary>
        ///     Gets or sets the base name.
        /// </summary>
        public string BaseName { get; set; }
    }

    /// <summary>
    ///     Model used to verify generated serialization support at compile time.
    /// </summary>
    [Serializable]
    public partial class GeneratedSerializationModel : GeneratedSerializationBase
    {
        /// <summary>
        ///     Gets or sets the name.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        ///     Gets or sets the age.
        /// </summary>
        [JsonNativePropertyName("years")]
        public int Age { get; set; }

        /// <summary>
        ///     Gets or sets an ignored property.
        /// </summary>
        [JsonNativeIgnore]
        public string Ignored { get; set; }

        /// <summary>
        ///     Gets or sets numbers.
        /// </summary>
        public int[] Numbers { get; set; }

        /// <summary>
        ///     Gets or sets tags.
        /// </summary>
        public List<string> Tags { get; set; }

        /// <summary>
        ///     Gets or sets a dictionary.
        /// </summary>
        public Dictionary<string, string> Map { get; set; }

        /// <summary>
        ///     Gets or sets the kind.
        /// </summary>
        public GeneratedSerializationKind Kind { get; set; }

        /// <summary>
        ///     Gets or sets the complex value.
        /// </summary>
        public GeneratedSerializationComplex Complex { get; set; }

        /// <summary>
        ///     Gets the read-only value.
        /// </summary>
        public string ReadOnly => "read";

        /// <summary>
        ///     Gets or sets an indexer value.
        /// </summary>
        /// <param name="index">The index.</param>
        public string this[int index]
        {
            get => string.Empty;
            set { }
        }

        /// <summary>
        ///     Gets or sets a private property.
        /// </summary>
        private string Private { get; set; }
    }

    /// <summary>
    ///     Complex model used to verify generated serialization support.
    /// </summary>
    [Serializable]
    public partial class GeneratedSerializationComplex
    {
        /// <summary>
        ///     Gets or sets the value.
        /// </summary>
        public int Value { get; set; }
    }

    /// <summary>
    ///     Struct model used to verify generated struct serialization support.
    /// </summary>
    [Serializable]
    public partial struct GeneratedSerializationStruct
    {
        /// <summary>
        ///     Gets or sets the number.
        /// </summary>
        public int Number { get; set; }

        /// <summary>
        ///     Gets or sets the text.
        /// </summary>
        public string Text { get; set; }
    }

    /// <summary>
    ///     Enum used by generated serialization models.
    /// </summary>
    public enum GeneratedSerializationKind
    {
        /// <summary>
        ///     The none value.
        /// </summary>
        None,

        /// <summary>
        ///     The alpha value.
        /// </summary>
        Alpha
    }
}
