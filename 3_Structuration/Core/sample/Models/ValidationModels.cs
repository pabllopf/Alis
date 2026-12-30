using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Data.Json;

namespace Alis.Core.Sample.Models
{
    /// <summary>
    ///     Severity-like enum used to validate enum serialization.
    /// </summary>
    public enum ValidationTier
    {
        /// <summary>
        /// The basic validation tier
        /// </summary>
        Basic,
        /// <summary>
        /// The advanced validation tier
        /// </summary>
        Advanced,
        /// <summary>
        /// The boss validation tier
        /// </summary>
        Boss
    }

    /// <summary>
    ///     Nested serializable class referenced by <see cref="ValidationConfig" />.
    /// </summary>
    [Serializable]
    public partial class ValidationEndpoint
    {
        /// <summary>Gets or sets the endpoint URL.</summary>
        public Uri Url { get; set; }

        /// <summary>Gets or sets the endpoint identifier.</summary>
        public Guid Id { get; set; }

        /// <summary>Gets or sets the registered timestamp.</summary>
        public DateTime RegisteredAt { get; set; }

        /// <summary>Gets or sets the timeout duration.</summary>
        public TimeSpan Timeout { get; set; }

        /// <summary>Gets or sets the display label.</summary>
        public string Label { get; set; }
    }

    /// <summary>
    ///     Serializable value type validated by the JSON round-trip checks.
    /// </summary>
    [Serializable]
    public partial struct ValidationPoint
    {
        /// <summary>Gets or sets the X coordinate.</summary>
        public int X { get; set; }

        /// <summary>Gets or sets the Y coordinate.</summary>
        public int Y { get; set; }

        /// <summary>Gets or sets the point tags.</summary>
        public string[] Tags { get; set; }
    }

    /// <summary>
    ///     Serializable model exercising all generator-supported property shapes.
    /// </summary>
    [Serializable]
    public partial class ValidationConfig
    {
        /// <summary>Gets or sets the configuration name.</summary>
        public string Name { get; set; }

        /// <summary>Gets or sets the display name using a custom JSON name.</summary>
        [JsonNativePropertyName("display_name")]
        public string DisplayName { get; set; }

        /// <summary>Gets or sets a runtime-only value ignored by JSON.</summary>
        [JsonNativeIgnore]
        public string RuntimeSecret { get; set; }

        /// <summary>Gets or sets whether the configuration is enabled.</summary>
        public bool Enabled { get; set; }

        /// <summary>Gets or sets the retry count.</summary>
        public int Count { get; set; }

        /// <summary>Gets or sets the scale multiplier.</summary>
        public double Scale { get; set; }

        /// <summary>Gets or sets the selected tier.</summary>
        public ValidationTier Tier { get; set; }

        /// <summary>Gets or sets the tag array.</summary>
        public string[] Tags { get; set; }

        /// <summary>Gets or sets the score array.</summary>
        public int[] Scores { get; set; }

        /// <summary>Gets or sets the 2D matrix.</summary>
        public int[,] Grid { get; set; }

        /// <summary>Gets or sets the note collection.</summary>
        public List<string> Notes { get; set; }

        /// <summary>Gets or sets the label dictionary.</summary>
        public Dictionary<string, string> Labels { get; set; }

        /// <summary>Gets or sets the nested endpoint.</summary>
        public ValidationEndpoint Endpoint { get; set; }

        /// <summary>Gets or sets the creation timestamp.</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Gets or sets the configuration identifier.</summary>
        public Guid Id { get; set; }
    }
}
