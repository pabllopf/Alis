using System;
using System.Collections.Generic;
using System.Text;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>Kind of transient or persistent resource used by the 2D render graph.</summary>
    public enum SceneRenderResourceKind2D
    {
        /// <summary>
        /// The color target scene render resource kind
        /// </summary>
        ColorTarget,
        /// <summary>
        /// The texture scene render resource kind
        /// </summary>
        Texture,
        /// <summary>
        /// The buffer scene render resource kind
        /// </summary>
        Buffer
    }

    /// <summary>Kind of pass described by the 2D render graph.</summary>
    public enum SceneRenderPassKind2D
    {
        /// <summary>
        /// The clear scene render pass kind
        /// </summary>
        Clear,
        /// <summary>
        /// The background scene render pass kind
        /// </summary>
        Background,
        /// <summary>
        /// The scene scene render pass kind
        /// </summary>
        Scene,
        /// <summary>
        /// The tilemap scene render pass kind
        /// </summary>
        Tilemap,
        /// <summary>
        /// The lighting scene render pass kind
        /// </summary>
        Lighting,
        /// <summary>
        /// The post process scene render pass kind
        /// </summary>
        PostProcess,
        /// <summary>
        /// The ui scene render pass kind
        /// </summary>
        Ui,
        /// <summary>
        /// The present scene render pass kind
        /// </summary>
        Present,
        /// <summary>
        /// The custom scene render pass kind
        /// </summary>
        Custom
    }

    /// <summary>Describes one resource declared in a <see cref="SceneRenderGraph2D" />.</summary>
    public sealed class SceneRenderResource2D
    {
        /// <summary>Gets or sets the unique resource name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the resource kind.</summary>
        public SceneRenderResourceKind2D Kind { get; set; } = SceneRenderResourceKind2D.ColorTarget;

        /// <summary>Gets or sets the logical width in pixels.</summary>
        public int Width { get; set; } = 1;

        /// <summary>Gets or sets the logical height in pixels.</summary>
        public int Height { get; set; } = 1;

        /// <summary>Gets or sets the pixel format label.</summary>
        public string Format { get; set; } = "RGBA8";

        /// <summary>Gets or sets whether the resource is temporary and can be pooled.</summary>
        public bool Transient { get; set; } = true;

        /// <summary>Creates a deep copy of this resource.</summary>
        public SceneRenderResource2D Clone() => new SceneRenderResource2D
        {
            Name = Name,
            Kind = Kind,
            Width = Width,
            Height = Height,
            Format = Format,
            Transient = Transient
        };
    }

    /// <summary>Describes one ordered pass and its resource reads/writes in a 2D render graph.</summary>
    public sealed class SceneRenderPass2D
    {
        /// <summary>Gets or sets the unique pass name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the pass kind.</summary>
        public SceneRenderPassKind2D Kind { get; set; } = SceneRenderPassKind2D.Custom;

        /// <summary>Gets or sets the deterministic priority/order hint for independent passes.</summary>
        public int Order { get; set; }

        /// <summary>Gets or sets whether the pass is enabled.</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>Gets or sets the optional human-readable pass purpose.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets the resource names read by this pass.</summary>
        public List<string> Reads { get; } = new List<string>();

        /// <summary>Gets the resource names written by this pass.</summary>
        public List<string> Writes { get; } = new List<string>();

        /// <summary>Returns whether this pass declares a read of the supplied resource.</summary>
        public bool ReadsResource(string resourceName)
        {
            if (string.IsNullOrEmpty(resourceName))
            {
                return false;
            }

            for (int i = 0; i < Reads.Count; i++)
            {
                if (string.Equals(Reads[i], resourceName, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Returns whether this pass declares a write of the supplied resource.</summary>
        public bool WritesResource(string resourceName)
        {
            if (string.IsNullOrEmpty(resourceName))
            {
                return false;
            }

            for (int i = 0; i < Writes.Count; i++)
            {
                if (string.Equals(Writes[i], resourceName, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Creates a deep copy of this pass.</summary>
        public SceneRenderPass2D Clone()
        {
            SceneRenderPass2D copy = new SceneRenderPass2D
            {
                Name = Name,
                Kind = Kind,
                Order = Order,
                Enabled = Enabled,
                Description = Description
            };
            copy.Reads.AddRange(Reads);
            copy.Writes.AddRange(Writes);
            return copy;
        }
    }

    /// <summary>Result of validating a 2D render graph.</summary>
    public sealed class SceneRenderGraphValidationResult
    {
        /// <summary>Gets whether the graph is valid.</summary>
        public bool IsValid { get; private set; } = true;

        /// <summary>Gets the validation diagnostics.</summary>
        public List<string> Diagnostics { get; } = new List<string>();

        /// <summary>
        /// Reports the message
        /// </summary>
        /// <param name="message">The message</param>
        internal void Report(string message)
        {
            IsValid = false;
            Diagnostics.Add(message ?? string.Empty);
        }

        /// <summary>Returns the diagnostics joined into one human-readable string.</summary>
        public string Describe()
        {
            if (Diagnostics.Count == 0)
            {
                return "Render graph is valid.";
            }

            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < Diagnostics.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(" | ");
                }

                builder.Append(Diagnostics[i]);
            }

            return builder.ToString();
        }
    }

    /// <summary>Immutable-style ordered execution plan produced from a render graph.</summary>
    public sealed class SceneRenderExecutionPlan2D
    {
        /// <summary>Gets the ordered enabled passes to execute.</summary>
        public List<SceneRenderPass2D> Passes { get; } = new List<SceneRenderPass2D>();

        /// <summary>Gets the resources declared by the graph.</summary>
        public List<SceneRenderResource2D> Resources { get; } = new List<SceneRenderResource2D>();

        /// <summary>Gets validation diagnostics; empty when valid.</summary>
        public List<string> Diagnostics { get; } = new List<string>();

        /// <summary>Gets whether the plan is valid and executable.</summary>
        public bool IsValid { get; internal set; } = true;

        /// <summary>Gets the pass names in execution order.</summary>
        public string[] GetPassNames()
        {
            string[] names = new string[Passes.Count];
            for (int i = 0; i < Passes.Count; i++)
            {
                names[i] = Passes[i].Name;
            }

            return names;
        }
    }

    /// <summary>
    ///     Lightweight deterministic 2D render graph. It declares render resources and passes with
    ///     explicit read/write hazards, validates them, and produces an ordered execution plan that
    ///     can be surfaced by the frame debugger and consumed by software or GPU renderers.
    /// </summary>
    public sealed class SceneRenderGraph2D
    {
        /// <summary>Gets or sets the target width in pixels.</summary>
        public int Width { get; set; } = 1;

        /// <summary>Gets or sets the target height in pixels.</summary>
        public int Height { get; set; } = 1;

        /// <summary>Gets the graph resources.</summary>
        public List<SceneRenderResource2D> Resources { get; } = new List<SceneRenderResource2D>();

        /// <summary>Gets the graph passes in declaration order.</summary>
        public List<SceneRenderPass2D> Passes { get; } = new List<SceneRenderPass2D>();

        /// <summary>Finds a resource by name.</summary>
        public SceneRenderResource2D FindResource(string name)
        {
            for (int i = 0; i < Resources.Count; i++)
            {
                if (Resources[i] != null && string.Equals(Resources[i].Name, name, StringComparison.Ordinal))
                {
                    return Resources[i];
                }
            }

            return null;
        }

        /// <summary>Finds a pass by name.</summary>
        public SceneRenderPass2D FindPass(string name)
        {
            for (int i = 0; i < Passes.Count; i++)
            {
                if (Passes[i] != null && string.Equals(Passes[i].Name, name, StringComparison.Ordinal))
                {
                    return Passes[i];
                }
            }

            return null;
        }

        /// <summary>Adds a resource and returns it.</summary>
        public SceneRenderResource2D AddResource(string name, SceneRenderResourceKind2D kind = SceneRenderResourceKind2D.ColorTarget,
            int width = 0, int height = 0, bool transient = true, string format = "RGBA8")
        {
            SceneRenderResource2D resource = new SceneRenderResource2D
            {
                Name = name ?? string.Empty,
                Kind = kind,
                Width = width > 0 ? width : Width,
                Height = height > 0 ? height : Height,
                Transient = transient,
                Format = string.IsNullOrWhiteSpace(format) ? "RGBA8" : format
            };
            Resources.Add(resource);
            return resource;
        }

        /// <summary>Adds a pass, optionally declaring reads and writes.</summary>
        public SceneRenderPass2D AddPass(string name, SceneRenderPassKind2D kind, int order = 0,
            string description = null, string[] reads = null, string[] writes = null)
        {
            SceneRenderPass2D pass = new SceneRenderPass2D
            {
                Name = name ?? string.Empty,
                Kind = kind,
                Order = order,
                Description = description ?? string.Empty
            };
            if (reads != null)
            {
                pass.Reads.AddRange(reads);
            }

            if (writes != null)
            {
                pass.Writes.AddRange(writes);
            }

            Passes.Add(pass);
            return pass;
        }

        /// <summary>Validates dimensions, duplicate names and resource references.</summary>
        public SceneRenderGraphValidationResult Validate()
        {
            SceneRenderGraphValidationResult result = new SceneRenderGraphValidationResult();
            if (Width <= 0 || Height <= 0)
            {
                result.Report("Render graph dimensions must be positive.");
            }

            HashSet<string> resources = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < Resources.Count; i++)
            {
                SceneRenderResource2D resource = Resources[i];
                if (resource == null)
                {
                    result.Report("Render graph contains a null resource at index " + i + ".");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(resource.Name))
                {
                    result.Report("Render resource at index " + i + " has no name.");
                }
                else if (!resources.Add(resource.Name))
                {
                    result.Report("Duplicate render resource: " + resource.Name + ".");
                }

                if (resource.Width <= 0 || resource.Height <= 0)
                {
                    result.Report("Render resource '" + resource.Name + "' dimensions must be positive.");
                }
            }

            HashSet<string> passNames = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < Passes.Count; i++)
            {
                SceneRenderPass2D pass = Passes[i];
                if (pass == null)
                {
                    result.Report("Render graph contains a null pass at index " + i + ".");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(pass.Name))
                {
                    result.Report("Render pass at index " + i + " has no name.");
                }
                else if (!passNames.Add(pass.Name))
                {
                    result.Report("Duplicate render pass: " + pass.Name + ".");
                }

                HashSet<string> passReads = new HashSet<string>(StringComparer.Ordinal);
                for (int r = 0; r < pass.Reads.Count; r++)
                {
                    string resourceName = pass.Reads[r];
                    if (!resources.Contains(resourceName))
                    {
                        result.Report("Pass '" + pass.Name + "' reads unknown resource '" + resourceName + "'.");
                    }
                    else if (!passReads.Add(resourceName))
                    {
                        result.Report("Pass '" + pass.Name + "' reads resource '" + resourceName + "' more than once.");
                    }
                }

                HashSet<string> passWrites = new HashSet<string>(StringComparer.Ordinal);
                for (int w = 0; w < pass.Writes.Count; w++)
                {
                    string resourceName = pass.Writes[w];
                    if (!resources.Contains(resourceName))
                    {
                        result.Report("Pass '" + pass.Name + "' writes unknown resource '" + resourceName + "'.");
                    }
                    else if (!passWrites.Add(resourceName))
                    {
                        result.Report("Pass '" + pass.Name + "' writes resource '" + resourceName + "' more than once.");
                    }
                }
            }

            return result;
        }

        /// <summary>
        ///     Produces a deterministic execution order. Passes are ordered topologically from
        ///     read/write resource hazards, using <see cref="SceneRenderPass2D.Order" /> and
        ///     declaration order as deterministic tie-breakers.
        /// </summary>
        public SceneRenderExecutionPlan2D BuildExecutionPlan()
        {
            SceneRenderExecutionPlan2D plan = new SceneRenderExecutionPlan2D();
            SceneRenderGraphValidationResult validation = Validate();
            if (!validation.IsValid)
            {
                plan.IsValid = false;
                plan.Diagnostics.AddRange(validation.Diagnostics);
                return plan;
            }

            for (int i = 0; i < Resources.Count; i++)
            {
                plan.Resources.Add(Resources[i].Clone());
            }

            int passCount = Passes.Count;
            int enabledPassCount = 0;
            List<int>[] outgoing = new List<int>[passCount];
            int[] indegree = new int[passCount];
            for (int i = 0; i < passCount; i++)
            {
                outgoing[i] = new List<int>();
                if (Passes[i] != null && Passes[i].Enabled)
                {
                    enabledPassCount++;
                }
            }

            for (int from = 0; from < passCount; from++)
            {
                if (!Passes[from].Enabled)
                {
                    continue;
                }

                for (int to = from + 1; to < passCount; to++)
                {
                    if (!Passes[to].Enabled)
                    {
                        continue;
                    }

                    if (HasHazard(Passes[from], Passes[to]))
                    {
                        outgoing[from].Add(to);
                        indegree[to]++;
                    }
                }
            }

            List<int> ready = new List<int>();
            for (int i = 0; i < passCount; i++)
            {
                if (Passes[i].Enabled && indegree[i] == 0)
                {
                    ready.Add(i);
                }
            }

            List<int> ordered = new List<int>(passCount);
            while (ready.Count > 0)
            {
                int selected = 0;
                for (int i = 1; i < ready.Count; i++)
                {
                    if (ComparePassOrder(Passes[ready[i]], ready[i], Passes[ready[selected]], ready[selected]) < 0)
                    {
                        selected = i;
                    }
                }

                int index = ready[selected];
                ready.RemoveAt(selected);
                ordered.Add(index);
                for (int i = 0; i < outgoing[index].Count; i++)
                {
                    int next = outgoing[index][i];
                    indegree[next]--;
                    if (indegree[next] == 0)
                    {
                        ready.Add(next);
                    }
                }
            }

            if (ordered.Count != enabledPassCount)
            {
                plan.IsValid = false;
                plan.Diagnostics.Add("Render graph contains a cycle between passes.");
                return plan;
            }

            for (int i = 0; i < ordered.Count; i++)
            {
                SceneRenderPass2D pass = Passes[ordered[i]];
                if (pass.Enabled)
                {
                    plan.Passes.Add(pass.Clone());
                }
            }

            return plan;
        }

        /// <summary>
        /// Hases the hazard using the specified earlier
        /// </summary>
        /// <param name="earlier">The earlier</param>
        /// <param name="later">The later</param>
        /// <returns>The bool</returns>
        private static bool HasHazard(SceneRenderPass2D earlier, SceneRenderPass2D later)
        {
            if (earlier == null || later == null)
            {
                return false;
            }

            // Read-after-write, write-after-write, write-after-read and read-after-read
            // dependencies are captured by matching resource names.
            for (int i = 0; i < earlier.Writes.Count; i++)
            {
                string written = earlier.Writes[i];
                if (later.WritesResource(written) || later.ReadsResource(written))
                {
                    return true;
                }
            }

            for (int i = 0; i < earlier.Reads.Count; i++)
            {
                string read = earlier.Reads[i];
                if (later.WritesResource(read))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Compares the pass order using the specified left
        /// </summary>
        /// <param name="left">The left</param>
        /// <param name="leftIndex">The left index</param>
        /// <param name="right">The right</param>
        /// <param name="rightIndex">The right index</param>
        /// <returns>The int</returns>
        private static int ComparePassOrder(SceneRenderPass2D left, int leftIndex, SceneRenderPass2D right, int rightIndex)
        {
            int order = left.Order.CompareTo(right.Order);
            if (order != 0)
            {
                return order;
            }

            return leftIndex.CompareTo(rightIndex);
        }

        /// <summary>
        ///     Creates the canonical 2D pipeline. Optional lighting and post-processing passes are
        ///     included only when requested; UI is included when requested. All stages operate on
        ///     the shared transparent scene color target.
        /// </summary>
        public static SceneRenderGraph2D CreateDefaultPipeline(int width, int height, bool postProcessing = false,
            bool lighting = false, bool ui = false)
        {
            SceneRenderGraph2D graph = new SceneRenderGraph2D
            {
                Width = width > 0 ? width : 1,
                Height = height > 0 ? height : 1
            };
            graph.AddResource("SceneColor", SceneRenderResourceKind2D.ColorTarget, graph.Width, graph.Height, true);
            if (lighting)
            {
                graph.AddResource("LightMap", SceneRenderResourceKind2D.ColorTarget, graph.Width, graph.Height, true);
            }

            graph.AddPass("Background", SceneRenderPassKind2D.Background, 0,
                "Clear canvas and draw scene background.", null, new[] {"SceneColor"});
            graph.AddPass("Scene", SceneRenderPassKind2D.Scene, 10,
                "Draw sorted scene objects.", new[] {"SceneColor"}, new[] {"SceneColor"});
            if (lighting)
            {
                graph.AddPass("Lighting", SceneRenderPassKind2D.Lighting, 20,
                    "Evaluate 2D lights into the scene color target.", new[] {"SceneColor", "LightMap"},
                    new[] {"SceneColor"});
            }
            if (postProcessing)
            {
                graph.AddPass("PostProcess", SceneRenderPassKind2D.PostProcess, 30,
                    "Apply color grading and 2D post-processing.", new[] {"SceneColor"}, new[] {"SceneColor"});
            }

            if (ui)
            {
                graph.AddPass("Ui", SceneRenderPassKind2D.Ui, 40,
                    "Draw runtime UI overlay.", new[] {"SceneColor"}, new[] {"SceneColor"});
            }

            graph.AddPass("Present", SceneRenderPassKind2D.Present, 100,
                "Present the final scene color target.", new[] {"SceneColor"}, null);
            return graph;
        }
    }
}
