// --------------------------------------------------------------------------
//  File:FarmJsonContext.cs
//  Alis: FARMING SIMULATOR - source-generated JSON metadata for the reflection-disabled ALIS runtime
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Text.Json.Serialization;

namespace Alis.Sample.FarmingSimulator
{
    /// <summary>
    /// The farm json context class
    /// </summary>
    /// <seealso cref="JsonSerializerContext"/>
    [JsonSourceGenerationOptions(IncludeFields = true, IgnoreReadOnlyProperties = true, WriteIndented = false, PropertyNameCaseInsensitive = true)]
    [JsonSerializable(typeof(FarmWorld))]
    [JsonSerializable(typeof(FarmSettings))]
    public partial class FarmJsonContext : JsonSerializerContext
    {
    }
}
