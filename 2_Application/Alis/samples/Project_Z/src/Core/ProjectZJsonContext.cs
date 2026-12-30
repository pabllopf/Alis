// --------------------------------------------------------------------------
//  File:ProjectZJsonContext.cs
//  Alis: PROJECT Z - source-generated JSON metadata for the reflection-disabled ALIS runtime
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Text.Json.Serialization;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The project json context class
    /// </summary>
    /// <seealso cref="JsonSerializerContext"/>
    [JsonSourceGenerationOptions(IncludeFields = true, IgnoreReadOnlyProperties = true, WriteIndented = false, PropertyNameCaseInsensitive = true)]
    [JsonSerializable(typeof(ProjectZSaveContainer))]
    [JsonSerializable(typeof(ProjectZSettings))]
    public partial class ProjectZJsonContext : JsonSerializerContext
    {
    }
}
