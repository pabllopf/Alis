// --------------------------------------------------------------------------
//  File:PoolJsonContext.cs
//  Alis: POOL LEGENDS - source-generated JSON metadata for the reflection-disabled ALIS runtime
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Text.Json.Serialization;

namespace Alis.Sample.PoolLegends
{
    /// <summary>
    /// The pool json context class
    /// </summary>
    /// <seealso cref="JsonSerializerContext"/>
    [JsonSourceGenerationOptions(IncludeFields = true, IgnoreReadOnlyProperties = true, WriteIndented = false, PropertyNameCaseInsensitive = true)]
    [JsonSerializable(typeof(PoolProfile))]
    [JsonSerializable(typeof(PoolSettings))]
    [JsonSerializable(typeof(PoolScenario))]
    [JsonSerializable(typeof(PoolMatchSnapshot))]
    public partial class PoolJsonContext : JsonSerializerContext
    {
    }
}
