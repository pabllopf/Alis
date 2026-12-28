using System.Collections.Generic;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for anchors, container layout, clipping, hit testing, modals, focus, bindings, theme and text layout.</summary>
    public class SceneUiRuntimeTests
    {
        /// <summary>
        /// Buttons the canvas
        /// </summary>
        /// <param name="canvas">The canvas</param>
        /// <param name="parent">The parent</param>
        /// <param name="id">The id</param>
        /// <param name="text">The text</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <returns>The node</returns>
        private static SceneUiNode Button(SceneUiCanvas canvas, SceneUiNode parent, int id, string text, float width = 120f,
            float height = 30f)
        {
            SceneUiNode node = new SceneUiNode(id, text)
            {
                Text = text,
                Focusable = true,
                Interactable = true,
                SizeDelta = new Vector2F(width, height),
                MinSize = new Vector2F(width, height)
            };
            parent.Add(node);
            canvas.InvalidateLayout();
            return node;
        }

        /// <summary>
        /// Tests that anchors pin hud to corner across aspect ratios and layout invalidates
        /// </summary>
        [Fact]
        public void Anchors_PinHudToCornerAcrossAspectRatios_AndLayoutInvalidates()
        {
            SceneUiCanvas canvas = new SceneUiCanvas(new Vector2F(1920f, 1080f));
            SceneUiNode hud = new SceneUiNode(1, "Hud")
            {
                AnchorMin = new Vector2F(1f, 0f),
                AnchorMax = new Vector2F(1f, 0f),
                Pivot = new Vector2F(1f, 0f),
                AnchoredPosition = new Vector2F(-10f, 10f),
                SizeDelta = new Vector2F(32f, 32f),
                MinSize = new Vector2F(32f, 32f),
                MaxSize = new Vector2F(32f, 32f)
            };
            canvas.Root.Add(hud);
            canvas.Layout();
            Assert.Equal(1, canvas.LayoutPassCount);
            Assert.Equal(new Vector2F(1920f - 42f, 10f), hud.Bounds.Min);
            Assert.Equal(new Vector2F(32f, 32f), hud.Bounds.Size);

            canvas.SetCanvasSize(new Vector2F(1024f, 768f));
            canvas.Layout();
            Assert.Equal(2, canvas.LayoutPassCount);
            Assert.Equal(new Vector2F(1024f - 42f, 10f), hud.Bounds.Min);
            Assert.Equal(new Vector2F(32f, 32f), hud.Bounds.Size);

            SceneUiNode stretch = new SceneUiNode(2)
            {
                AnchorMin = new Vector2F(0f, 0f),
                AnchorMax = new Vector2F(1f, 1f),
                SizeDelta = new Vector2F(-20f, -20f),
                AnchoredPosition = new Vector2F(10f, 10f)
            };
            canvas.Root.Add(stretch);
            canvas.Layout();
            Assert.Equal(1024f - 20f, stretch.Bounds.Size.X);
            Assert.Equal(768f - 20f, stretch.Bounds.Size.Y);

            // Adding a node invalidates the cached layout automatically.
            canvas.Root.Add(new SceneUiNode(3) { SizeDelta = new Vector2F(10f, 10f) });
            canvas.Layout();
            Assert.Equal(4, canvas.LayoutPassCount);
        }

        /// <summary>
        /// Tests that container layout stacks buttons without overlap and clip blocks clicks
        /// </summary>
        [Fact]
        public void ContainerLayout_StacksButtonsWithoutOverlap_AndClipBlocksClicks()
        {
            SceneUiCanvas canvas = new SceneUiCanvas(new Vector2F(400f, 300f));
            SceneUiNode panel = new SceneUiNode(1, "Menu")
            {
                AnchorMin = new Vector2F(0f, 0f),
                AnchorMax = new Vector2F(1f, 1f),
                SizeDelta = new Vector2F(0f, 0f),
                LayoutMode = SceneUiLayoutMode.Vertical,
                Padding = 10f,
                Spacing = 8f,
                ClipChildren = true,
                MainAlignment = SceneUiAlign.Center
            };
            canvas.Root.Add(panel);
            List<SceneUiNode> buttons = new List<SceneUiNode>();
            for (int i = 1; i <= 4; i++)
            {
                buttons.Add(Button(canvas, panel, 10 + i, "Btn" + i, 0f, 40f));
            }

            canvas.Layout();
            Assert.Equal(panel.Bounds.Min.X + 10f, buttons[0].Bounds.Min.X);
            Assert.True(buttons[0].Bounds.Max.Y <= buttons[1].Bounds.Min.Y);
            Assert.Equal(8f, buttons[1].Bounds.Min.Y - buttons[0].Bounds.Max.Y, 3);
            Assert.True(buttons[0].Bounds.Min.Y > panel.Bounds.Min.Y); // center alignment

            // Horizontal layout and grid produce non-overlapping child rects.
            SceneUiNode row = new SceneUiNode(20)
            {
                AnchorMin = new Vector2F(0f, 0f), AnchorMax = new Vector2F(0f, 0f),
                Pivot = new Vector2F(0f, 0f), AnchoredPosition = new Vector2F(0f, 250f),
                SizeDelta = new Vector2F(400f, 40f), LayoutMode = SceneUiLayoutMode.Horizontal, Spacing = 5f
            };
            canvas.Root.Add(row);
            SceneUiNode a = Button(canvas, row, 31, "A", 100f, 30f);
            SceneUiNode b = Button(canvas, row, 32, "B", 100f, 30f);
            Assert.NotNull(a);
            Assert.NotNull(b);

            SceneUiNode grid = new SceneUiNode(40)
            {
                AnchorMin = new Vector2F(0f, 0f), AnchorMax = new Vector2F(0f, 0f),
                Pivot = new Vector2F(0f, 0f), AnchoredPosition = new Vector2F(0f, 0f),
                SizeDelta = new Vector2F(100f, 100f), LayoutMode = SceneUiLayoutMode.Grid, GridColumns = 2
            };
            grid.Add(new SceneUiNode(41) { SizeDelta = new Vector2F(10f, 10f) });
            grid.Add(new SceneUiNode(42) { SizeDelta = new Vector2F(10f, 10f) });
            canvas.Root.Add(grid);
            canvas.Layout();
            Assert.True(b.Bounds.Min.X >= a.Bounds.Max.X);
            Assert.Equal(50f, grid.Children[0].Bounds.Size.X, 2);
            Assert.Equal(100f, grid.Children[1].Bounds.Size.Y, 2);

            // Clipped child outside panel is not hittable.
            SceneUiNode far = Button(canvas, panel, 99, "Clipped", 100f, 40f);
            far.AnchorMin = new Vector2F(0f, 0f);
            far.AnchorMax = new Vector2F(0f, 0f);
            far.AnchoredPosition = new Vector2F(900f, 900f);
            canvas.Layout();
            Assert.NotNull(canvas.HitTest(new Vector2F(20f, 20f), out _)); // panel background/element
            Assert.Null(canvas.HitTest(new Vector2F(950f, 950f), out _));
        }

        /// <summary>
        /// Tests that pointer routing disabled buttons do not click or focus and modal blocks gameplay
        /// </summary>
        [Fact]
        public void PointerRouting_DisabledButtonsDoNotClickOrFocus_AndModalBlocksGameplay()
        {
            SceneUiCanvas canvas = new SceneUiCanvas(new Vector2F(800f, 600f));
            int firstClicks = 0;
            SceneUiNode first = Button(canvas, canvas.Root, 1, "Play", 200f, 50f);
            first.AnchorMin = new Vector2F(0f, 0f);
            first.AnchorMax = new Vector2F(0f, 0f);
            first.Pivot = new Vector2F(0f, 0f);
            first.AnchoredPosition = new Vector2F(100f, 100f);
            first.Clicked = (node, evt) => firstClicks++;
            SceneUiNode second = Button(canvas, first, 2, "Child", 50f, 20f);
            int secondClicks = 0;
            second.Clicked = (node, evt) => secondClicks++;

            SceneUiPointerEvent down = new SceneUiPointerEvent { Position = first.Bounds.Center };
            SceneUiDispatchResult result = canvas.PointerDown(new SceneUiPointerEvent { Position = new Vector2F(150f, 120f) });
            Assert.True(result.Handled);
            Assert.Equal(1, result.TargetId);
            Assert.Equal(1, canvas.FocusedNodeId);
            result = canvas.PointerUp(new SceneUiPointerEvent { Position = new Vector2F(150f, 120f) });
            Assert.Equal("Click", result.EventName);
            Assert.Equal(1, firstClicks);

            // Child topmost wins hit test.
            SceneUiDispatchResult move = canvas.PointerMove(new SceneUiPointerEvent { Position = second.Bounds.Center });
            Assert.Equal(2, move.TargetId);
            Assert.True(first.IsHovered);
            Assert.True(second.IsHovered);

            // Disabled/non-interactable button does not process click or focus.
            first.Interactable = false;
            second.Interactable = false;
            int focusEvents = 0;
            canvas.FocusChanged += (from, to) => focusEvents++;
            SceneUiDispatchResult disabledDown = canvas.PointerDown(new SceneUiPointerEvent { Position = second.Bounds.Center });
            Assert.False(disabledDown.Handled);
            Assert.Equal(0, disabledDown.TargetId);
            Assert.Equal(1, canvas.FocusedNodeId);
            Assert.Equal(0, focusEvents);
            Assert.False(canvas.Submit(2).Handled);
            Assert.Equal(0, secondClicks);
            first.Interactable = true;

            // Modal captures all pointer/click events including outside clicks (game does not see them).
            SceneUiNode modal = new SceneUiNode(3, "Modal")
            {
                AnchorMin = new Vector2F(0.25f, 0.25f), AnchorMax = new Vector2F(0.75f, 0.75f),
                SizeDelta = default, Interactable = true,
                LayoutMode = SceneUiLayoutMode.Vertical, Spacing = 5f
            };
            canvas.Root.Add(modal);
            SceneUiNode modalButton = Button(canvas, modal, 4, "OK", 80f, 30f);
            int okClicks = 0;
            modalButton.Clicked = (n, e) => okClicks++;
            // Save focus and open modal: first focusable inside modal is focused.
            canvas.Focus(1);
            Assert.True(canvas.OpenModal(3));
            Assert.Equal(4, canvas.FocusedNodeId);
            SceneUiDispatchResult outsideDown = canvas.PointerDown(new SceneUiPointerEvent { Position = new Vector2F(5f, 5f) });
            Assert.True(outsideDown.Handled);
            Assert.True(outsideDown.BlockedByModal);
            SceneUiDispatchResult outsideUp = canvas.PointerUp(new SceneUiPointerEvent { Position = new Vector2F(5f, 5f) });
            Assert.True(outsideUp.Handled);
            Assert.True(outsideUp.BlockedByModal);

            SceneUiNode modalBefore = modalButton;
            Assert.NotNull(modalBefore);
            SceneUiDispatchResult clickOk = canvas.PointerDown(new SceneUiPointerEvent { Position = modalButton.Bounds.Center });
            Assert.True(clickOk.Handled);
            Assert.False(clickOk.BlockedByModal);
            canvas.PointerUp(new SceneUiPointerEvent { Position = modalButton.Bounds.Center });
            Assert.Equal(1, okClicks);

            Assert.True(canvas.CloseModal());
            Assert.Equal(1, canvas.FocusedNodeId); // focus restored to origin button
            Assert.False(canvas.CloseModal());
            Assert.True(canvas.OpenModal(99) == false);
            _ = down;
        }

        /// <summary>
        /// Tests that focus navigation tab directional explicit and restore
        /// </summary>
        [Fact]
        public void FocusNavigation_TabDirectionalExplicitAndRestore()
        {
            SceneUiCanvas canvas = new SceneUiCanvas(new Vector2F(500f, 500f));
            SceneUiNode panel = new SceneUiNode(1)
            {
                AnchorMin = new Vector2F(0f, 0f), AnchorMax = new Vector2F(0f, 0f),
                Pivot = new Vector2F(0f, 0f), SizeDelta = new Vector2F(500f, 500f)
            };
            canvas.Root.Add(panel);
            SceneUiNode a = Button(canvas, panel, 10, "A", 60f, 30f);
            SceneUiNode b = Button(canvas, panel, 11, "B", 60f, 30f);
            SceneUiNode c = Button(canvas, panel, 12, "C", 60f, 30f);
            a.AnchorMin = a.AnchorMax = new Vector2F(0f, 0f);
            a.Pivot = new Vector2F(0f, 0f);
            a.AnchoredPosition = new Vector2F(10f, 10f);
            b.AnchorMin = b.AnchorMax = new Vector2F(0f, 0f);
            b.Pivot = new Vector2F(0f, 0f);
            b.AnchoredPosition = new Vector2F(100f, 10f);
            c.AnchorMin = c.AnchorMax = new Vector2F(0f, 0f);
            c.Pivot = new Vector2F(0f, 0f);
            c.AnchoredPosition = new Vector2F(10f, 80f);
            canvas.Layout();

            Assert.True(canvas.Focus(10));
            Assert.Equal(10, canvas.FocusedNodeId);
            Assert.True(a.IsFocused);
            Assert.True(canvas.FocusNext(SceneUiFocusDirection.Next));
            Assert.Equal(11, canvas.FocusedNodeId);
            Assert.True(canvas.FocusNext(SceneUiFocusDirection.Next));
            Assert.Equal(12, canvas.FocusedNodeId);
            Assert.True(canvas.FocusNext(SceneUiFocusDirection.Next)); // wraps
            Assert.Equal(10, canvas.FocusedNodeId);
            Assert.True(canvas.FocusNext(SceneUiFocusDirection.Previous)); // wraps backwards
            Assert.Equal(12, canvas.FocusedNodeId);

            // Directional geometric focus: from C(10,80) Up finds A(10,10), Right from A finds B.
            Assert.True(canvas.Focus(10));
            Assert.True(canvas.FocusDirectional(SceneUiFocusDirection.Right));
            Assert.Equal(11, canvas.FocusedNodeId);
            Assert.False(canvas.FocusDirectional(SceneUiFocusDirection.Down));
            Assert.True(canvas.Focus(12));
            Assert.True(canvas.FocusDirectional(SceneUiFocusDirection.Up));
            Assert.Equal(10, canvas.FocusedNodeId);

            // Explicit graph overrides geometry.
            a.SetExplicitFocus(SceneUiFocusDirection.Right, 12);
            Assert.True(canvas.FocusDirectional(SceneUiFocusDirection.Right));
            Assert.Equal(12, canvas.FocusedNodeId);
            a.Focusable = false;
            Assert.False(canvas.Focus(10));
            b.Visible = false;
            Assert.NotNull(c != null ? c : c);
            Assert.Equal(12, canvas.FocusedNodeId); // hidden button remains unless removed/focused elsewhere
            Assert.DoesNotContain(canvas.CollectFocusable(), n => n.Id == 11);
            SceneUiDispatchResult submit = canvas.Submit();
            Assert.True(submit.Handled);
            Assert.Equal(12, submit.TargetId);
            Assert.Single(canvas.CollectFocusable());
            Assert.True(a != null);
        }

        /// <summary>
        /// Tests that bindings update observable and unsubscribe on panel close
        /// </summary>
        [Fact]
        public void Bindings_UpdateObservableAndUnsubscribeOnPanelClose()
        {
            SceneUiCanvas canvas = new SceneUiCanvas(new Vector2F(400f, 100f));
            SceneUiObservable<string> health = new SceneUiObservable<string>("100 HP");
            SceneUiNode panel = new SceneUiNode(1) { SizeDelta = new Vector2F(300f, 60f) };
            canvas.Root.Add(panel);
            SceneUiNode label = new SceneUiNode(2, "HealthLabel") { SizeDelta = new Vector2F(200f, 30f) };
            panel.Add(label);
            SceneUiTextBinding binding = label.BindText(health, twoWay: true);
            Assert.Equal("100 HP", label.Text);
            Assert.Equal(1, health.SubscriberCount);
            health.Value = "80 HP";
            Assert.Equal("80 HP", label.Text);
            binding.SetFromControl("75 HP");
            Assert.Equal("75 HP", health.Value);
            Assert.Equal(1, health.SubscriberCount);

            // Closing/disposing the panel unsubscribes all bindings; later data changes do not call back.
            panel.Dispose();
            Assert.True(binding.IsDisposed);
            Assert.Equal(0, health.SubscriberCount);
            health.Value = "50 HP";
            Assert.Equal("75 HP", label.Text);
            binding.SetFromControl("ignored");
            Assert.Equal("50 HP", health.Value);
            binding.Dispose(); // idempotent
            Assert.Equal(0, health.SubscriberCount);
            Assert.Throws<System.ArgumentNullException>(() => label.BindText(null));
        }

        /// <summary>
        /// Tests that theme and overrides resolve and change
        /// </summary>
        [Fact]
        public void ThemeAndOverrides_ResolveAndChange()
        {
            SceneUiCanvas canvas = new SceneUiCanvas(new Vector2F(100f, 100f));
            SceneUiNode node = new SceneUiNode(1) { SizeDelta = new Vector2F(50f, 20f) };
            canvas.Root.Add(node);
            Assert.Equal(canvas.Theme.Background, node.ResolveBackground(canvas.Theme));
            Assert.Equal(canvas.Theme.Text, node.ResolveTextColor(canvas.Theme));
            node.Style = new SceneUiStyleOverride
            {
                Background = new Vector4F(1f, 0f, 0f, 1f),
                TextColor = new Vector4F(0f, 1f, 0f, 1f),
                CornerRadius = 12f,
                FontSize = 22f
            };
            Assert.Equal(new Vector4F(1f, 0f, 0f, 1f), node.ResolveBackground(canvas.Theme));
            Assert.Equal(new Vector4F(0f, 1f, 0f, 1f), node.ResolveTextColor(canvas.Theme));
            Assert.Equal(12f, node.ResolveCornerRadius(canvas.Theme));
            Assert.Equal(22f, node.ResolveFontSize(canvas.Theme));
            SceneUiNode plain = new SceneUiNode(2) { SizeDelta = new Vector2F(20f, 20f) };
            canvas.Root.Add(plain);
            canvas.Theme = new SceneUiTheme
            {
                Background = new Vector4F(0f, 0f, 1f, 1f),
                Control = new Vector4F(0f, 0f, 1f, 1f), Text = new Vector4F(1f, 1f, 0f, 1f), CornerRadius = 2f, FontSize = 11f
            };
            Assert.Equal(new Vector4F(0f, 0f, 1f, 1f), plain.ResolveBackground(canvas.Theme));
            Assert.Equal(2f, plain.ResolveCornerRadius(canvas.Theme));
            Assert.Equal(new Vector4F(1f, 0f, 0f, 1f), node.ResolveBackground(canvas.Theme)); // override preserved
            Assert.Equal(22f, node.ResolveFontSize(canvas.Theme));
        }

        /// <summary>
        /// Tests that text layout wraps accents truncates and reports fallback
        /// </summary>
        [Fact]
        public void TextLayout_WrapsAccentsTruncatesAndReportsFallback()
        {
            SceneTextLayoutResult wrapped = SceneTextLayout.Layout("Café résumé game information", 16f, 120f);
            Assert.True(wrapped.Lines.Count >= 2);
            Assert.True(wrapped.Width <= 120.01f);
            Assert.True(wrapped.Height > 0f);
            Assert.Equal(0, wrapped.FallbackGlyphCount);
            Assert.True(wrapped.GlyphCount > 10);

            SceneTextLayoutResult truncated = SceneTextLayout.Layout(
                "A very long label that does not fit in two lines of text", 16f, 100f, 2);
            Assert.Equal(2, truncated.Lines.Count);
            Assert.True(truncated.Truncated);
            Assert.EndsWith("...", truncated.Lines[1]);
            Assert.True(SceneTextLayout.MeasureWidth(truncated.Lines[1], 16f) <= 100.01f);

            string shortText = SceneTextLayout.TruncateWithEllipsis("abcdefghijklmnopqrstuvwxyz", 16f, 60f);
            Assert.EndsWith("...", shortText);
            Assert.True(SceneTextLayout.MeasureWidth(shortText, 16f) <= 60.01f);
            Assert.Equal("abc", SceneTextLayout.TruncateWithEllipsis("abc", 16f, 100f));
            Assert.Equal("...", SceneTextLayout.TruncateWithEllipsis("abc", 16f, 1f));

            SceneTextLayoutResult multiline = SceneTextLayout.Layout("Line1\nLine2\n", 10f);
            Assert.Equal(3, multiline.Lines.Count);
            Assert.Equal("Line2", multiline.Lines[1]);
            Assert.Equal("", multiline.Lines[2]);

            SceneTextLayoutResult unicode = SceneTextLayout.Layout("Hello \U0001F600 world \u03A9", 12f, 0f);
            Assert.True(unicode.GlyphCount > 10);
            Assert.True(unicode.FallbackGlyphCount >= 2);
            Assert.Equal(30f, SceneTextLayout.GetAlignOffset(SceneTextAlign.Center, 100f, 40f), 3);
            Assert.Equal(60f, SceneTextLayout.GetAlignOffset(SceneTextAlign.Right, 100f, 40f), 3);
            Assert.Equal(0f, SceneTextLayout.GetAlignOffset(SceneTextAlign.Left, 100f, 40f), 3);
        }
    }
}
