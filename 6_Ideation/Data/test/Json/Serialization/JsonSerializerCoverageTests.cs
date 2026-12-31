using System.Collections.Generic;
using Alis.Core.Aspect.Data.Json;
using Alis.Core.Aspect.Data.Json.Serialization;
using Xunit;

namespace Alis.Core.Aspect.Data.Test.Json.Serialization
{
    /// <summary>
    ///     Covers escaping, complex-value detection and fallback branches of
    ///     <see cref="JsonSerializer" />.
    /// </summary>
    public class JsonSerializerCoverageTests
    {
        private sealed class ComplexValueObject : IJsonSerializable
        {
            public IEnumerable<(string PropertyName, string Value)> GetSerializableProperties()
            {
                yield return ("Empty", string.Empty);
                yield return ("Whitespace", "   ");
                yield return ("Object", "  \t{\"a\":1}");
                yield return ("Array", "\r\n [1,2]");
                yield return ("NullValue", null);
            }
        }

        private sealed class SpecialValueObject : IJsonSerializable
        {
            public IEnumerable<(string PropertyName, string Value)> GetSerializableProperties()
            {
                yield return ("Control", "\"\\\b\f\n\r\t\u0001Z");
                yield return ("Name\"\\", "value");
            }
        }

        private sealed class NullNameObject : IJsonSerializable
        {
            public IEnumerable<(string PropertyName, string Value)> GetSerializableProperties()
            {
                yield return (null, "value");
            }
        }

        /// <summary>
        ///     Verifies empty, whitespace and padded complex values serialize with expected quoting.
        /// </summary>
        [Fact]
        public void Serialize_EmptyWhitespaceAndPaddedComplexValues_UseExpectedQuoting()
        {
            JsonSerializer serializer = new JsonSerializer();

            string json = serializer.Serialize(new ComplexValueObject());

            Assert.Equal("{\"Empty\":\"\",\"Whitespace\":\"   \",\"Object\":  \t{\"a\":1},\"Array\":\r\n [1,2]}", json);
        }

        /// <summary>
        ///     Verifies all string escape branches and property-name escaping produce valid JSON text.
        /// </summary>
        [Fact]
        public void Serialize_SpecialValuesAndNames_EscapeAllCharacters()
        {
            JsonSerializer serializer = new JsonSerializer();

            string json = serializer.Serialize(new SpecialValueObject());

            string escapedControl = "\\\"\\\\\\b\\f\\n\\r\\t\\u0001Z";
            Assert.Equal("{\"Control\":\"" + escapedControl + "\",\"Name\\\"\\\\\":\"value\"}", json);
        }

        /// <summary>
        ///     Verifies a null property name is escaped as an empty key without throwing.
        /// </summary>
        [Fact]
        public void Serialize_NullPropertyName_ProducesEmptyKey()
        {
            JsonSerializer serializer = new JsonSerializer();

            Assert.Equal("{\"\":\"value\"}", serializer.Serialize(new NullNameObject()));
        }
    }
}
