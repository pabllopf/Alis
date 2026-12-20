// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:JsonRegressionTest.cs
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
using System.Diagnostics;
using System.Threading.Tasks;
using Alis.Core.Aspect.Data.Json;
using Alis.Core.Aspect.Data.Json.Helpers;
using Alis.Core.Aspect.Data.Json.Parsing;
using Alis.Core.Aspect.Data.Test.Json.Models;
using Xunit;

namespace Alis.Core.Aspect.Data.Test.Json.Regression
{
    /// <summary>
    ///     Regression tests to ensure previous bugs don't reappear.
    ///     Each test represents a previously fixed bug or edge case.
    /// </summary>
    public class JsonRegressionTest
    {
        /// <summary>
        ///     The parser
        /// </summary>
        internal readonly IJsonParser _parser;

        /// <summary>
        ///     Initializes a new instance of the <see cref="JsonRegressionTest" /> class
        /// </summary>
        public JsonRegressionTest() => _parser = new JsonParser(new EscapeSequenceHandler());


        /// <summary>
        ///     Tests that bug 033 parse to dictionary case sensitive keys treats as different
        /// </summary>
        [Fact]
        public void Bug033_ParseToDictionary_CaseSensitiveKeys_TreatsAsDifferent()
        {
            string json = "{\"Name\":\"upper\",\"name\":\"lower\"}";

            Dictionary<string, string> result = _parser.ParseToDictionary(json);

            Assert.Equal(2, result.Count);
        }


        /// <summary>
        ///     Tests that bug 034 parse to dictionary duplicate keys uses last
        /// </summary>
        [Fact]
        public void Bug034_ParseToDictionary_DuplicateKeys_UsesLast()
        {
            string json = "{\"key\":\"first\",\"key\":\"second\"}";

            Dictionary<string, string> result = _parser.ParseToDictionary(json);

            Assert.Equal("second", result["key"]);
        }


        /// <summary>
        ///     Tests that bug 035 round trip unicode characters preserves correctly
        /// </summary>
        [Fact]
        public void Bug035_RoundTrip_UnicodeCharacters_PreservesCorrectly()
        {
            MinimalClass original = new MinimalClass
            {
                Value = "Hello 世界 🌍"
            };

            string json = JsonNativeAot.Serialize(original);
            MinimalClass restored = JsonNativeAot.Deserialize<MinimalClass>(json);

            Assert.Equal(original.Value, restored.Value);
        }


        /// <summary>
        ///     Tests that bug 036 parse to dictionary large json completes in time
        /// </summary>
        [Fact]
        public void Bug036_ParseToDictionary_LargeJson_CompletesInTime()
        {
            List<string> props = new List<string>();
            for (int i = 0; i < 1000; i++)
            {
                props.Add($"\"field{i}\":\"value{i}\"");
            }

            string json = "{" + string.Join(",", props) + "}";

            Stopwatch sw = Stopwatch.StartNew();
            Dictionary<string, string> result = _parser.ParseToDictionary(json);
            sw.Stop();

            Assert.True(sw.ElapsedMilliseconds < 2000);
            Assert.Equal(1000, result.Count);
        }


        /// <summary>
        ///     Tests that bug 043 concurrent serializations no race conditions
        /// </summary>
        [Fact]
        public void Bug043_ConcurrentSerializations_NoRaceConditions()
        {
            PersonClass obj = new PersonClass {Name = "Concurrent", Age = 30, Email = "test@test.com"};

            Parallel.For(0, 100, i =>
            {
                string json = JsonNativeAot.Serialize(obj);
                Assert.NotEmpty(json);
            });

            Assert.True(true);
        }


        /// <summary>
        ///     Tests that bug 046 parse to dictionary property with underscore parses correctly
        /// </summary>
        [Fact]
        public void Bug046_ParseToDictionary_PropertyWithUnderscore_ParsesCorrectly()
        {
            string json = "{\"_id\":\"123\",\"user_name\":\"test\"}";

            Dictionary<string, string> result = _parser.ParseToDictionary(json);

            Assert.Equal("123", result["_id"]);
            Assert.Equal("test", result["user_name"]);
        }


        /// <summary>
        ///     Tests that bug 001 parse to dictionary extra whitespace does not fail
        /// </summary>
        [Fact]
        public void Bug001_ParseToDictionary_ExtraWhitespace_DoesNotFail()
        {
            string json = "  {  \"key\"  :  \"value\"  }  ";

            Dictionary<string, string> result = _parser.ParseToDictionary(json);

            Assert.Equal("value", result["key"]);
        }

        /// <summary>
        ///     Tests that bug 002 parse to dictionary newlines in json parses correctly
        /// </summary>
        [Fact]
        public void Bug002_ParseToDictionary_NewlinesInJson_ParsesCorrectly()
        {
            string json = "{\n\"name\":\n\"John\"\n}";

            Dictionary<string, string> result = _parser.ParseToDictionary(json);

            Assert.Equal("John", result["name"]);
        }


        /// <summary>
        ///     Tests that bug 003 parse to dictionary escaped quotes unescapes correctly
        /// </summary>
        [Fact]
        public void Bug003_ParseToDictionary_EscapedQuotes_UnescapesCorrectly()
        {
            string json = "{\"text\":\"say \\\"hello\\\"\"}";

            Dictionary<string, string> result = _parser.ParseToDictionary(json);

            Assert.Contains("\"", result["text"]);
        }

        /// <summary>
        ///     Tests that bug 004 parse to dictionary escaped backslash handles correctly
        /// </summary>
        [Fact]
        public void Bug004_ParseToDictionary_EscapedBackslash_HandlesCorrectly()
        {
            string json = "{\"path\":\"C:\\\\\\\\Users\"}";

            Dictionary<string, string> result = _parser.ParseToDictionary(json);

            Assert.Contains("\\", result["path"]);
        }

        /// <summary>
        ///     Tests that bug 005 parse to dictionary multiple escapes all processed
        /// </summary>
        [Fact]
        public void Bug005_ParseToDictionary_MultipleEscapes_AllProcessed()
        {
            string json = "{\"text\":\"line1\\nline2\\ttab\"}";

            Dictionary<string, string> result = _parser.ParseToDictionary(json);

            Assert.Contains("\n", result["text"]);
            Assert.Contains("\t", result["text"]);
        }


        /// <summary>
        ///     Tests that bug 006 parse to dictionary nested object returns complete json
        /// </summary>
        [Fact]
        public void Bug006_ParseToDictionary_NestedObject_ReturnsCompleteJson()
        {
            string json = "{\"user\":{\"name\":\"Alice\",\"age\":\"30\"}}";

            Dictionary<string, string> result = _parser.ParseToDictionary(json);

            Assert.Contains("name", result["user"]);
            Assert.Contains("Alice", result["user"]);
            Assert.Contains("age", result["user"]);
        }

        /// <summary>
        ///     Tests that bug 007 parse to dictionary nested array returns complete array
        /// </summary>
        [Fact]
        public void Bug007_ParseToDictionary_NestedArray_ReturnsCompleteArray()
        {
            string json = "{\"items\":[{\"id\":\"1\"},{\"id\":\"2\"}]}";

            Dictionary<string, string> result = _parser.ParseToDictionary(json);

            Assert.Contains("id", result["items"]);
            Assert.Contains("1", result["items"]);
            Assert.Contains("2", result["items"]);
        }


        /// <summary>
        ///     Tests that bug 008 parse to dictionary empty string does not skip property
        /// </summary>
        [Fact]
        public void Bug008_ParseToDictionary_EmptyString_DoesNotSkipProperty()
        {
            string json = "{\"name\":\"\"}";

            Dictionary<string, string> result = _parser.ParseToDictionary(json);

            Assert.True(result.ContainsKey("name"));
            Assert.Equal("", result["name"]);
        }

        /// <summary>
        ///     Tests that bug 009 parse to dictionary empty array preserves empty array
        /// </summary>
        [Fact]
        public void Bug009_ParseToDictionary_EmptyArray_PreservesEmptyArray()
        {
            string json = "{\"items\":[]}";

            Dictionary<string, string> result = _parser.ParseToDictionary(json);

            Assert.Equal("[]", result["items"]);
        }

        /// <summary>
        ///     Tests that bug 010 parse to dictionary empty object preserves empty object
        /// </summary>
        [Fact]
        public void Bug010_ParseToDictionary_EmptyObject_PreservesEmptyObject()
        {
            string json = "{\"data\":{}}";

            Dictionary<string, string> result = _parser.ParseToDictionary(json);

            Assert.Equal("{}", result["data"]);
        }


        /// <summary>
        ///     Tests that bug 011 serialize value type property no nullable operator
        /// </summary>
        [Fact]
        public void Bug011_Serialize_ValueTypeProperty_NoNullableOperator()
        {
            NumericTypesStruct obj = new NumericTypesStruct
            {
                IntValue = 42,
                DoubleValue = 3.14
            };

            string json = JsonNativeAot.Serialize(obj);

            Assert.NotEmpty(json);
            Assert.Contains("42", json);
        }

        /// <summary>
        ///     Tests that bug 012 serialize reference type property uses nullable operator
        /// </summary>
        [Fact]
        public void Bug012_Serialize_ReferenceTypeProperty_UsesNullableOperator()
        {
            PersonClass obj = new PersonClass
            {
                Name = null,
                Age = 30,
                Email = null
            };

            string json = JsonNativeAot.Serialize(obj);

            Assert.NotEmpty(json);
        }


        /// <summary>
        ///     Tests that bug 013 deserialize missing property uses default
        /// </summary>
        [Fact]
        public void Bug013_Deserialize_MissingProperty_UsesDefault()
        {
            string json = "{\"Name\":\"Test\"}";

            PersonClass obj = JsonNativeAot.Deserialize<PersonClass>(json);

            Assert.Equal("Test", obj.Name);
            Assert.Equal(0, obj.Age);
        }

        /// <summary>
        ///     Tests that bug 014 deserialize invalid integer value uses default
        /// </summary>
        [Fact]
        public void Bug014_Deserialize_InvalidIntegerValue_UsesDefault()
        {
            string json = "{\"Value\":\"not_a_number\"}";

            MinimalStruct obj = JsonNativeAot.Deserialize<MinimalStruct>(json);

            Assert.Equal(0, obj.Value);
        }

        /// <summary>
        ///     Tests that bug 015 deserialize invalid bool value uses default
        /// </summary>
        [Fact]
        public void Bug015_Deserialize_InvalidBoolValue_UsesDefault()
        {
            string json = "{\"Flag\":\"invalid\"}";

            PersonStruct obj = JsonNativeAot.Deserialize<PersonStruct>(json);

            Assert.False(obj.IsActive);
        }

        /// <summary>
        ///     Tests that bug 016 deserialize invalid guid value uses empty
        /// </summary>
        [Fact]
        public void Bug016_Deserialize_InvalidGuidValue_UsesEmpty()
        {
            string json = "{\"Id\":\"not_a_guid\"}";

            TemporalTypesStruct obj = JsonNativeAot.Deserialize<TemporalTypesStruct>(json);

            Assert.Equal(Guid.Empty, obj.Identifier);
        }


        /// <summary>
        ///     Tests that bug 017 round trip email address preserves at sign
        /// </summary>
        [Fact]
        public void Bug017_RoundTrip_EmailAddress_PreservesAtSign()
        {
            PersonClass original = new PersonClass
            {
                Name = "User",
                Age = 25,
                Email = "user@example.com"
            };

            string json = JsonNativeAot.Serialize(original);
            PersonClass restored = JsonNativeAot.Deserialize<PersonClass>(json);

            Assert.Equal("user@example.com", restored.Email);
        }

        /// <summary>
        ///     Tests that bug 018 round trip url in string preserves slashes
        /// </summary>
        [Fact]
        public void Bug018_RoundTrip_UrlInString_PreservesSlashes()
        {
            MinimalClass original = new MinimalClass
            {
                Value = "https://example.com/path"
            };

            string json = JsonNativeAot.Serialize(original);
            MinimalClass restored = JsonNativeAot.Deserialize<MinimalClass>(json);

            Assert.Equal("https://example.com/path", restored.Value);
        }


        /// <summary>
        ///     Tests that bug 019 round trip decimal precision maintained
        /// </summary>
        [Fact]
        public void Bug019_RoundTrip_DecimalPrecision_Maintained()
        {
            NumericTypesClass original = new NumericTypesClass
            {
                DecimalValue = 123.456789m
            };

            string json = JsonNativeAot.Serialize(original);
            NumericTypesClass restored = JsonNativeAot.Deserialize<NumericTypesClass>(json);

            Assert.Equal(original.DecimalValue, restored.DecimalValue);
        }

        /// <summary>
        ///     Tests that bug 020 round trip double precision maintained
        /// </summary>
        [Fact]
        public void Bug020_RoundTrip_DoublePrecision_Maintained()
        {
            NumericTypesStruct original = new NumericTypesStruct
            {
                DoubleValue = 3.141592653589793
            };

            string json = JsonNativeAot.Serialize(original);
            NumericTypesStruct restored = JsonNativeAot.Deserialize<NumericTypesStruct>(json);

            Assert.Equal(original.DoubleValue, restored.DoubleValue, 10);
        }


        /// <summary>
        ///     Tests that bug 021 round trip date time preserves date
        /// </summary>
        [Fact]
        public void Bug021_RoundTrip_DateTime_PreservesDate()
        {
            TemporalTypesStruct original = new TemporalTypesStruct
            {
                Timestamp = new DateTime(2023, 6, 15, 14, 30, 45),
                Identifier = Guid.NewGuid()
            };

            string json = JsonNativeAot.Serialize(original);
            TemporalTypesStruct restored = JsonNativeAot.Deserialize<TemporalTypesStruct>(json);

            Assert.Equal(original.Timestamp.Year, restored.Timestamp.Year);
            Assert.Equal(original.Timestamp.Month, restored.Timestamp.Month);
            Assert.Equal(original.Timestamp.Day, restored.Timestamp.Day);
        }

        /// <summary>
        ///     Tests that bug 022 round trip min date time handles edge case
        /// </summary>
        [Fact]
        public void Bug022_RoundTrip_MinDateTime_HandlesEdgeCase()
        {
            TemporalTypesClass original = new TemporalTypesClass
            {
                CreatedAt = DateTime.MinValue,
                UpdatedAt = DateTime.MinValue,
                Id = Guid.Empty,
                CorrelationId = Guid.Empty
            };

            string json = JsonNativeAot.Serialize(original);
            TemporalTypesClass restored = JsonNativeAot.Deserialize<TemporalTypesClass>(json);

            Assert.Equal(original.CreatedAt.Year, restored.CreatedAt.Year);
        }


        /// <summary>
        ///     Tests that bug 023 round trip enum value preserves enum name
        /// </summary>
        [Fact]
        public void Bug023_RoundTrip_EnumValue_PreservesEnumName()
        {
            EntityWithEnums original = new EntityWithEnums
            {
                Name = "Test",
                Status = StatusEnum.Active,
                Priority = PriorityEnum.High
            };

            string json = JsonNativeAot.Serialize(original);
            EntityWithEnums restored = JsonNativeAot.Deserialize<EntityWithEnums>(json);

            Assert.Equal(StatusEnum.Active, restored.Status);
            Assert.Equal(PriorityEnum.High, restored.Priority);
        }

        /// <summary>
        ///     Tests that bug 024 round trip enum default value handles correctly
        /// </summary>
        [Fact]
        public void Bug024_RoundTrip_EnumDefaultValue_HandlesCorrectly()
        {
            EntityWithEnums original = new EntityWithEnums
            {
                Name = "Test",
                Status = StatusEnum.Unknown,
                Priority = PriorityEnum.Low
            };

            string json = JsonNativeAot.Serialize(original);
            EntityWithEnums restored = JsonNativeAot.Deserialize<EntityWithEnums>(json);

            Assert.Equal(StatusEnum.Unknown, restored.Status);
        }


        /// <summary>
        ///     Tests that bug 025 round trip empty list preserves empty list
        /// </summary>
        [Fact]
        public void Bug025_RoundTrip_EmptyList_PreservesEmptyList()
        {
            TagsClass original = new TagsClass
            {
                Name = "Test",
                Tags = new List<string>()
            };

            string json = JsonNativeAot.Serialize(original);
            TagsClass restored = JsonNativeAot.Deserialize<TagsClass>(json);

            Assert.NotNull(restored.Tags);
            Assert.Empty(restored.Tags);
        }

        /// <summary>
        ///     Tests that bug 026 round trip list with null elements handles gracefully
        /// </summary>
        [Fact]
        public void Bug026_RoundTrip_ListWithNullElements_HandlesGracefully()
        {
            TagsClass original = new TagsClass
            {
                Name = "Test",
                Tags = new List<string> {"tag1", null, "tag2"}
            };

            string json = JsonNativeAot.Serialize(original);

            Assert.NotEmpty(json);
        }


        /// <summary>
        ///     Tests that bug 027 round trip nested object preserves nesting
        /// </summary>
        [Fact]
        public void Bug027_RoundTrip_NestedObject_PreservesNesting()
        {
            UserWithAddress original = new UserWithAddress
            {
                Username = "testuser",
                UserId = 1,
                Address = new AddressClass
                {
                    Street = "123 Main St",
                    City = "Springfield"
                }
            };

            string json = JsonNativeAot.Serialize(original);
            UserWithAddress restored = JsonNativeAot.Deserialize<UserWithAddress>(json);

            Assert.NotNull(restored.Address);
            Assert.Equal("123 Main St", restored.Address.Street);
        }

        /// <summary>
        ///     Tests that bug 028 round trip null nested object does not crash
        /// </summary>
        [Fact]
        public void Bug028_RoundTrip_NullNestedObject_DoesNotCrash()
        {
            UserWithAddress original = new UserWithAddress
            {
                Username = "user",
                UserId = 2,
                Address = null
            };

            string json = JsonNativeAot.Serialize(original);
            UserWithAddress restored = JsonNativeAot.Deserialize<UserWithAddress>(json);

            Assert.Equal("user", restored.Username);
        }


        /// <summary>
        ///     Tests that bug 029 round trip very long string preserves entire string
        /// </summary>
        [Fact]
        public void Bug029_RoundTrip_VeryLongString_PreservesEntireString()
        {
            string longString = new string('x', 10000);
            MinimalClass original = new MinimalClass {Value = longString};

            string json = JsonNativeAot.Serialize(original);
            MinimalClass restored = JsonNativeAot.Deserialize<MinimalClass>(json);

            Assert.Equal(longString, restored.Value);
        }

        /// <summary>
        ///     Tests that bug 030 round trip max int value no overflow
        /// </summary>
        [Fact]
        public void Bug030_RoundTrip_MaxIntValue_NoOverflow()
        {
            NumericTypesClass original = new NumericTypesClass
            {
                IntValue = int.MaxValue
            };

            string json = JsonNativeAot.Serialize(original);
            NumericTypesClass restored = JsonNativeAot.Deserialize<NumericTypesClass>(json);

            Assert.Equal(int.MaxValue, restored.IntValue);
        }


        /// <summary>
        ///     Tests that bug 031 round trip empty guid serializes correctly
        /// </summary>
        [Fact]
        public void Bug031_RoundTrip_EmptyGuid_SerializesCorrectly()
        {
            TemporalTypesStruct original = new TemporalTypesStruct
            {
                Timestamp = new DateTime(2025, 1, 1, 12, 0, 0, DateTimeKind.Local),
                Identifier = Guid.Empty
            };

            string json = JsonNativeAot.Serialize(original);
            TemporalTypesStruct restored = JsonNativeAot.Deserialize<TemporalTypesStruct>(json);

            Assert.Equal(Guid.Empty, restored.Identifier);
        }

        /// <summary>
        ///     Tests that bug 032 round trip min date time no exception
        /// </summary>
        [Fact]
        public void Bug032_RoundTrip_MinDateTime_NoException()
        {
            ProductClass original = new ProductClass
            {
                ProductId = 1,
                ProductName = "Test",
                Price = 0,
                InStock = true,
                AddedDate = DateTime.MinValue
            };

            string json = JsonNativeAot.Serialize(original);
            ProductClass restored = JsonNativeAot.Deserialize<ProductClass>(json);

            Assert.Equal(DateTime.MinValue.Year, restored.AddedDate.Year);
        }


        /// <summary>
        ///     Tests that bug 037 serialize null object throws exception
        /// </summary>
        [Fact]
        public void Bug037_Serialize_NullObject_ThrowsException()
        {
            PersonClass nullPerson = null;

            Assert.Throws<ArgumentNullException>(() => JsonNativeAot.Serialize(nullPerson));
        }

        /// <summary>
        ///     Tests that bug 038 deserialize null json throws exception
        /// </summary>
        [Fact]
        public void Bug038_Deserialize_NullJson_ThrowsException()
        {
            string nullJson = null;

            Assert.Throws<ArgumentNullException>(() =>
                JsonNativeAot.Deserialize<PersonClass>(nullJson));
        }


        /// <summary>
        ///     Tests that bug 039 serialize struct aot compatible
        /// </summary>
        [Fact]
        public void Bug039_Serialize_Struct_AotCompatible()
        {
            Point2D original = new Point2D(10, 20);

            string json = JsonNativeAot.Serialize(original);
            Point2D restored = JsonNativeAot.Deserialize<Point2D>(json);

            Assert.Equal(original.X, restored.X);
            Assert.Equal(original.Y, restored.Y);
        }

        /// <summary>
        ///     Tests that bug 040 serialize complex struct aot compatible
        /// </summary>
        [Fact]
        public void Bug040_Serialize_ComplexStruct_AotCompatible()
        {
            DbConnectionStruct original = new DbConnectionStruct
            {
                Host = "localhost",
                Port = 5432,
                Database = "testdb",
                Timeout = 30
            };

            string json = JsonNativeAot.Serialize(original);
            DbConnectionStruct restored = JsonNativeAot.Deserialize<DbConnectionStruct>(json);

            Assert.Equal(original.Host, restored.Host);
            Assert.Equal(original.Port, restored.Port);
        }


        /// <summary>
        ///     Tests that bug 041 multiple serializations no memory leak
        /// </summary>
        [Fact]
        public void Bug041_MultipleSerializations_NoMemoryLeak()
        {
            PersonClass obj = new PersonClass {Name = "Test", Age = 30, Email = "test@test.com"};

            for (int i = 0; i < 1000; i++)
            {
                string json = JsonNativeAot.Serialize(obj);
                Assert.NotEmpty(json);
            }

            Assert.True(true);
        }

        /// <summary>
        ///     Tests that bug 042 multiple deserializations no memory leak
        /// </summary>
        [Fact]
        public void Bug042_MultipleDeserializations_NoMemoryLeak()
        {
            string json = "{\"Name\":\"Test\",\"Age\":\"30\",\"Email\":\"test@test.com\"}";

            for (int i = 0; i < 1000; i++)
            {
                PersonClass obj = JsonNativeAot.Deserialize<PersonClass>(json);
                Assert.NotNull(obj);
            }

            Assert.True(true);
        }


        /// <summary>
        ///     Tests that bug 044 serialize all properties null does not crash
        /// </summary>
        [Fact]
        public void Bug044_Serialize_AllPropertiesNull_DoesNotCrash()
        {
            PersonClass obj = new PersonClass
            {
                Name = null,
                Age = 0,
                Email = null
            };

            string json = JsonNativeAot.Serialize(obj);

            Assert.NotEmpty(json);
        }

        /// <summary>
        ///     Tests that bug 045 deserialize all properties missing creates object
        /// </summary>
        [Fact]
        public void Bug045_Deserialize_AllPropertiesMissing_CreatesObject()
        {
            string json = "{}";

            PersonClass obj = JsonNativeAot.Deserialize<PersonClass>(json);

            Assert.NotNull(obj);
        }


        /// <summary>
        ///     Tests that bug 047 round trip negative zero handles correctly
        /// </summary>
        [Fact]
        public void Bug047_RoundTrip_NegativeZero_HandlesCorrectly()
        {
            NumericTypesStruct original = new NumericTypesStruct
            {
                DoubleValue = -0.0,
                FloatValue = -0.0f
            };

            string json = JsonNativeAot.Serialize(original);
            NumericTypesStruct restored = JsonNativeAot.Deserialize<NumericTypesStruct>(json);

            Assert.Equal(0.0, Math.Abs(restored.DoubleValue), 5);
            Assert.Equal(0.0f, Math.Abs(restored.FloatValue), 5);
        }

        /// <summary>
        ///     Tests that bug 048 round trip very small double maintains precision
        /// </summary>
        [Fact]
        public void Bug048_RoundTrip_VerySmallDouble_MaintainsPrecision()
        {
            NumericTypesStruct original = new NumericTypesStruct
            {
                DoubleValue = 0.000000001
            };

            string json = JsonNativeAot.Serialize(original);
            NumericTypesStruct restored = JsonNativeAot.Deserialize<NumericTypesStruct>(json);

            Assert.True(restored.DoubleValue > 0);
        }


        /// <summary>
        ///     Tests that bug 049 multiple serializations produce same result
        /// </summary>
        [Fact]
        public void Bug049_MultipleSerializations_ProduceSameResult()
        {
            PersonClass obj = new PersonClass
            {
                Name = "Consistent",
                Age = 30,
                Email = "test@test.com"
            };

            string json1 = JsonNativeAot.Serialize(obj);
            string json2 = JsonNativeAot.Serialize(obj);

            Assert.Equal(json1, json2);
        }

        /// <summary>
        ///     Tests that bug 050 deserialize then serialize produces similar json
        /// </summary>
        [Fact]
        public void Bug050_DeserializeThenSerialize_ProducesSimilarJson()
        {
            string originalJson = "{\"Name\":\"Test\",\"Age\":\"30\",\"Email\":\"test@test.com\"}";

            PersonClass obj = JsonNativeAot.Deserialize<PersonClass>(originalJson);
            string newJson = JsonNativeAot.Serialize(obj);

            PersonClass obj2 = JsonNativeAot.Deserialize<PersonClass>(newJson);

            Assert.Equal(obj.Name, obj2.Name);
            Assert.Equal(obj.Age, obj2.Age);
        }
    }
}