using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

namespace Alis.App.Engine.Editor
{
    /// <summary>Navigation sections shown in the Rider-style Git tool window rail.</summary>
    public enum GitSection
    {
        /// <summary>Working tree changes and commit composer.</summary>
        LocalChanges,
        /// <summary>Local and remote branch management.</summary>
        Branches,
        /// <summary>Commit log with filters and details.</summary>
        Log
    }

    /// <summary>
    ///     Shared localized text helpers and Rider-style Git tool window primitives
    ///     (navigation rail, flat toolbar buttons, branch selector, badges and cards).
    /// </summary>
    public static class GitUi
    {
        /// <summary>Width of the inner Git navigation rail.</summary>
        public const float RailWidth = 148f;

        /// <summary>Height of a Git navigation rail item.</summary>
        public const float RailItemHeight = 32f;

        /// <summary>Height of a compact Git toolbar button.</summary>
        public const float ToolbarHeight = 26f;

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

        /// <summary>Starts the dark inner navigation rail with a subtle border.</summary>
        public static void BeginRail(string id, Vector2F size)
        {
            ImGui.PushStyleColor(ImGuiCol.ChildBg, EditorTheme.Background);
            ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.Border);
            ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, 6f);
            ImGui.PushStyleVar(ImGuiStyleVar.ChildBorderSize, 1f);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(6f, 8f));
            ImGui.BeginChild(id, size, true, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
        }

        /// <summary>Closes the inner navigation rail.</summary>
        public static void EndRail()
        {
            ImGui.EndChild();
            ImGui.PopStyleVar(3);
            ImGui.PopStyleColor(2);
        }

        /// <summary>Draws a Rider-style navigation rail item with icon, label and optional count badge.</summary>
        public static bool RailItem(string id, string icon, string label, string badge, bool selected, float width,
            float height = RailItemHeight)
        {
            Vector2F start = ImGui.GetCursorScreenPos();
            bool clicked = ImGui.InvisibleButton("##GitRail_" + id, new Vector2F(width, height));
            bool hovered = ImGui.IsItemHovered();
            Vector2F end = new Vector2F(start.X + width, start.Y + height);
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            if (selected)
            {
                drawList.AddRectFilled(start, end, ImGui.GetColorU32(EditorTheme.Selection), 5f);
                drawList.AddRect(start, end,
                    ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.SelectionBorder, 0.55f)), 5f);
            }
            else if (hovered)
            {
                drawList.AddRectFilled(start, end, ImGui.GetColorU32(EditorTheme.SurfaceHover), 5f);
            }

            float badgeWidth = string.IsNullOrEmpty(badge) ? 0f : MeasureBadge(badge);
            uint iconColor = ImGui.GetColorU32(selected ? EditorTheme.AccentHover : EditorTheme.TextMuted);
            Vector2F iconMin = new Vector2F(start.X + 8f, start.Y + ((height - 16f) * 0.5f));
            EditorUi.DrawTextCentered(drawList, icon ?? string.Empty, iconMin,
                new Vector2F(iconMin.X + 16f, iconMin.Y + 16f), iconColor);

            float labelX = start.X + 30f;
            float labelWidth = MathF.Max(20f, end.X - labelX - 8f - (badgeWidth > 0f ? badgeWidth + 6f : 0f));
            float textY = start.Y + ((height - ImGui.GetFontSize()) * 0.5f);
            EditorUi.DrawTextEllipsized(drawList, label ?? string.Empty, new Vector2F(labelX, textY), labelWidth,
                ImGui.GetColorU32(selected ? EditorTheme.TextPrimary : EditorTheme.TextSecondary));
            if (badgeWidth > 0f)
            {
                DrawBadge(drawList, badge, end.X - badgeWidth - 6f, start.Y + (height * 0.5f),
                    selected ? EditorTheme.AccentHover : EditorTheme.TextMuted);
            }

            if (hovered)
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            }

            return clicked;
        }

        /// <summary>Measures the width of a flat toolbar button before drawing it.</summary>
        public static float MeasureFlatButton(string icon, string label, float height = ToolbarHeight)
        {
            float content = 0f;
            if (!string.IsNullOrEmpty(icon))
            {
                content += 16f;
            }

            if (!string.IsNullOrEmpty(label))
            {
                content += EditorUi.MeasureText(label).X + (string.IsNullOrEmpty(icon) ? 0f : 6f);
            }

            return MathF.Max(height, content + 16f);
        }

        /// <summary>
        ///     Draws a flat Rider-style toolbar button with optional leading icon and text label.
        ///     Primary buttons use the editor accent fill.
        /// </summary>
        public static bool FlatButton(string id, string icon, string label, string tooltip, bool enabled = true,
            bool primary = false, float height = ToolbarHeight)
        {
            float width = MeasureFlatButton(icon, label, height);
            Vector2F start = ImGui.GetCursorScreenPos();
            if (!enabled)
            {
                ImGui.BeginDisabled();
            }

            bool clicked = ImGui.InvisibleButton("##GitBtn_" + id, new Vector2F(width, height));
            bool hovered = enabled && ImGui.IsItemHovered();
            if (!enabled)
            {
                ImGui.EndDisabled();
            }

            Vector2F end = new Vector2F(start.X + width, start.Y + height);
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            uint background = 0;
            if (primary)
            {
                background = ImGui.GetColorU32(!enabled
                    ? EditorTheme.WithAlpha(EditorTheme.Accent, 0.35f)
                    : hovered ? EditorTheme.AccentHover : EditorTheme.Accent);
            }
            else if (hovered)
            {
                background = ImGui.GetColorU32(EditorTheme.SurfaceHover);
            }
            else if (!enabled)
            {
                background = ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.Surface, 0.45f));
            }

            if (background != 0)
            {
                drawList.AddRectFilled(start, end, background, 5f);
            }

            Vector4F foreground = !enabled
                ? EditorTheme.TextDisabled
                : primary ? EditorTheme.TextPrimary : hovered ? EditorTheme.TextPrimary : EditorTheme.TextSecondary;
            float contentWidth = width - 16f;
            float cursorX = start.X + ((width - contentWidth) * 0.5f);
            if (!string.IsNullOrEmpty(icon))
            {
                Vector2F iconMin = new Vector2F(cursorX, start.Y + ((height - 16f) * 0.5f));
                EditorUi.DrawTextCentered(drawList, icon, iconMin, new Vector2F(iconMin.X + 16f, iconMin.Y + 16f),
                    ImGui.GetColorU32(primary ? EditorTheme.TextPrimary : foreground));
                cursorX += 16f + (string.IsNullOrEmpty(label) ? 0f : 6f);
            }

            if (!string.IsNullOrEmpty(label))
            {
                Vector2F textSize = EditorUi.MeasureText(label);
                drawList.AddText(new Vector2F(cursorX, start.Y + ((height - textSize.Y) * 0.5f)),
                    ImGui.GetColorU32(foreground), label);
            }

            if (hovered && !string.IsNullOrEmpty(tooltip))
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted(tooltip);
                ImGui.EndTooltip();
            }

            return clicked && enabled;
        }

        /// <summary>
        ///     Draws the branch selector pill used in Git toolbars. Returns the branch picked in the
        ///     popup or <c>null</c> when nothing was chosen.
        /// </summary>
        public static GitBranchInfo BranchSelector(string id, GitStatusResult status,
            IReadOnlyList<GitBranchInfo> branches, bool enabled = true)
        {
            string branch = status != null && status.IsDetached
                ? Loc.T("Detached HEAD")
                : status == null || string.IsNullOrEmpty(status.Branch) ? Loc.T("No branch") : status.Branch;
            string preview = FontAwesome5.CodeBranch + "  " + branch;
            if (status != null && !string.IsNullOrEmpty(status.Upstream))
            {
                preview = $"{preview}  ↑{status.Ahead} ↓{status.Behind}";
            }

            float width = Math.Clamp(EditorUi.MeasureText(preview).X + 48f, 150f, 330f);
            GitBranchInfo chosen = null;
            ImGui.PushStyleColor(ImGuiCol.FrameBg, EditorTheme.PanelAlt);
            ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, EditorTheme.SurfaceHover);
            ImGui.PushStyleColor(ImGuiCol.FrameBgActive, EditorTheme.SurfacePressed);
            ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.BorderStrong);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 6f);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 1f);
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2F(8f, 4f));
            ImGui.BeginDisabled(!enabled);
            ImGui.SetNextItemWidth(width);
            if (ImGui.BeginCombo("##GitBranchSelector_" + id, preview))
            {
                bool any = false;
                for (int i = 0; i < branches.Count; i++)
                {
                    GitBranchInfo candidate = branches[i];
                    if (candidate == null || candidate.IsRemote)
                    {
                        continue;
                    }

                    any = true;
                    string label = (candidate.IsCurrent ? FontAwesome5.Check + "  " : "") + candidate.Name;
                    if (ImGui.Selectable(label + "##localBranch" + i, candidate.IsCurrent))
                    {
                        chosen = candidate;
                    }
                }

                if (!any)
                {
                    ImGui.TextDisabled(Loc.T("No local branches."));
                }

                bool remoteHeader = false;
                for (int i = 0; i < branches.Count; i++)
                {
                    GitBranchInfo candidate = branches[i];
                    if (candidate == null || !candidate.IsRemote)
                    {
                        continue;
                    }

                    if (!remoteHeader)
                    {
                        remoteHeader = true;
                        ImGui.Separator();
                        ImGui.TextDisabled(Loc.T("Remote branches"));
                    }

                    if (ImGui.Selectable(FontAwesome5.CloudDownloadAlt + "  " + candidate.Name + "##remoteBranch" + i,
                            false))
                    {
                        chosen = candidate;
                    }
                }

                ImGui.EndCombo();
            }

            ImGui.EndDisabled();
            ImGui.PopStyleVar(3);
            ImGui.PopStyleColor(4);
            return chosen;
        }

        /// <summary>Starts a bordered card container with optional scrolling and inner padding.</summary>
        public static void BeginCard(string id, Vector2F size, bool scroll = false, Vector4F? background = null,
            bool padded = false)
        {
            ImGui.PushStyleColor(ImGuiCol.ChildBg, background ?? EditorTheme.Background);
            ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.Border);
            ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, 6f);
            ImGui.PushStyleVar(ImGuiStyleVar.ChildBorderSize, 1f);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, padded ? new Vector2F(10f, 8f) : new Vector2F(0f, 0f));
            ImGuiWindowFlags flags = scroll
                ? ImGuiWindowFlags.HorizontalScrollbar
                : ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;
            ImGui.BeginChild(id, size, true, flags);
        }

        /// <summary>Closes a card started with <see cref="BeginCard" />.</summary>
        public static void EndCard()
        {
            ImGui.EndChild();
            ImGui.PopStyleVar(3);
            ImGui.PopStyleColor(2);
        }

        /// <summary>Measures the width of a rounded Git badge.</summary>
        public static float MeasureBadge(string text)
        {
            return string.IsNullOrEmpty(text) ? 0f : EditorUi.MeasureText(text).X + 12f;
        }

        /// <summary>Draws a rounded tinted badge at the supplied left/center position.</summary>
        public static void DrawBadge(ImDrawListPtr drawList, string text, float x, float centerY, Vector4F color)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            Vector2F textSize = EditorUi.MeasureText(text);
            float width = textSize.X + 12f;
            float height = textSize.Y + 4f;
            Vector2F min = new Vector2F(x, centerY - (height * 0.5f));
            Vector2F max = new Vector2F(x + width, centerY + (height * 0.5f));
            drawList.AddRectFilled(min, max, ImGui.GetColorU32(EditorTheme.WithAlpha(color, 0.18f)), 4f);
            drawList.AddRect(min, max, ImGui.GetColorU32(EditorTheme.WithAlpha(color, 0.55f)), 4f);
            drawList.AddText(new Vector2F(min.X + 6f, centerY - (textSize.Y * 0.5f)),
                ImGui.GetColorU32(color), text);
        }

        /// <summary>Maps a git ref label to its display label (branch, tag or HEAD).</summary>
        public static string FormatRefLabel(string refName)
        {
            string value = (refName ?? string.Empty).Trim();
            if (value.StartsWith("HEAD -> ", StringComparison.OrdinalIgnoreCase))
            {
                return value.Substring("HEAD -> ".Length).Trim();
            }

            if (value.StartsWith("tag: ", StringComparison.OrdinalIgnoreCase))
            {
                return value.Substring("tag: ".Length).Trim();
            }

            return value;
        }

        /// <summary>Returns the accent colour used for a git ref badge.</summary>
        public static Vector4F RefColor(string refName)
        {
            string value = (refName ?? string.Empty).Trim();
            if (value.StartsWith("tag: ", StringComparison.OrdinalIgnoreCase))
            {
                return EditorTheme.Warning;
            }

            if (string.Equals(value, "HEAD", StringComparison.OrdinalIgnoreCase) ||
                value.StartsWith("HEAD -> ", StringComparison.OrdinalIgnoreCase))
            {
                return EditorTheme.AccentHover;
            }

            Vector4F[] remote = {EditorTheme.Purple, EditorTheme.Cyan, EditorTheme.Pink, EditorTheme.Orange};
            if (value.IndexOf('/') >= 0 && !value.StartsWith("refs/", StringComparison.Ordinal))
            {
                int hash = 0;
                for (int i = 0; i < value.Length; i++)
                {
                    hash = unchecked((hash * 31) + value[i]);
                }

                return remote[(hash & 0x7FFFFFFF) % remote.Length];
            }

            return EditorTheme.Success;
        }

        /// <summary>Draws a muted empty-state message inside the current container.</summary>
        public static void EmptyState(string icon, string title, string hint)
        {
            ImGui.Dummy(new Vector2F(0f, 12f));
            float width = MathF.Max(120f, ImGui.GetContentRegionAvail().X);
            Vector2F start = ImGui.GetCursorScreenPos();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            EditorUi.DrawTextCentered(drawList, icon ?? string.Empty,
                new Vector2F(start.X + ((width - 24f) * 0.5f), start.Y),
                new Vector2F(start.X + ((width + 24f) * 0.5f), start.Y + 24f),
                ImGui.GetColorU32(EditorTheme.TextMuted));
            ImGui.Dummy(new Vector2F(width, 28f));
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextSecondary);
            ImGui.TextWrapped(title ?? string.Empty);
            ImGui.PopStyleColor();
            if (!string.IsNullOrEmpty(hint))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextMuted);
                ImGui.TextWrapped(hint);
                ImGui.PopStyleColor();
            }
        }
    }
}
