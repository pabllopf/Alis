// --------------------------------------------------------------------------
//  File:SphericalJsonContext.cs
//  Alis: SPHERICAL - source-generated JSON metadata for AOT/reflection-disabled ALIS runtime
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Text.Json.Serialization;

namespace Alis.Sample.Spherical
{
    /// <summary>
    /// The spherical json context class
    /// </summary>
    /// <seealso cref="JsonSerializerContext"/>
    [JsonSourceGenerationOptions(IncludeFields = true, IgnoreReadOnlyProperties = true, WriteIndented = false, PropertyNameCaseInsensitive = true)]
    [JsonSerializable(typeof(ProgressState))]
    [JsonSerializable(typeof(SphericalLevelDef))]
    [JsonSerializable(typeof(SphericalSettings))]
    public partial class SphericalJsonContext : JsonSerializerContext
    {
    }
}
