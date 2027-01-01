// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:GeneratorCompileTimeBehaviorTest.cs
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
using System.Linq;
using Alis.Core.Aspect.Data.Json;
using Xunit;

namespace Alis.Core.Aspect.Data.Test.Generator
{
    /// <summary>
    ///     Verifies the behavior of the compile-time generated serialization implementation.
    /// </summary>
    public class GeneratorCompileTimeBehaviorTest
    {
        /// <summary>
        ///     Verifies that generated interfaces are implemented for classes and structs.
        /// </summary>
        [Fact]
        public void GeneratedModels_ShouldImplementSerializationInterfaces()
        {
            Assert.IsAssignableFrom<IJsonSerializable>(new GeneratedSerializationModel());
            Assert.IsAssignableFrom<IJsonDesSerializable<GeneratedSerializationModel>>(new GeneratedSerializationModel());
            Assert.IsAssignableFrom<IJsonSerializable>(new GeneratedSerializationComplex());
            Assert.IsAssignableFrom<IJsonSerializable>(new GeneratedSerializationStruct());
        }

        /// <summary>
        ///     Verifies that generated property enumeration respects attributes and base types.
        /// </summary>
        [Fact]
        public void GeneratedModel_GetSerializableProperties_ShouldRespectAttributesAndBaseProperties()
        {
            GeneratedSerializationModel model = new GeneratedSerializationModel
            {
                BaseName = "base",
                Name = "name",
                Age = 42,
                Ignored = "secret",
                Numbers = new[] {1, 2},
                Tags = new List<string> {"a", "b"},
                Map = new Dictionary<string, string> {{"k", "v"}},
                Kind = GeneratedSerializationKind.Alpha,
                Complex = new GeneratedSerializationComplex {Value = 7}
            };

            Dictionary<string, string> values = ((IJsonSerializable) model).GetSerializableProperties().ToDictionary(pair => pair.PropertyName, pair => pair.Value);

            Assert.Equal("base", values["BaseName"]);
            Assert.Equal("name", values["Name"]);
            Assert.Equal("42", values["years"]);
            Assert.False(values.ContainsKey("Age"));
            Assert.False(values.ContainsKey("Ignored"));
            Assert.False(values.ContainsKey("Private"));
            Assert.Equal("read", values["ReadOnly"]);
            Assert.Contains("1", values["Numbers"]);
            Assert.Contains("\"a\"", values["Tags"]);
            Assert.Contains("\"k\":\"v\"", values["Map"]);
            Assert.Equal("Alpha", values["Kind"]);
            Assert.Equal("{\"Value\":\"7\"}", values["Complex"]);
        }

        /// <summary>
        ///     Verifies that generated deserialization populates base and derived properties.
        /// </summary>
        [Fact]
        public void GeneratedModel_CreateFromProperties_ShouldPopulateProperties()
        {
            Dictionary<string, string> properties = new Dictionary<string, string>
            {
                {"BaseName", "base"},
                {"Name", "name"},
                {"years", "12"},
                {"Kind", "Alpha"},
                {"Numbers", "[1,2]"},
                {"Tags", "[\"a\",\"b\"]"},
                {"Map", "{\"k\":\"v\"}"},
                {"Complex", "{\"Value\":5}"}
            };

            GeneratedSerializationModel model = ((IJsonDesSerializable<GeneratedSerializationModel>) new GeneratedSerializationModel()).CreateFromProperties(properties);

            Assert.Equal("base", model.BaseName);
            Assert.Equal("name", model.Name);
            Assert.Equal(12, model.Age);
            Assert.Equal(GeneratedSerializationKind.Alpha, model.Kind);
            Assert.Equal(new[] {1, 2}, model.Numbers);
            Assert.Equal(new[] {"a", "b"}, model.Tags);
            Assert.Equal("v", model.Map["k"]);
            Assert.Equal(5, model.Complex.Value);
        }

        /// <summary>
        ///     Verifies that generated struct serialization works.
        /// </summary>
        [Fact]
        public void GeneratedStruct_CreateFromProperties_ShouldPopulateProperties()
        {
            Dictionary<string, string> properties = new Dictionary<string, string>
            {
                {"Number", "7"},
                {"Text", "text"}
            };

            GeneratedSerializationStruct value = ((IJsonDesSerializable<GeneratedSerializationStruct>) new GeneratedSerializationStruct()).CreateFromProperties(properties);

            Assert.Equal(7, value.Number);
            Assert.Equal("text", value.Text);
            Assert.Equal("7", ((IJsonSerializable) value).GetSerializableProperties().First().Value);
        }

        /// <summary>
        ///     Verifies generated ToJson and FromJson helpers round trip primitive properties.
        /// </summary>
        [Fact]
        public void GeneratedModel_ToJsonAndFromJson_ShouldRoundTrip()
        {
            GeneratedSerializationModel model = new GeneratedSerializationModel {BaseName = "b", Name = "n", Age = 9};

            string json = model.ToJson();
            GeneratedSerializationModel restored = GeneratedSerializationModel.FromJson(json);

            Assert.Contains("\"years\":\"9\"", json.Replace(" ", string.Empty));
            Assert.Equal("b", restored.BaseName);
            Assert.Equal("n", restored.Name);
            Assert.Equal(9, restored.Age);
        }
    }
}
