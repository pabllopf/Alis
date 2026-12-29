using System;

namespace Alis.App.Engine.Editor
{
    /// <summary>Named project-scoped workspace layouts available from the editor Layout menu.</summary>
    public enum EditorWorkspaceLayout
    {
        /// <summary>Standard Hierarchy/Scene/Inspector workspace with a bottom dock.</summary>
        Default,
        /// <summary>Six-pane grid arranged as two rows by three columns.</summary>
        TwoByThree,
        /// <summary>Four equal quadrant panes.</summary>
        FourSplit,
        /// <summary>Tall vertical workspace with a narrow left column and tall main area.</summary>
        Tall,
        /// <summary>Wide horizontal workspace emphasizing the centre Scene area.</summary>
        Wide
    }

    /// <summary>Layout menu ordering, labels and parsing helpers.</summary>
    public static class EditorWorkspaceLayouts
    {
        /// <summary>Layouts in the order shown by the Layout menu.</summary>
        public static readonly EditorWorkspaceLayout[] MenuOrder =
        {
            EditorWorkspaceLayout.TwoByThree,
            EditorWorkspaceLayout.FourSplit,
            EditorWorkspaceLayout.Default,
            EditorWorkspaceLayout.Tall,
            EditorWorkspaceLayout.Wide
        };

        /// <summary>Returns the localization key / display label for a layout.</summary>
        public static string GetLabelKey(EditorWorkspaceLayout layout)
        {
            switch (layout)
            {
                case EditorWorkspaceLayout.TwoByThree:
                    return "2 by 3";
                case EditorWorkspaceLayout.FourSplit:
                    return "4 Split";
                case EditorWorkspaceLayout.Tall:
                    return "Tall";
                case EditorWorkspaceLayout.Wide:
                    return "Wide";
                default:
                    return "Default";
            }
        }

        /// <summary>Parses a layout name or menu label case-insensitively.</summary>
        public static bool TryParse(string value, out EditorWorkspaceLayout layout)
        {
            layout = EditorWorkspaceLayout.Default;
            string normalized = (value ?? string.Empty).Trim().ToLowerInvariant();
            switch (normalized)
            {
                case "2 by 3":
                case "2by3":
                case "2x3":
                case "2*3":
                case "two-by-three":
                case "twobythree":
                    layout = EditorWorkspaceLayout.TwoByThree;
                    return true;
                case "4 split":
                case "4split":
                case "4-split":
                case "4split4":
                case "split4":
                case "four-split":
                    layout = EditorWorkspaceLayout.FourSplit;
                    return true;
                case "default":
                case "reset":
                    layout = EditorWorkspaceLayout.Default;
                    return true;
                case "tall":
                    layout = EditorWorkspaceLayout.Tall;
                    return true;
                case "wide":
                    layout = EditorWorkspaceLayout.Wide;
                    return true;
                default:
                    return false;
            }
        }
    }
}
