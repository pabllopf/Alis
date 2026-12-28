using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>Per-frame timing and counter sample.</summary>
    public sealed class FrameProfileSample
    {
        /// <summary>Gets or sets the sequential frame index.</summary>
        public long Frame { get; set; }

        /// <summary>Gets or sets the total frame time in milliseconds.</summary>
        public double TotalMs { get; set; }

        /// <summary>Gets section timings in milliseconds.</summary>
        public Dictionary<string, double> Sections { get; } = new Dictionary<string, double>(StringComparer.Ordinal);

        /// <summary>Gets counters recorded for the frame.</summary>
        public Dictionary<string, double> Counters { get; } = new Dictionary<string, double>(StringComparer.Ordinal);
    }

    /// <summary>Aggregated percentile statistics for a set of values.</summary>
    public readonly struct FramePercentiles
    {
        /// <summary>Initializes statistics.</summary>
        public FramePercentiles(int count, double average, double p50, double p95, double p99, double max)
        {
            Count = count;
            Average = average;
            P50 = p50;
            P95 = p95;
            P99 = p99;
            Max = max;
        }

        /// <summary>Gets the sample count.</summary>
        public int Count { get; }

        /// <summary>Gets the average milliseconds.</summary>
        public double Average { get; }

        /// <summary>Gets the 50th percentile.</summary>
        public double P50 { get; }

        /// <summary>Gets the 95th percentile.</summary>
        public double P95 { get; }

        /// <summary>Gets the 99th percentile.</summary>
        public double P99 { get; }

        /// <summary>Gets the maximum.</summary>
        public double Max { get; }
    }

    /// <summary>Snapshot of profiler statistics over the current sample window.</summary>
    public sealed class FrameProfileSnapshot
    {
        /// <summary>Gets the number of frames sampled.</summary>
        public int FrameCount { get; internal set; }

        /// <summary>Gets total frame-time statistics in milliseconds.</summary>
        public FramePercentiles Total { get; internal set; }

        /// <summary>Gets section statistics by name.</summary>
        public Dictionary<string, FramePercentiles> Sections { get; } =
            new Dictionary<string, FramePercentiles>(StringComparer.Ordinal);

        /// <summary>Gets the latest counter values.</summary>
        public Dictionary<string, double> Counters { get; } =
            new Dictionary<string, double>(StringComparer.Ordinal);
    }

    /// <summary>
    ///     Ring-buffer frame profiler with named sections, counters and P50/P95/P99 statistics.
    ///     Allocation-light after warm-up; safe to keep disabled in release hot paths.
    /// </summary>
    public sealed class FrameProfiler
    {
        /// <summary>
        /// The capacity
        /// </summary>
        private readonly int _capacity;
        /// <summary>
        /// The frame profile sample
        /// </summary>
        private readonly List<FrameProfileSample> _samples = new List<FrameProfileSample>();
        /// <summary>
        /// The stack
        /// </summary>
        private readonly Stack<(string Name, long Start)> _openSections = new Stack<(string, long)>();
        /// <summary>
        /// The stopwatch
        /// </summary>
        private readonly Stopwatch _clock = new Stopwatch();
        /// <summary>
        /// The current
        /// </summary>
        private FrameProfileSample _current;

        /// <summary>Initializes a profiler with a bounded sample window.</summary>
        public FrameProfiler(int capacity = 120)
        {
            _capacity = EngineMath.Max(1, capacity);
        }

        /// <summary>Gets or sets whether profiling is enabled.</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>Gets the sample window capacity.</summary>
        public int Capacity => _capacity;

        /// <summary>Gets the current number of stored samples.</summary>
        public int SampleCount => _samples.Count;

        /// <summary>Gets whether a frame capture is active.</summary>
        public bool IsCapturing => _current != null;

        /// <summary>Gets the most recent completed sample, or null.</summary>
        public FrameProfileSample LastSample => _samples.Count > 0 ? _samples[_samples.Count - 1] : null;

        /// <summary>Starts a new frame capture.</summary>
        public void BeginFrame()
        {
            if (!Enabled)
            {
                _current = null;
                return;
            }

            _current = new FrameProfileSample { Frame = _samples.Count > 0 ? _samples[_samples.Count - 1].Frame + 1 : 1 };
            _openSections.Clear();
            _clock.Restart();
            _current.TotalMs = 0;
        }

        /// <summary>Starts a named section within the current frame.</summary>
        public void BeginSection(string name)
        {
            if (!Enabled || _current == null || string.IsNullOrWhiteSpace(name))
            {
                return;
            }

            _openSections.Push((name, _clock.ElapsedTicks));
        }

        /// <summary>Ends the most recently started section and records its milliseconds.</summary>
        public void EndSection()
        {
            if (!Enabled || _current == null || _openSections.Count == 0)
            {
                return;
            }

            (string name, long start) = _openSections.Pop();
            double ms = (double)(_clock.ElapsedTicks - start) * 1000.0 / Stopwatch.Frequency;
            if (_current.Sections.TryGetValue(name, out double existing))
            {
                _current.Sections[name] = existing + ms;
            }
            else
            {
                _current.Sections[name] = ms;
            }
        }

        /// <summary>Records a section with an explicit millisecond duration (useful from deterministic tests/instrumentation).</summary>
        public void RecordSection(string name, double milliseconds)
        {
            if (!Enabled || _current == null || string.IsNullOrWhiteSpace(name))
            {
                return;
            }

            double safe = EngineMath.Max(0.0, milliseconds);
            if (_current.Sections.TryGetValue(name, out double existing))
            {
                _current.Sections[name] = existing + safe;
            }
            else
            {
                _current.Sections[name] = safe;
            }
        }

        /// <summary>Records a counter value for the current frame.</summary>
        public void SetCounter(string name, double value)
        {
            if (!Enabled || _current == null || string.IsNullOrWhiteSpace(name))
            {
                return;
            }

            _current.Counters[name] = value;
        }

        /// <summary>Completes the frame and stores the sample in the bounded ring window.</summary>
        public FrameProfileSample EndFrame()
        {
            if (!Enabled || _current == null)
            {
                return null;
            }

            while (_openSections.Count > 0)
            {
                EndSection();
            }

            _current.TotalMs = _clock.ElapsedTicks * 1000.0 / Stopwatch.Frequency;
            FrameProfileSample completed = _current;
            _current = null;
            _clock.Stop();
            _samples.Add(completed);
            if (_samples.Count > _capacity)
            {
                _samples.RemoveAt(0);
            }

            return completed;
        }

        /// <summary>Clears all samples and active frame state.</summary>
        public void Reset()
        {
            _samples.Clear();
            _openSections.Clear();
            _current = null;
            _clock.Reset();
        }

        /// <summary>Builds percentile snapshot from the current window.</summary>
        public FrameProfileSnapshot GetSnapshot()
        {
            FrameProfileSnapshot snapshot = new FrameProfileSnapshot { FrameCount = _samples.Count };
            if (_samples.Count == 0)
            {
                snapshot.Total = new FramePercentiles(0, 0, 0, 0, 0, 0);
                return snapshot;
            }

            List<double> totals = new List<double>(_samples.Count);
            Dictionary<string, List<double>> sectionValues = new Dictionary<string, List<double>>(StringComparer.Ordinal);
            for (int i = 0; i < _samples.Count; i++)
            {
                FrameProfileSample sample = _samples[i];
                totals.Add(sample.TotalMs);
                foreach (KeyValuePair<string, double> pair in sample.Sections)
                {
                    if (!sectionValues.TryGetValue(pair.Key, out List<double> list))
                    {
                        list = new List<double>();
                        sectionValues[pair.Key] = list;
                    }

                    list.Add(pair.Value);
                }

                foreach (KeyValuePair<string, double> pair in sample.Counters)
                {
                    snapshot.Counters[pair.Key] = pair.Value;
                }
            }

            snapshot.Total = Compute(totals);
            foreach (KeyValuePair<string, List<double>> pair in sectionValues)
            {
                snapshot.Sections[pair.Key] = Compute(pair.Value);
            }

            return snapshot;
        }

        /// <summary>Computes average and nearest-rank percentiles for unsorted values.</summary>
        public static FramePercentiles Compute(List<double> values)
        {
            if (values == null || values.Count == 0)
            {
                return new FramePercentiles(0, 0, 0, 0, 0, 0);
            }

            List<double> sorted = new List<double>(values);
            sorted.Sort();
            double sum = 0;
            for (int i = 0; i < sorted.Count; i++)
            {
                sum += sorted[i];
            }

            return new FramePercentiles(sorted.Count, sum / sorted.Count, Percentile(sorted, 0.50),
                Percentile(sorted, 0.95), Percentile(sorted, 0.99), sorted[sorted.Count - 1]);
        }

        /// <summary>Serializes the current snapshot as compact JSON for tooling reports.</summary>
        public string ExportJson()
        {
            FrameProfileSnapshot snapshot = GetSnapshot();
            StringBuilder builder = new StringBuilder();
            builder.Append("{\"frames\":").Append(snapshot.FrameCount);
            builder.Append(",\"total\":{");
            AppendPercentiles(builder, snapshot.Total);
            builder.Append("},\"sections\":{");
            bool first = true;
            foreach (KeyValuePair<string, FramePercentiles> pair in snapshot.Sections)
            {
                if (!first)
                {
                    builder.Append(',');
                }

                first = false;
                builder.Append('"').Append(pair.Key.Replace("\"", "\\\"")).Append("\":{");
                AppendPercentiles(builder, pair.Value);
                builder.Append('}');
            }

            builder.Append("},\"counters\":{");
            first = true;
            foreach (KeyValuePair<string, double> pair in snapshot.Counters)
            {
                if (!first)
                {
                    builder.Append(',');
                }

                first = false;
                builder.Append('"').Append(pair.Key.Replace("\"", "\\\"")).Append("\":")
                    .Append(pair.Value.ToString("R", CultureInfo.InvariantCulture));
            }

            builder.Append("}}");
            return builder.ToString();
        }

        /// <summary>
        /// Appends the percentiles using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="p">The </param>
        private static void AppendPercentiles(StringBuilder builder, FramePercentiles p)
        {
            builder.Append("\"count\":").Append(p.Count)
                .Append(",\"avg\":").Append(p.Average.ToString("R", CultureInfo.InvariantCulture))
                .Append(",\"p50\":").Append(p.P50.ToString("R", CultureInfo.InvariantCulture))
                .Append(",\"p95\":").Append(p.P95.ToString("R", CultureInfo.InvariantCulture))
                .Append(",\"p99\":").Append(p.P99.ToString("R", CultureInfo.InvariantCulture))
                .Append(",\"max\":").Append(p.Max.ToString("R", CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Percentiles the sorted
        /// </summary>
        /// <param name="sorted">The sorted</param>
        /// <param name="percentile">The percentile</param>
        /// <returns>The double</returns>
        private static double Percentile(List<double> sorted, double percentile)
        {
            int rank = (int)EngineMath.Ceiling(percentile * sorted.Count) - 1;
            rank = EngineMath.Clamp(rank, 0, sorted.Count - 1);
            return sorted[rank];
        }
    }
}
