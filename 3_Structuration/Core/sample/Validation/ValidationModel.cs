using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Alis.Core.Sample.Validation
{
    /// <summary>
    ///     One executable validation check belonging to a module.
    /// </summary>
    internal sealed class ValidationCheck
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="ValidationCheck" /> class.
        /// </summary>
        /// <param name="name">Stable check identifier.</param>
        /// <param name="description">Human-readable description of what is validated.</param>
        /// <param name="body">Validation body that throws when an expectation fails.</param>
        internal ValidationCheck(string name, string description, Action body)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Description = description ?? string.Empty;
            Body = body ?? throw new ArgumentNullException(nameof(body));
        }

        /// <summary>Gets the stable check identifier.</summary>
        internal string Name { get; }

        /// <summary>Gets the human-readable check description.</summary>
        internal string Description { get; }

        /// <summary>Gets the action executed by the check.</summary>
        internal Action Body { get; }
    }

    /// <summary>
    ///     A group of validation checks covering one lower-level module.
    /// </summary>
    internal sealed class ValidationModule
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="ValidationModule" /> class.
        /// </summary>
        /// <param name="id">Short module identifier used by CLI filters.</param>
        /// <param name="title">Display title.</param>
        /// <param name="description">Summary of the validated systems.</param>
        /// <param name="checks">Checks belonging to the module.</param>
        internal ValidationModule(string id, string title, string description, params ValidationCheck[] checks)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Title = title ?? string.Empty;
            Description = description ?? string.Empty;
            Checks = checks ?? Array.Empty<ValidationCheck>();
        }

        /// <summary>Gets the short module identifier.</summary>
        internal string Id { get; }

        /// <summary>Gets the display title.</summary>
        internal string Title { get; }

        /// <summary>Gets the module summary.</summary>
        internal string Description { get; }

        /// <summary>Gets the checks belonging to the module.</summary>
        internal IReadOnlyList<ValidationCheck> Checks { get; }
    }

    /// <summary>
    ///     Outcome of executing one validation check.
    /// </summary>
    internal sealed class ValidationCheckResult
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="ValidationCheckResult" /> class.
        /// </summary>
        internal ValidationCheckResult(ValidationModule module, ValidationCheck check, bool passed, TimeSpan elapsed, Exception error)
        {
            Module = module;
            Check = check;
            Passed = passed;
            Elapsed = elapsed;
            Error = error;
        }

        /// <summary>Gets the owning module.</summary>
        internal ValidationModule Module { get; }

        /// <summary>Gets the executed check.</summary>
        internal ValidationCheck Check { get; }

        /// <summary>Gets whether the check passed.</summary>
        internal bool Passed { get; }

        /// <summary>Gets the elapsed execution time.</summary>
        internal TimeSpan Elapsed { get; }

        /// <summary>Gets the failure exception, or null when passed.</summary>
        internal Exception Error { get; }
    }

    /// <summary>
    ///     Aggregated validation results for every executed module and check.
    /// </summary>
    internal sealed class ValidationReport
    {
        /// <summary>
        /// The validation check result
        /// </summary>
        private readonly List<ValidationCheckResult> _results = new List<ValidationCheckResult>();

        /// <summary>Gets all executed check results in execution order.</summary>
        internal IReadOnlyList<ValidationCheckResult> Results => _results;

        /// <summary>Gets total elapsed time for all checks.</summary>
        internal TimeSpan TotalElapsed { get; private set; }

        /// <summary>Gets the number of executed checks.</summary>
        internal int TotalChecks => _results.Count;

        /// <summary>Gets the number of passed checks.</summary>
        internal int PassedChecks
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _results.Count; i++)
                {
                    if (_results[i].Passed)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>Gets the number of failed checks.</summary>
        internal int FailedChecks => TotalChecks - PassedChecks;

        /// <summary>Gets whether every executed check passed.</summary>
        internal bool Passed => FailedChecks == 0 && TotalChecks > 0;

        /// <summary>
        ///     Runs every check of the supplied modules and collects results.
        /// </summary>
        /// <param name="modules">Modules to validate.</param>
        /// <param name="onCheck">Optional callback invoked after each check.</param>
        /// <returns>The validation report.</returns>
        internal static ValidationReport Execute(IReadOnlyList<ValidationModule> modules, Action<ValidationCheckResult> onCheck = null)
        {
            ValidationReport report = new ValidationReport();
            Stopwatch total = Stopwatch.StartNew();
            for (int moduleIndex = 0; moduleIndex < modules.Count; moduleIndex++)
            {
                ValidationModule module = modules[moduleIndex];
                for (int checkIndex = 0; checkIndex < module.Checks.Count; checkIndex++)
                {
                    ValidationCheck check = module.Checks[checkIndex];
                    Stopwatch stopwatch = Stopwatch.StartNew();
                    Exception error = null;
                    try
                    {
                        check.Body();
                    }
                    catch (Exception exception)
                    {
                        error = exception;
                    }

                    stopwatch.Stop();
                    ValidationCheckResult result = new ValidationCheckResult(module, check, error == null, stopwatch.Elapsed, error);
                    report._results.Add(result);
                    onCheck?.Invoke(result);
                }
            }

            total.Stop();
            report.TotalElapsed = total.Elapsed;
            return report;
        }
    }
}
