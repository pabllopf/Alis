using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>Built-in runtime UI widget kinds handled by <see cref="SceneUiCanvas" />.</summary>
    public enum SceneUiWidgetKind
    {
        /// <summary>
        /// The none scene ui widget kind
        /// </summary>
        None,
        /// <summary>
        /// The label scene ui widget kind
        /// </summary>
        Label,
        /// <summary>
        /// The button scene ui widget kind
        /// </summary>
        Button,
        /// <summary>
        /// The toggle scene ui widget kind
        /// </summary>
        Toggle,
        /// <summary>
        /// The slider scene ui widget kind
        /// </summary>
        Slider,
        /// <summary>
        /// The progress bar scene ui widget kind
        /// </summary>
        ProgressBar,
        /// <summary>
        /// The text input scene ui widget kind
        /// </summary>
        TextInput,
        /// <summary>
        /// The dropdown scene ui widget kind
        /// </summary>
        Dropdown,
        /// <summary>
        /// The scroll view scene ui widget kind
        /// </summary>
        ScrollView
    }

    /// <summary>
    ///     Factory helpers and state setters for the built-in UI controls. Widgets are regular
    ///     <see cref="SceneUiNode" /> instances so layout, theming, focus and bindings stay unified.
    /// </summary>
    public static class SceneUiWidgets
    {
        /// <summary>Creates a non-interactive label.</summary>
        public static SceneUiNode Label(int id, string text, float width = 160f, float height = 24f)
        {
            return new SceneUiNode(id, text ?? "Label")
            {
                Widget = SceneUiWidgetKind.Label,
                Text = text ?? string.Empty,
                Interactable = false,
                Focusable = false,
                SizeDelta = new Vector2F(width, height),
                MinSize = new Vector2F(width, height)
            };
        }

        /// <summary>Creates a focusable button with optional click handler.</summary>
        public static SceneUiNode Button(int id, string text, Action<SceneUiNode, SceneUiPointerEvent> onClicked = null,
            float width = 120f, float height = 32f)
        {
            return new SceneUiNode(id, text ?? "Button")
            {
                Widget = SceneUiWidgetKind.Button,
                Text = text ?? string.Empty,
                Interactable = true,
                Focusable = true,
                SizeDelta = new Vector2F(width, height),
                MinSize = new Vector2F(width, height),
                Clicked = onClicked
            };
        }

        /// <summary>Creates a toggle control with initial state and change callback.</summary>
        public static SceneUiNode Toggle(int id, string label, bool initialValue = false,
            Action<SceneUiNode, bool> onToggled = null, float width = 160f, float height = 30f)
        {
            SceneUiNode node = new SceneUiNode(id, label ?? "Toggle")
            {
                Widget = SceneUiWidgetKind.Toggle,
                Text = label ?? string.Empty,
                IsChecked = initialValue,
                Interactable = true,
                Focusable = true,
                SizeDelta = new Vector2F(width, height),
                MinSize = new Vector2F(width, height),
                Toggled = onToggled
            };
            return node;
        }

        /// <summary>Creates a slider with min/max value, quantization step and change callback.</summary>
        public static SceneUiNode Slider(int id, float min, float max, float value, float step = 0f,
            Action<SceneUiNode, float> onValueChanged = null, float width = 200f, float height = 28f)
        {
            float safeMax = max > min ? max : min + 1f;
            SceneUiNode node = new SceneUiNode(id, "Slider")
            {
                Widget = SceneUiWidgetKind.Slider,
                MinValue = min,
                MaxValue = safeMax,
                Value = EngineMath.Clamp(value, min, safeMax),
                Step = EngineMathF.Max(0f, step),
                Interactable = true,
                Focusable = true,
                SizeDelta = new Vector2F(width, height),
                MinSize = new Vector2F(width, height),
                ValueChanged = onValueChanged
            };
            return node;
        }

        /// <summary>Creates a non-interactive progress bar.</summary>
        public static SceneUiNode ProgressBar(int id, float min, float max, float value,
            float width = 200f, float height = 20f)
        {
            float safeMax = max > min ? max : min + 1f;
            return new SceneUiNode(id, "ProgressBar")
            {
                Widget = SceneUiWidgetKind.ProgressBar,
                MinValue = min,
                MaxValue = safeMax,
                Value = EngineMath.Clamp(value, min, safeMax),
                Interactable = false,
                Focusable = false,
                SizeDelta = new Vector2F(width, height),
                MinSize = new Vector2F(width, height)
            };
        }

        /// <summary>Creates a focusable text input control.</summary>
        public static SceneUiNode TextInput(int id, string initialText = "",
            Action<SceneUiNode, string> onTextChanged = null, float width = 220f, float height = 30f,
            int maxLength = 64)
        {
            string text = initialText ?? string.Empty;
            if (text.Length > maxLength)
            {
                text = text.Substring(0, maxLength);
            }

            return new SceneUiNode(id, "TextInput")
            {
                Widget = SceneUiWidgetKind.TextInput,
                Text = text,
                MaxTextLength = EngineMath.Max(1, maxLength),
                Interactable = true,
                Focusable = true,
                SizeDelta = new Vector2F(width, height),
                MinSize = new Vector2F(width, height),
                TextChanged = onTextChanged
            };
        }

        /// <summary>Creates a dropdown that cycles through the supplied options on activation.</summary>
        public static SceneUiNode Dropdown(int id, IReadOnlyList<string> options, int selectedIndex = 0,
            Action<SceneUiNode, int> onSelectionChanged = null, float width = 200f, float height = 30f)
        {
            SceneUiNode node = new SceneUiNode(id, "Dropdown")
            {
                Widget = SceneUiWidgetKind.Dropdown,
                Interactable = true,
                Focusable = true,
                SizeDelta = new Vector2F(width, height),
                MinSize = new Vector2F(width, height),
                SelectionChanged = onSelectionChanged
            };
            if (options != null)
            {
                for (int i = 0; i < options.Count; i++)
                {
                    if (options[i] != null)
                    {
                        node.Options.Add(options[i]);
                    }
                }
            }

            if (node.Options.Count > 0)
            {
                int clamped = EngineMath.Clamp(selectedIndex, 0, node.Options.Count - 1);
                node.SelectedIndex = clamped;
                node.Text = node.Options[clamped];
            }

            return node;
        }

        /// <summary>Creates a vertical clipped scroll view; add children to it as content.</summary>
        public static SceneUiNode ScrollView(int id, float width = 240f, float height = 180f)
        {
            return new SceneUiNode(id, "ScrollView")
            {
                Widget = SceneUiWidgetKind.ScrollView,
                Interactable = true,
                Focusable = true,
                ClipChildren = true,
                LayoutMode = SceneUiLayoutMode.Vertical,
                Spacing = 4f,
                Padding = 4f,
                SizeDelta = new Vector2F(width, height),
                MinSize = new Vector2F(width, height)
            };
        }

        /// <summary>Creates a horizontal or vertical container.</summary>
        public static SceneUiNode Container(int id, SceneUiLayoutMode layout = SceneUiLayoutMode.Vertical,
            float width = 240f, float height = 180f, float spacing = 6f, float padding = 6f, bool rightToLeft = false)
        {
            return new SceneUiNode(id, layout.ToString())
            {
                LayoutMode = layout,
                Spacing = spacing,
                Padding = padding,
                RightToLeft = rightToLeft,
                SizeDelta = new Vector2F(width, height),
                MinSize = new Vector2F(width, height)
            };
        }
    }
}
