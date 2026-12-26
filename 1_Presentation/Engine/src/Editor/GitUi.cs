using System;
using Alis.Core.Aspect.Data.Localization;

namespace Alis.App.Engine.Editor
{
    /// <summary>Shared localized text helpers for Git-related editor UI.</summary>
    public static class GitUi
    {
        /// <summary>Describes why repository status is unavailable in a user-facing localized form.</summary>
        public static string DescribeUnavailable(GitStatusResult status)
        {
            if (OperatingSystem.IsBrowser())
            {
                return Loc.T("Git is not available in the browser.");
            }

            if (!GitService.IsAvailable)
            {
                return Loc.T("Git is not available. Install git and ensure it is on PATH.");
            }

            if (status != null && status.IsRepository)
            {
                return string.IsNullOrWhiteSpace(status.Error) ? string.Empty : status.Error.Trim();
            }

            if (status != null && !string.IsNullOrWhiteSpace(status.Error) &&
                status.Error.IndexOf("does not exist", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return Loc.T("Project folder does not exist.");
            }

            return Loc.T("Not a Git repository.");
        }

        /// <summary>Returns a concise success/failure message for a git operation result.</summary>
        public static string DescribeResult(GitCommandResult result)
        {
            if (result == null)
            {
                return Loc.T("Git operation failed.");
            }

            if (result.Success)
            {
                return result.Summary;
            }

            return string.IsNullOrWhiteSpace(result.Error) ? result.Summary : result.Error.Trim();
        }
    }
}
