using System;
using System.Collections.Generic;
using System.IO;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Additional edge-case coverage for UI runtime, widgets, world-space UI, text layout and software renderer.</summary>
    public class SceneUiRenderCoverageTests
    {
        /// <summary>
        /// The counting disposable class
        /// </summary>
        /// <seealso cref="IDisposable"/>
        private sealed class CountingDisposable : IDisposable
        {
            /// <summary>
            /// Gets or sets the value of the dispose count
            /// </summary>
            public int DisposeCount { get; private set; }

            /// <summary>
            /// Disposes this instance
            /// </summary>
            public void Dispose()
            {
                DisposeCount++;
            }
        }

        /// <summary>
        /// Places the node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The node</returns>
        private static SceneUiNode Place(SceneUiNode node, float x, float y)
        {
            node.AnchorMin = new Vector2F(0f, 0f);
            node.AnchorMax = new Vector2F(0f, 0f);
            node.Pivot = new Vector2F(0f, 0f);
            node.AnchoredPosition = new Vector2F(x, y);
            return node;
        }

        /// <summary>
        /// Blacks the scene using the specified world size
        /// </summary>
        /// <param name="worldSize">The world size</param>
        /// <returns>The scene document</returns>
        private static SceneDocument BlackScene(float worldSize)
        {
            return new SceneDocument
            {
                WorldSize = new Vector2F(worldSize, worldSize),
                BackgroundColor = new Vector4F(0f, 0f, 0f, 1f)
            };
        }

        /// <summary>
        /// Defaults the view using the specified size
        /// </summary>
        /// <param name="size">The size</param>
        /// <returns>The scene view</returns>
        private static SceneView DefaultView(float size)
        {
            return new SceneView
            {
                Origin = new Vector2F(0f, 0f),
                Size = new Vector2F(size, size),
                Center = new Vector2F(size * 0.5f, size * 0.5f),
                Zoom = 1f
            };
        }

        /// <summary>
        /// Tests that canvas layout force dirty hidden clipping and container fallbacks
        /// </summary>
        [Fact]
        public void Canvas_LayoutForceDirtyHiddenClippingAndContainerFallbacks()
        {
            SceneUiCanvas canvas = new SceneUiCanvas(new Vector2F(200f, 100f));
            int completedCount = -1;
            int completedCalls = 0;
            canvas.LayoutCompleted += count =>
            {
                completedCount = count;
                completedCalls++;
            };

            canvas.Layout();
            Assert.Equal(1, canvas.LayoutPassCount);
            Assert.Equal(1, completedCount);
            Assert.Equal(1, completedCalls);
            canvas.Layout();
            Assert.Equal(1, canvas.LayoutPassCount); // cached layout is not recomputed
            canvas.Layout(force: true);
            Assert.Equal(2, canvas.LayoutPassCount);
            canvas.SetCanvasSize(new Vector2F(300f, 150f));
            canvas.Layout();
            Assert.Equal(3, canvas.LayoutPassCount);
            canvas.InvalidateLayout();
            canvas.Layout();
            Assert.Equal(4, canvas.LayoutPassCount);

            SceneUiNode detached = new SceneUiNode(50);
            int detachedInvalidations = 0;
            detached.LayoutInvalidated = () => detachedInvalidations++;
            detached.InvalidateLayout();
            Assert.Equal(1, detachedInvalidations);

            Assert.Throws<ArgumentNullException>(() => canvas.Root.Add(null));

            SceneUiCanvas containerCanvas = new SceneUiCanvas(new Vector2F(300f, 100f));
            SceneUiNode panel = Place(new SceneUiNode(1, "Panel")
            {
                SizeDelta = new Vector2F(300f, 100f),
                MinSize = new Vector2F(300f, 100f),
                LayoutMode = SceneUiLayoutMode.Horizontal,
                Padding = 10f,
                Spacing = 5f,
                MainAlignment = SceneUiAlign.End,
                ClipChildren = true
            }, 0f, 0f);
            containerCanvas.Root.Add(panel);
            SceneUiNode hidden = new SceneUiNode(2, "Hidden")
            {
                Visible = false,
                SizeDelta = new Vector2F(40f, 20f),
                MinSize = new Vector2F(40f, 20f)
            };
            panel.Add(hidden);
            SceneUiNode zeroSized = new SceneUiNode(3, "Zero")
            {
                SizeDelta = new Vector2F(0f, 20f)
            };
            panel.Add(zeroSized);
            SceneUiNode constrained = new SceneUiNode(4, "Constrained")
            {
                SizeDelta = new Vector2F(200f, 20f),
                MinSize = new Vector2F(50f, 10f),
                MaxSize = new Vector2F(60f, 30f)
            };
            panel.Add(constrained);

            int lastLayoutNodeCount = -1;
            containerCanvas.LayoutCompleted += count => lastLayoutNodeCount = count;
            containerCanvas.Layout();
            Assert.Equal(145f, zeroSized.Bounds.Min.X, 2);
            Assert.Equal(80f, zeroSized.Bounds.Size.X, 2); // zero size falls back to 80 on horizontal main axis
            Assert.Equal(230f, constrained.Bounds.Min.X, 2);
            Assert.Equal(60f, constrained.Bounds.Size.X, 2); // max size clamps 200 to 60
            Assert.Equal(0f, hidden.Bounds.Size.X, 2);
            Assert.Equal(5, lastLayoutNodeCount); // root, panel, two visible children and hidden child counter
            Assert.Equal(10f, zeroSized.Bounds.Min.Y, 2);
            Assert.Equal(80f, zeroSized.Bounds.Size.Y, 2);

            SceneUiCanvas verticalCanvas = new SceneUiCanvas(new Vector2F(200f, 200f));
            SceneUiNode vertical = Place(new SceneUiNode(20, "Vertical")
            {
                SizeDelta = new Vector2F(100f, 100f),
                MinSize = new Vector2F(100f, 100f),
                LayoutMode = SceneUiLayoutMode.Vertical,
                MainAlignment = SceneUiAlign.Center
            }, 0f, 0f);
            verticalCanvas.Root.Add(vertical);
            SceneUiNode verticalZero = new SceneUiNode(21, "VZero")
            {
                SizeDelta = new Vector2F(20f, 0f)
            };
            vertical.Add(verticalZero);
            verticalCanvas.Layout();
            Assert.Equal(30f, verticalZero.Bounds.Size.Y, 2); // vertical fallback main size is 30
            Assert.Equal(35f, verticalZero.Bounds.Min.Y, 2);

            SceneUiCanvas gridCanvas = new SceneUiCanvas(new Vector2F(200f, 200f));
            SceneUiNode grid = Place(new SceneUiNode(30, "Grid")
            {
                SizeDelta = new Vector2F(100f, 90f),
                MinSize = new Vector2F(100f, 90f),
                LayoutMode = SceneUiLayoutMode.Grid,
                GridColumns = 2,
                RightToLeft = true
            }, 0f, 0f);
            SceneUiNode g0 = new SceneUiNode(31);
            SceneUiNode g1 = new SceneUiNode(32);
            SceneUiNode g2 = new SceneUiNode(33);
            grid.Add(g0);
            grid.Add(g1);
            grid.Add(g2);
            gridCanvas.Root.Add(grid);

            SceneUiNode singleColumn = Place(new SceneUiNode(40, "Single")
            {
                SizeDelta = new Vector2F(80f, 60f),
                MinSize = new Vector2F(80f, 60f),
                LayoutMode = SceneUiLayoutMode.Grid,
                GridColumns = 0
            }, 120f, 0f);
            SceneUiNode s0 = new SceneUiNode(41);
            SceneUiNode s1 = new SceneUiNode(42);
            singleColumn.Add(s0);
            singleColumn.Add(s1);
            gridCanvas.Root.Add(singleColumn);

            SceneUiNode emptyGrid = Place(new SceneUiNode(45, "EmptyGrid")
            {
                SizeDelta = new Vector2F(50f, 50f),
                MinSize = new Vector2F(50f, 50f),
                LayoutMode = SceneUiLayoutMode.Grid,
                GridColumns = 3
            }, 120f, 100f);
            gridCanvas.Root.Add(emptyGrid);
            gridCanvas.InvalidateLayout();
            gridCanvas.Layout();

            Assert.Equal(50f, g0.Bounds.Min.X, 2);
            Assert.Equal(0f, g1.Bounds.Min.X, 2);
            Assert.Equal(50f, g2.Bounds.Min.X, 2);
            Assert.Equal(45f, g2.Bounds.Min.Y, 2);
            Assert.Equal(45f, g0.Bounds.Size.Y, 2);
            Assert.Equal(80f, s0.Bounds.Size.X, 2);
            Assert.Equal(30f, s0.Bounds.Size.Y, 2);
            Assert.Equal(30f, s1.Bounds.Min.Y, 2);
            Assert.Equal(0f, emptyGrid.Bounds.Size.X - 50f, 2);

            SceneUiCanvas clipCanvas = new SceneUiCanvas(new Vector2F(200f, 200f));
            SceneUiNode outer = Place(new SceneUiNode(60, "Outer")
            {
                SizeDelta = new Vector2F(100f, 100f),
                MinSize = new Vector2F(100f, 100f),
                ClipChildren = true
            }, 0f, 0f);
            SceneUiNode inner = Place(new SceneUiNode(61, "Inner")
            {
                SizeDelta = new Vector2F(100f, 100f),
                MinSize = new Vector2F(100f, 100f),
                ClipChildren = true
            }, 50f, 50f);
            SceneUiNode leaf = Place(new SceneUiNode(62, "Leaf")
            {
                SizeDelta = new Vector2F(20f, 20f),
                MinSize = new Vector2F(20f, 20f)
            }, 10f, 10f);
            inner.Add(leaf);
            outer.Add(inner);
            clipCanvas.Root.Add(outer);
            clipCanvas.Layout();

            Assert.True(inner.ClipRect.HasValue);
            Assert.Equal(new Vector2F(50f, 50f), inner.ClipRect.Value.Min);
            Assert.Equal(new Vector2F(100f, 100f), inner.ClipRect.Value.Max);
            Assert.True(leaf.ClipRect.HasValue);
            Assert.Equal(new Vector2F(50f, 50f), leaf.ClipRect.Value.Min);
            Assert.Equal(new Vector2F(100f, 100f), leaf.ClipRect.Value.Max);
            Assert.Equal(62, clipCanvas.HitTest(new Vector2F(70f, 70f), out bool blockedInside).Id);
            Assert.False(blockedInside);
            Assert.Equal(60, clipCanvas.HitTest(new Vector2F(20f, 20f), out _).Id);
            Assert.Null(clipCanvas.HitTest(new Vector2F(120f, 70f), out _));

            SceneUiCanvas zeroCanvas = new SceneUiCanvas(new Vector2F(0f, 0f));
            Assert.Null(zeroCanvas.HitTest(new Vector2F(0f, 0f), out bool zeroBlocked));
            Assert.False(zeroBlocked);
        }

        /// <summary>
        /// Tests that node validation bindings observable and style fallbacks
        /// </summary>
        [Fact]
        public void Node_ValidationBindingsObservableAndStyleFallbacks()
        {
            Assert.Equal(string.Empty, new SceneUiNode(1, null).Name);
            Assert.Equal("Node", new SceneUiNode(2).Name);

            SceneUiNode root = new SceneUiNode(10, "Root");
            int rootInvalidations = 0;
            root.LayoutInvalidated = () => rootInvalidations++;
            SceneUiNode parentA = new SceneUiNode(11, "A");
            SceneUiNode parentB = new SceneUiNode(12, "B");
            root.Add(parentA);
            root.Add(parentB);
            Assert.Equal(2, rootInvalidations);
            SceneUiNode child = new SceneUiNode(13, "Child");
            SceneUiNode leaf = new SceneUiNode(14, "Leaf");
            child.Add(leaf);
            parentA.Add(child);
            Assert.Equal(3, rootInvalidations);
            Assert.Same(parentA, child.Parent);
            parentB.Add(child);
            Assert.Equal(5, rootInvalidations);
            Assert.Empty(parentA.Children);
            Assert.Single(parentB.Children);
            Assert.Same(parentB, child.Parent);
            Assert.Same(root, root.FindById(10));
            Assert.Same(child, root.FindById(13));
            Assert.Same(leaf, root.FindById(14));
            Assert.Null(root.FindById(999));
            Assert.False(parentB.Remove(null));
            Assert.False(parentB.Remove(leaf));
            Assert.True(parentB.Remove(child));
            Assert.Null(child.Parent);
            Assert.False(parentB.Remove(child));
            Assert.Equal(6, rootInvalidations);

            CountingDisposable rootDisposable = new CountingDisposable();
            CountingDisposable leafDisposable = new CountingDisposable();
            root.AddDisposable(null);
            root.AddDisposable(rootDisposable);
            leaf.AddDisposable(leafDisposable);
            parentB.Add(child);
            root.Dispose();
            Assert.Equal(1, rootDisposable.DisposeCount);
            Assert.Equal(1, leafDisposable.DisposeCount);
            root.Dispose();
            Assert.Equal(1, rootDisposable.DisposeCount);
            Assert.Equal(1, leafDisposable.DisposeCount);

            SceneUiObservable<string> observable = new SceneUiObservable<string>("a");
            int valueChanges = 0;
            string lastValue = null;
            observable.ValueChanged += value =>
            {
                valueChanges++;
                lastValue = value;
            };
            observable.Value = "a";
            Assert.Equal(0, valueChanges);
            observable.Value = "b";
            Assert.Equal(1, valueChanges);
            Assert.Equal("b", lastValue);
            Assert.Equal(0, observable.SubscriberCount);

            SceneUiNode bound = new SceneUiNode(20, "Bound");
            SceneUiTextBinding binding = bound.BindText(observable, twoWay: false);
            Assert.Equal("b", bound.Text);
            Assert.Equal(1, observable.SubscriberCount);
            binding.SetFromControl("manual");
            Assert.Equal("manual", bound.Text);
            Assert.Equal("b", observable.Value);
            observable.Value = "c";
            Assert.Equal("c", bound.Text);
            binding.SetFromControl(null);
            Assert.Equal(string.Empty, bound.Text);
            Assert.Equal("c", observable.Value);
            binding.Dispose();
            Assert.True(binding.IsDisposed);
            Assert.Equal(0, observable.SubscriberCount);
            binding.SetFromControl("ignored");
            Assert.Equal(string.Empty, bound.Text);
            observable.Value = "d";
            Assert.Equal(string.Empty, bound.Text);
            binding.Dispose();
            Assert.Equal(0, observable.SubscriberCount);

            SceneUiObservable<string> nullObservable = new SceneUiObservable<string>(null);
            SceneUiNode nullBound = new SceneUiNode(21, "NullBound");
            SceneUiTextBinding nullBinding = nullBound.BindText(nullObservable);
            Assert.Equal(string.Empty, nullBound.Text);
            Assert.Equal(1, nullObservable.SubscriberCount);
            nullBinding.Dispose();
            Assert.Equal(0, nullObservable.SubscriberCount);

            SceneUiNode slider = new SceneUiNode(30, "Slider")
            {
                MinValue = 0f,
                MaxValue = 10f,
                Value = 5f,
                Step = 3f
            };
            int sliderEvents = 0;
            float sliderLast = 0f;
            slider.ValueChanged += (node, value) =>
            {
                sliderEvents++;
                sliderLast = value;
            };
            slider.SetValue(4.6f);
            Assert.Equal(6f, slider.Value, 3); // quantized to step 3
            Assert.Equal(1, sliderEvents);
            Assert.Equal(6f, sliderLast, 3);
            slider.SetValue(6f);
            Assert.Equal(1, sliderEvents);
            slider.SetValue(float.NaN);
            slider.SetValue(float.PositiveInfinity);
            slider.SetValue(float.NegativeInfinity);
            Assert.Equal(6f, slider.Value, 3);
            Assert.Equal(1, sliderEvents);
            slider.SetValue(100f);
            Assert.Equal(10f, slider.Value, 3);
            Assert.Equal(2, sliderEvents);
            slider.SetValue(-50f, notify: false);
            Assert.Equal(0f, slider.Value, 3);
            Assert.Equal(2, sliderEvents);
            Assert.Equal(0f, slider.NormalizedValue, 3);

            SceneUiNode badRange = new SceneUiNode(31, "BadRange")
            {
                MinValue = 10f,
                MaxValue = 5f,
                Value = 0f
            };
            int badEvents = 0;
            badRange.ValueChanged += (node, value) => badEvents++;
            Assert.Equal(0f, badRange.NormalizedValue, 3);
            badRange.SetValue(20f);
            Assert.Equal(10f, badRange.Value, 3);
            Assert.Equal(1, badEvents);
            badRange.SetValue(100f);
            Assert.Equal(1, badEvents);

            SceneUiNode emptyDropdown = new SceneUiNode(40, "EmptyDropdown");
            int emptySelectionEvents = 0;
            emptyDropdown.SelectionChanged += (node, index) => emptySelectionEvents++;
            emptyDropdown.SetSelectedIndex(1);
            Assert.Equal(0, emptyDropdown.SelectedIndex);
            Assert.Equal(0, emptySelectionEvents);

            SceneUiNode dropdown = new SceneUiNode(41, "Dropdown");
            dropdown.Options.Add("A");
            dropdown.Options.Add("B");
            int selectionEvents = 0;
            int lastSelection = -1;
            dropdown.SelectionChanged += (node, index) =>
            {
                selectionEvents++;
                lastSelection = index;
            };
            dropdown.SetSelectedIndex(0);
            Assert.Equal(string.Empty, dropdown.Text);
            Assert.Equal(0, selectionEvents);
            dropdown.SetSelectedIndex(5);
            Assert.Equal(1, dropdown.SelectedIndex);
            Assert.Equal("B", dropdown.Text);
            Assert.Equal(1, selectionEvents);
            Assert.Equal(1, lastSelection);
            dropdown.SetSelectedIndex(-3, notify: false);
            Assert.Equal(0, dropdown.SelectedIndex);
            Assert.Equal("A", dropdown.Text);
            Assert.Equal(1, selectionEvents);
            dropdown.SetSelectedIndex(1);
            Assert.Equal(2, selectionEvents);
            Assert.Equal(1, lastSelection);

            SceneUiNode focusNode = new SceneUiNode(50, "Focus");
            Assert.False(focusNode.TryGetExplicitFocus(SceneUiFocusDirection.Next, out int focusTarget));
            Assert.Equal(0, focusTarget);
            focusNode.SetExplicitFocus(SceneUiFocusDirection.Next, 42);
            Assert.True(focusNode.TryGetExplicitFocus(SceneUiFocusDirection.Next, out focusTarget));
            Assert.Equal(42, focusTarget);
            focusNode.SetExplicitFocus(SceneUiFocusDirection.Next, 43);
            Assert.True(focusNode.TryGetExplicitFocus(SceneUiFocusDirection.Next, out focusTarget));
            Assert.Equal(43, focusTarget);
            Assert.False(focusNode.TryGetExplicitFocus(SceneUiFocusDirection.Previous, out _));

            SceneUiTheme theme = new SceneUiTheme
            {
                Background = new Vector4F(0.1f, 0.2f, 0.3f, 1f),
                Text = new Vector4F(0.9f, 0.8f, 0.7f, 1f),
                CornerRadius = 4f,
                FontSize = 14f
            };
            SceneUiNode styled = new SceneUiNode(60, "Styled")
            {
                Style = new SceneUiStyleOverride
                {
                    Background = new Vector4F(1f, 0f, 0f, 1f)
                }
            };
            Assert.Equal(new Vector4F(1f, 0f, 0f, 1f), styled.ResolveBackground(theme));
            Assert.Equal(theme.Text, styled.ResolveTextColor(theme));
            Assert.Equal(4f, styled.ResolveCornerRadius(theme));
            Assert.Equal(14f, styled.ResolveFontSize(theme));
        }

        /// <summary>
        /// Tests that canvas pointer edge drag hover submit and widget fallbacks
        /// </summary>
        [Fact]
        public void Canvas_PointerEdgeDragHoverSubmitAndWidgetFallbacks()
        {
            SceneUiCanvas canvas = new SceneUiCanvas(new Vector2F(400f, 300f));
            Assert.Throws<ArgumentNullException>(() => canvas.PointerDown(null));
            Assert.Throws<ArgumentNullException>(() => canvas.PointerUp(null));
            Assert.Throws<ArgumentNullException>(() => canvas.PointerMove(null));

            int buttonClicks = 0;
            int lastButton = -1;
            SceneUiNode button = Place(SceneUiWidgets.Button(1, "A", (node, evt) =>
            {
                buttonClicks++;
                lastButton = evt.Button;
            }, 100f, 40f), 10f, 10f);
            canvas.Root.Add(button);
            canvas.Layout();

            SceneUiPointerEvent loneUp = new SceneUiPointerEvent { Position = button.Bounds.Center };
            SceneUiDispatchResult loneResult = canvas.PointerUp(loneUp);
            Assert.False(loneResult.Handled);
            Assert.Equal(1, loneResult.TargetId);
            Assert.Equal("PointerUp", loneResult.EventName);
            Assert.False(loneResult.BlockedByModal);
            Assert.False(loneUp.Handled);
            Assert.Same(loneResult, canvas.LastDispatch);

            canvas.PointerDown(new SceneUiPointerEvent { Position = button.Bounds.Center, Button = 2 });
            SceneUiDispatchResult missedUp = canvas.PointerUp(new SceneUiPointerEvent { Position = new Vector2F(350f, 250f) });
            Assert.False(missedUp.Handled);
            Assert.Equal(0, missedUp.TargetId);
            Assert.Equal("PointerUp", missedUp.EventName);
            Assert.Equal(0, buttonClicks);

            SceneUiDispatchResult down = canvas.PointerDown(new SceneUiPointerEvent { Position = button.Bounds.Center, Button = 2 });
            Assert.True(down.Handled);
            Assert.Equal(1, down.TargetId);
            SceneUiPointerEvent clickUp = new SceneUiPointerEvent { Position = button.Bounds.Center, Button = 2 };
            SceneUiDispatchResult click = canvas.PointerUp(clickUp);
            Assert.True(click.Handled);
            Assert.Equal("Click", click.EventName);
            Assert.Equal(1, click.TargetId);
            Assert.True(clickUp.Handled);
            Assert.Equal(1, buttonClicks);
            Assert.Equal(2, lastButton);

            SceneUiDispatchResult moveOver = canvas.PointerMove(new SceneUiPointerEvent { Position = button.Bounds.Center });
            Assert.True(moveOver.Handled);
            Assert.Equal(1, moveOver.TargetId);
            Assert.Equal("PointerMove", moveOver.EventName);
            Assert.True(button.IsHovered);
            Assert.True(canvas.Root.IsHovered);
            SceneUiDispatchResult moveAway = canvas.PointerMove(new SceneUiPointerEvent { Position = new Vector2F(350f, 250f) });
            Assert.False(moveAway.Handled);
            Assert.Equal(0, moveAway.TargetId);
            Assert.Equal("PointerMove", moveAway.EventName);
            Assert.False(button.IsHovered);
            Assert.False(canvas.Root.IsHovered);

            SceneUiNode panel = Place(new SceneUiNode(2, "HiddenPanel")
            {
                SizeDelta = new Vector2F(100f, 100f),
                MinSize = new Vector2F(100f, 100f)
            }, 200f, 10f);
            canvas.Root.Add(panel);
            int hiddenClicks = 0;
            SceneUiNode hiddenChild = Place(SceneUiWidgets.Button(3, "B", (node, evt) => hiddenClicks++, 50f, 20f), 0f, 0f);
            panel.Add(hiddenChild);
            canvas.Layout();
            panel.Visible = false;
            canvas.InvalidateLayout();
            canvas.Layout();
            SceneUiDispatchResult hiddenDown = canvas.PointerDown(new SceneUiPointerEvent { Position = hiddenChild.Bounds.Center });
            Assert.False(hiddenDown.Handled);
            Assert.Equal(0, hiddenDown.TargetId);
            SceneUiDispatchResult hiddenSubmit = canvas.Submit(3);
            Assert.False(hiddenSubmit.Handled);
            Assert.Equal(0, hiddenSubmit.TargetId);
            panel.Visible = true;
            canvas.InvalidateLayout();
            canvas.Layout();
            SceneUiDispatchResult enabledSubmit = canvas.Submit(3);
            Assert.True(enabledSubmit.Handled);
            Assert.Equal(3, enabledSubmit.TargetId);
            Assert.Equal(1, hiddenClicks);

            Assert.False(canvas.Submit(999).Handled);
            SceneUiNode label = Place(SceneUiWidgets.Label(4, "Label"), 300f, 220f);
            canvas.Root.Add(label);
            canvas.Layout();
            Assert.False(canvas.Submit(4).Handled);
            button.Visible = false;
            canvas.InvalidateLayout();
            canvas.Layout();
            Assert.False(canvas.Submit(1).Handled);
            button.Visible = true;
            canvas.InvalidateLayout();
            canvas.Layout();

            int unknownClicks = 0;
            SceneUiPointerEvent capturedEvent = null;
            SceneUiNode unknown = Place(new SceneUiNode(7, "Unknown")
            {
                Widget = (SceneUiWidgetKind)999,
                Interactable = true,
                Focusable = true,
                SizeDelta = new Vector2F(40f, 20f),
                MinSize = new Vector2F(40f, 20f)
            }, 300f, 100f);
            unknown.Clicked = (node, evt) =>
            {
                unknownClicks++;
                capturedEvent = evt;
            };
            canvas.Root.Add(unknown);
            canvas.Layout();
            SceneUiDispatchResult unknownSubmit = canvas.Submit(7);
            Assert.True(unknownSubmit.Handled);
            Assert.Equal(7, unknownSubmit.TargetId);
            Assert.Equal(1, unknownClicks);
            Assert.NotNull(capturedEvent);
            Assert.Equal(0, capturedEvent.Button);
            Assert.True(capturedEvent.Handled);
            Assert.Equal(unknown.Bounds.Center, capturedEvent.Position);

            int emptyDropdownClicks = 0;
            int emptyDropdownSelections = 0;
            SceneUiNode emptyDropdown = Place(SceneUiWidgets.Dropdown(8, null, 0,
                (node, index) => emptyDropdownSelections++), 300f, 150f);
            emptyDropdown.Clicked = (node, evt) => emptyDropdownClicks++;
            canvas.Root.Add(emptyDropdown);
            canvas.Layout();
            SceneUiDispatchResult emptyDropdownSubmit = canvas.Submit(8);
            Assert.True(emptyDropdownSubmit.Handled);
            Assert.Equal(8, emptyDropdownSubmit.TargetId);
            Assert.Equal(1, emptyDropdownClicks);
            Assert.Equal(0, emptyDropdownSelections);
            Assert.Equal(0, emptyDropdown.SelectedIndex);
            Assert.Equal(string.Empty, emptyDropdown.Text);

            int zeroSliderClicks = 0;
            SceneUiNode zeroSlider = Place(SceneUiWidgets.Slider(9, 0f, 10f, 5f, 0f, null, 0f, 20f), 300f, 200f);
            zeroSlider.Clicked = (node, evt) => zeroSliderClicks++;
            canvas.Root.Add(zeroSlider);
            canvas.Layout();
            Assert.Equal(0f, zeroSlider.Bounds.Size.X, 3);
            SceneUiDispatchResult zeroSliderSubmit = canvas.Submit(9);
            Assert.True(zeroSliderSubmit.Handled);
            Assert.Equal(9, zeroSliderSubmit.TargetId);
            Assert.Equal(1, zeroSliderClicks);
            Assert.Equal(5f, zeroSlider.Value, 3);

            SceneUiCanvas dragCanvas = new SceneUiCanvas(new Vector2F(400f, 300f));
            int sliderAClicks = 0;
            SceneUiNode sliderA = Place(SceneUiWidgets.Slider(1, 0f, 100f, 0f, 0f, null, 100f, 20f), 50f, 50f);
            sliderA.Clicked = (node, evt) => sliderAClicks++;
            dragCanvas.Root.Add(sliderA);
            SceneUiNode sliderB = Place(SceneUiWidgets.Slider(2, 0f, 100f, 0f, 0f, null, 100f, 20f), 50f, 150f);
            int sliderBClicks = 0;
            sliderB.Clicked = (node, evt) => sliderBClicks++;
            dragCanvas.Root.Add(sliderB);
            dragCanvas.Layout();

            SceneUiDispatchResult sliderADown = dragCanvas.PointerDown(new SceneUiPointerEvent { Position = new Vector2F(100f, 60f) });
            Assert.True(sliderADown.Handled);
            Assert.Equal("Slider", sliderADown.EventName);
            Assert.Equal(50f, sliderA.Value, 3);
            SceneUiPointerEvent sliderADrag = new SceneUiPointerEvent { Position = new Vector2F(200f, 60f) };
            SceneUiDispatchResult sliderAMove = dragCanvas.PointerMove(sliderADrag);
            Assert.True(sliderAMove.Handled);
            Assert.True(sliderADrag.Handled);
            Assert.Equal(1, sliderAMove.TargetId);
            Assert.Equal("Slider", sliderAMove.EventName);
            Assert.Equal(100f, sliderA.Value, 3);
            SceneUiDispatchResult sliderAUp = dragCanvas.PointerUp(new SceneUiPointerEvent { Position = new Vector2F(200f, 60f) });
            Assert.False(sliderAUp.Handled);
            Assert.Equal("PointerUp", sliderAUp.EventName);
            Assert.Equal(0, sliderAClicks);

            SceneUiDispatchResult sliderBDown = dragCanvas.PointerDown(new SceneUiPointerEvent { Position = new Vector2F(100f, 160f) });
            Assert.True(sliderBDown.Handled);
            Assert.Equal(50f, sliderB.Value, 3);
            sliderB.Visible = false;
            SceneUiDispatchResult hiddenDragMove = dragCanvas.PointerMove(new SceneUiPointerEvent { Position = new Vector2F(120f, 160f) });
            Assert.False(hiddenDragMove.Handled);
            Assert.Equal(0, hiddenDragMove.TargetId);
            Assert.Equal("PointerMove", hiddenDragMove.EventName);
            Assert.Equal(50f, sliderB.Value, 3);
            sliderB.Visible = true;
            sliderB.Interactable = false;
            SceneUiDispatchResult disabledDragMove = dragCanvas.PointerMove(new SceneUiPointerEvent { Position = new Vector2F(120f, 160f) });
            Assert.False(disabledDragMove.Handled);
            Assert.Equal(0, disabledDragMove.TargetId);
            Assert.Equal(50f, sliderB.Value, 3);
            sliderB.Interactable = true;
            SceneUiDispatchResult activeDragMove = dragCanvas.PointerMove(new SceneUiPointerEvent { Position = new Vector2F(120f, 160f) });
            Assert.True(activeDragMove.Handled);
            Assert.Equal(2, activeDragMove.TargetId);
            Assert.Equal("Slider", activeDragMove.EventName);
            Assert.Equal(70f, sliderB.Value, 3);
            SceneUiDispatchResult sliderBUp = dragCanvas.PointerUp(new SceneUiPointerEvent { Position = new Vector2F(120f, 160f) });
            Assert.Equal("Click", sliderBUp.EventName);
            Assert.Equal(1, sliderBClicks);
        }

        /// <summary>
        /// Tests that canvas wheel modal nesting and restore fallbacks
        /// </summary>
        [Fact]
        public void Canvas_WheelModalNestingAndRestoreFallbacks()
        {
            SceneUiCanvas canvas = new SceneUiCanvas(new Vector2F(400f, 300f));
            SceneUiNode scroll = Place(SceneUiWidgets.ScrollView(1, 100f, 60f), 10f, 10f);
            canvas.Root.Add(scroll);
            scroll.Add(SceneUiWidgets.Button(11, "One", null, 80f, 30f));
            scroll.Add(SceneUiWidgets.Button(12, "Two", null, 80f, 30f));
            SceneUiNode thirdChild = SceneUiWidgets.Button(13, "Three", null, 80f, 30f);
            scroll.Add(thirdChild);
            SceneUiNode otherButton = Place(SceneUiWidgets.Button(2, "Other", null, 50f, 30f), 300f, 10f);
            canvas.Root.Add(otherButton);
            List<float> scrolledValues = new List<float>();
            scroll.Scrolled = (node, value) => scrolledValues.Add(value);
            canvas.Layout();
            Assert.Equal(46f, scroll.ScrollMax, 3);

            SceneUiDispatchResult wheel1 = canvas.PointerWheel(new Vector2F(12f, 50f), 1f);
            Assert.True(wheel1.Handled);
            Assert.Equal(1, wheel1.TargetId);
            Assert.Equal("Scroll", wheel1.EventName);
            Assert.Equal(32f, scroll.ScrollOffset, 3);
            SceneUiDispatchResult wheelZero = canvas.PointerWheel(new Vector2F(12f, 50f), 0f);
            Assert.True(wheelZero.Handled);
            Assert.Equal(32f, scroll.ScrollOffset, 3);
            Assert.Single(scrolledValues);
            canvas.PointerWheel(new Vector2F(12f, 50f), -100f);
            Assert.Equal(0f, scroll.ScrollOffset, 3);
            canvas.PointerWheel(new Vector2F(12f, 50f), 100f);
            Assert.Equal(46f, scroll.ScrollOffset, 3);

            canvas.Layout();
            SceneUiDispatchResult wheelChild = canvas.PointerWheel(thirdChild.Bounds.Center, -1f);
            Assert.True(wheelChild.Handled);
            Assert.Equal(1, wheelChild.TargetId); // scroll view ancestor id, not child id
            Assert.Equal(14f, scroll.ScrollOffset, 3);
            Assert.Equal(new[] {32f, 0f, 46f, 14f}, scrolledValues);

            SceneUiDispatchResult wheelOther = canvas.PointerWheel(otherButton.Bounds.Center, 1f);
            Assert.False(wheelOther.Handled);
            Assert.Equal(2, wheelOther.TargetId);
            Assert.Equal("Scroll", wheelOther.EventName);
            Assert.Equal(14f, scroll.ScrollOffset, 3);
            SceneUiDispatchResult wheelEmpty = canvas.PointerWheel(new Vector2F(380f, 280f), 1f);
            Assert.False(wheelEmpty.Handled);
            Assert.Equal(0, wheelEmpty.TargetId);

            SceneUiCanvas modalCanvas = new SceneUiCanvas(new Vector2F(500f, 400f));
            int aClicks = 0;
            SceneUiNode a = Place(SceneUiWidgets.Button(1, "A", (node, evt) => aClicks++, 120f, 32f), 10f, 10f);
            SceneUiNode b = Place(SceneUiWidgets.Button(2, "B", null, 120f, 32f), 10f, 60f);
            SceneUiNode hiddenModal = Place(new SceneUiNode(3, "HiddenModal")
            {
                Visible = false,
                Interactable = true,
                Focusable = true,
                SizeDelta = new Vector2F(100f, 100f),
                MinSize = new Vector2F(100f, 100f)
            }, 100f, 100f);
            SceneUiNode modal = Place(new SceneUiNode(4, "Modal")
            {
                Interactable = true,
                SizeDelta = new Vector2F(200f, 200f),
                MinSize = new Vector2F(200f, 200f),
                LayoutMode = SceneUiLayoutMode.Vertical
            }, 100f, 100f);
            SceneUiNode label = SceneUiWidgets.Label(5, "Label");
            SceneUiNode hiddenChild = new SceneUiNode(7, "HiddenChild")
            {
                Visible = false,
                Focusable = true,
                Interactable = true
            };
            SceneUiNode modalButton = SceneUiWidgets.Button(6, "M");
            modal.Add(label);
            modal.Add(hiddenChild);
            modal.Add(modalButton);
            modalCanvas.Root.Add(a);
            modalCanvas.Root.Add(b);
            modalCanvas.Root.Add(hiddenModal);
            modalCanvas.Root.Add(modal);
            modalCanvas.Layout();

            Assert.False(modalCanvas.OpenModal(99));
            Assert.False(modalCanvas.OpenModal(3));
            Assert.True(modalCanvas.Focus(1));
            Assert.True(modalCanvas.OpenModal(4));
            Assert.Equal(4, modalCanvas.ModalNodeId);
            Assert.Equal(6, modalCanvas.FocusedNodeId);
            List<SceneUiNode> modalFocusables = modalCanvas.CollectFocusable();
            Assert.Single(modalFocusables);
            Assert.Equal(6, modalFocusables[0].Id);
            Assert.False(modalCanvas.Focus(2));
            Assert.False(modalCanvas.Focus(1));
            Assert.False(modalCanvas.Focus(4));
            Assert.False(modalCanvas.Focus(6));

            SceneUiPointerEvent outsideMoveEvent = new SceneUiPointerEvent { Position = new Vector2F(5f, 5f) };
            SceneUiDispatchResult outsideMove = modalCanvas.PointerMove(outsideMoveEvent);
            Assert.True(outsideMove.Handled);
            Assert.True(outsideMove.BlockedByModal);
            Assert.Equal(0, outsideMove.TargetId);
            Assert.Equal("PointerMove", outsideMove.EventName);
            Assert.True(outsideMoveEvent.Handled);

            SceneUiDispatchResult insideMove = modalCanvas.PointerMove(new SceneUiPointerEvent { Position = new Vector2F(250f, 250f) });
            Assert.True(insideMove.Handled);
            Assert.False(insideMove.BlockedByModal);
            Assert.Equal(4, insideMove.TargetId);
            Assert.Equal("PointerMove", insideMove.EventName);

            SceneUiDispatchResult blockedWheel = modalCanvas.PointerWheel(new Vector2F(5f, 5f), 1f);
            Assert.True(blockedWheel.Handled);
            Assert.True(blockedWheel.BlockedByModal);
            Assert.Equal(0, blockedWheel.TargetId);
            Assert.Equal("Scroll", blockedWheel.EventName);
            SceneUiDispatchResult plainWheel = modalCanvas.PointerWheel(new Vector2F(250f, 250f), 1f);
            Assert.False(plainWheel.Handled);
            Assert.False(plainWheel.BlockedByModal);
            Assert.Equal(4, plainWheel.TargetId);
            Assert.Equal("Scroll", plainWheel.EventName);

            SceneUiNode modal2 = Place(new SceneUiNode(8, "Modal2")
            {
                Interactable = true,
                SizeDelta = new Vector2F(100f, 100f),
                MinSize = new Vector2F(100f, 100f)
            }, 250f, 50f);
            SceneUiNode nestedButton = Place(SceneUiWidgets.Button(9, "N", null, 120f, 32f), 0f, 0f);
            modal2.Add(nestedButton);
            modalCanvas.Root.Add(modal2);
            modalCanvas.InvalidateLayout();
            Assert.True(modalCanvas.OpenModal(8));
            Assert.Equal(8, modalCanvas.ModalNodeId);
            Assert.Equal(9, modalCanvas.FocusedNodeId);
            Assert.False(modalCanvas.Focus(6));
            List<SceneUiNode> nestedFocusables = modalCanvas.CollectFocusable();
            Assert.Single(nestedFocusables);
            Assert.Equal(9, nestedFocusables[0].Id);
            Assert.True(modalCanvas.CloseModal());
            Assert.Equal(4, modalCanvas.ModalNodeId);
            Assert.Equal(6, modalCanvas.FocusedNodeId);
            Assert.True(modalCanvas.CloseModal());
            Assert.Equal(0, modalCanvas.ModalNodeId);
            Assert.Equal(1, modalCanvas.FocusedNodeId);
            Assert.False(modalCanvas.CloseModal());
            Assert.Equal(0, aClicks);

            SceneUiCanvas fallbackCanvas = new SceneUiCanvas(new Vector2F(300f, 300f));
            SceneUiNode fallbackButton = Place(SceneUiWidgets.Button(1, "A", null, 120f, 32f), 10f, 10f);
            SceneUiNode fallbackModal = Place(new SceneUiNode(2, "Modal")
            {
                Interactable = true,
                SizeDelta = new Vector2F(150f, 150f),
                MinSize = new Vector2F(150f, 150f)
            }, 50f, 50f);
            SceneUiNode fallbackModalButton = Place(SceneUiWidgets.Button(3, "OK", null, 120f, 32f), 0f, 0f);
            fallbackModal.Add(fallbackModalButton);
            fallbackCanvas.Root.Add(fallbackButton);
            fallbackCanvas.Root.Add(fallbackModal);
            fallbackCanvas.Layout();
            Assert.True(fallbackCanvas.Focus(1));
            Assert.True(fallbackCanvas.OpenModal(2));
            Assert.Equal(3, fallbackCanvas.FocusedNodeId);
            fallbackButton.Visible = false;
            fallbackCanvas.InvalidateLayout();
            Assert.True(fallbackCanvas.CloseModal());
            Assert.Equal(0, fallbackCanvas.ModalNodeId);
            Assert.Equal(3, fallbackCanvas.FocusedNodeId); // hidden restore target falls back to first focusable

            SceneUiNode noFocusModal = Place(new SceneUiNode(4, "NoFocusModal")
            {
                Interactable = true,
                SizeDelta = new Vector2F(80f, 80f),
                MinSize = new Vector2F(80f, 80f)
            }, 200f, 200f);
            fallbackCanvas.Root.Add(noFocusModal);
            fallbackModalButton.Visible = false;
            fallbackCanvas.InvalidateLayout();
            Assert.True(fallbackCanvas.OpenModal(4));
            Assert.Equal(4, fallbackCanvas.ModalNodeId);
            Assert.Equal(0, fallbackCanvas.FocusedNodeId);
            Assert.True(fallbackCanvas.CloseModal());
            Assert.Equal(0, fallbackCanvas.ModalNodeId);
            Assert.Equal(0, fallbackCanvas.FocusedNodeId);

            SceneUiCanvas noPriorFocusCanvas = new SceneUiCanvas(new Vector2F(200f, 200f));
            SceneUiNode plainModal = Place(new SceneUiNode(1, "PlainModal")
            {
                Interactable = true,
                SizeDelta = new Vector2F(100f, 100f),
                MinSize = new Vector2F(100f, 100f)
            }, 50f, 50f);
            noPriorFocusCanvas.Root.Add(plainModal);
            noPriorFocusCanvas.Layout();
            Assert.True(noPriorFocusCanvas.OpenModal(1));
            Assert.Equal(0, noPriorFocusCanvas.FocusedNodeId);
            Assert.True(noPriorFocusCanvas.CloseModal());
            Assert.Equal(0, noPriorFocusCanvas.FocusedNodeId);

            SceneUiCanvas weirdModalCanvas = new SceneUiCanvas(new Vector2F(200f, 200f));
            SceneUiNode weirdFocus = Place(SceneUiWidgets.Button(1, "Focus", null, 80f, 30f), 10f, 10f);
            SceneUiNode nonInteractableModal = Place(new SceneUiNode(2, "WeirdModal")
            {
                Interactable = false,
                Focusable = true,
                SizeDelta = new Vector2F(80f, 80f),
                MinSize = new Vector2F(80f, 80f)
            }, 100f, 100f);
            weirdModalCanvas.Root.Add(weirdFocus);
            weirdModalCanvas.Root.Add(nonInteractableModal);
            weirdModalCanvas.Layout();
            Assert.True(weirdModalCanvas.Focus(1));
            Assert.True(weirdModalCanvas.OpenModal(2));
            Assert.Equal(2, weirdModalCanvas.ModalNodeId);
            Assert.Equal(1, weirdModalCanvas.FocusedNodeId);
            Assert.True(weirdModalCanvas.CloseModal());
            Assert.Equal(0, weirdModalCanvas.ModalNodeId);
            Assert.Equal(1, weirdModalCanvas.FocusedNodeId);
        }

        /// <summary>
        /// Tests that canvas focus edges explicit targets and modal restrictions
        /// </summary>
        [Fact]
        public void Canvas_FocusEdgesExplicitTargetsAndModalRestrictions()
        {
            SceneUiCanvas canvas = new SceneUiCanvas(new Vector2F(400f, 400f));
            Assert.False(canvas.FocusNext(SceneUiFocusDirection.Next));
            Assert.False(canvas.FocusDirectional(SceneUiFocusDirection.Right));
            Assert.False(canvas.Focus(0));
            Assert.False(canvas.Focus(999));

            int focusChanges = 0;
            int lastFrom = -1;
            int lastTo = -1;
            canvas.FocusChanged += (from, to) =>
            {
                focusChanges++;
                lastFrom = from;
                lastTo = to;
            };

            SceneUiNode a = Place(SceneUiWidgets.Button(1, "A", null, 50f, 30f), 10f, 10f);
            SceneUiNode b = Place(SceneUiWidgets.Button(2, "B", null, 50f, 30f), 200f, 10f);
            SceneUiNode c = Place(SceneUiWidgets.Button(3, "C", null, 50f, 30f), 10f, 100f);
            SceneUiNode hidden = Place(SceneUiWidgets.Button(4, "Hidden", null, 50f, 30f), 100f, 100f);
            hidden.Visible = false;
            SceneUiNode nonInteractable = Place(new SceneUiNode(5, "NonInteractable")
            {
                Focusable = true,
                Interactable = false,
                SizeDelta = new Vector2F(50f, 30f),
                MinSize = new Vector2F(50f, 30f)
            }, 150f, 100f);
            SceneUiNode nonFocusable = Place(new SceneUiNode(6, "NonFocusable")
            {
                Focusable = false,
                Interactable = true,
                SizeDelta = new Vector2F(50f, 30f),
                MinSize = new Vector2F(50f, 30f)
            }, 200f, 100f);
            canvas.Root.Add(a);
            canvas.Root.Add(b);
            canvas.Root.Add(c);
            canvas.Root.Add(hidden);
            canvas.Root.Add(nonInteractable);
            canvas.Root.Add(nonFocusable);
            canvas.Layout();

            Assert.True(canvas.Focus(1));
            Assert.Equal(1, focusChanges);
            Assert.Equal(0, lastFrom);
            Assert.Equal(1, lastTo);
            Assert.True(a.IsFocused);
            Assert.False(canvas.Focus(1));
            Assert.Equal(1, focusChanges);
            Assert.True(canvas.Focus(0));
            Assert.Equal(0, canvas.FocusedNodeId);
            Assert.False(a.IsFocused);
            Assert.Equal(2, focusChanges);
            Assert.Equal(1, lastFrom);
            Assert.Equal(0, lastTo);
            Assert.Equal("Focus", canvas.LastDispatch.EventName);
            Assert.Equal(0, canvas.LastDispatch.TargetId);
            Assert.False(canvas.Focus(0));
            Assert.False(canvas.Focus(4));
            Assert.False(canvas.Focus(5));
            Assert.False(canvas.Focus(6));
            Assert.False(canvas.Focus(999));
            Assert.Equal(2, focusChanges);

            Assert.True(canvas.Focus(1));
            Assert.True(canvas.FocusNext(SceneUiFocusDirection.Right));
            Assert.Equal(2, canvas.FocusedNodeId);
            Assert.True(canvas.FocusNext(SceneUiFocusDirection.Left));
            Assert.Equal(1, canvas.FocusedNodeId);
            Assert.True(canvas.FocusNext(SceneUiFocusDirection.Up));
            Assert.Equal(3, canvas.FocusedNodeId);
            Assert.True(canvas.FocusNext(SceneUiFocusDirection.Down));
            Assert.Equal(1, canvas.FocusedNodeId);
            Assert.True(canvas.FocusNext(SceneUiFocusDirection.Previous));
            Assert.Equal(3, canvas.FocusedNodeId);
            Assert.True(canvas.FocusNext(SceneUiFocusDirection.Next));
            Assert.Equal(1, canvas.FocusedNodeId);

            a.Visible = false;
            canvas.InvalidateLayout();
            Assert.True(canvas.FocusNext(SceneUiFocusDirection.Next));
            Assert.Equal(2, canvas.FocusedNodeId);
            Assert.True(canvas.FocusNext(SceneUiFocusDirection.Previous));
            Assert.Equal(3, canvas.FocusedNodeId);
            a.Visible = true;
            canvas.InvalidateLayout();
            canvas.Layout();

            Assert.True(canvas.Focus(0));
            Assert.True(canvas.FocusDirectional(SceneUiFocusDirection.Up));
            Assert.Equal(2, canvas.FocusedNodeId); // with no current node, root center is used as origin

            Assert.True(canvas.Focus(1));
            Assert.False(canvas.FocusDirectional(SceneUiFocusDirection.Left));
            Assert.Equal(1, canvas.FocusedNodeId);
            Assert.True(canvas.FocusDirectional(SceneUiFocusDirection.Down));
            Assert.Equal(3, canvas.FocusedNodeId);
            Assert.True(canvas.FocusDirectional(SceneUiFocusDirection.Up));
            Assert.Equal(1, canvas.FocusedNodeId);
            Assert.True(canvas.FocusDirectional(SceneUiFocusDirection.Next));
            Assert.Equal(3, canvas.FocusedNodeId);
            Assert.True(canvas.FocusDirectional(SceneUiFocusDirection.Right));
            Assert.Equal(2, canvas.FocusedNodeId);

            Assert.True(canvas.Focus(1));
            a.SetExplicitFocus(SceneUiFocusDirection.Right, 3);
            Assert.True(a.TryGetExplicitFocus(SceneUiFocusDirection.Right, out int explicitId));
            Assert.Equal(3, explicitId);
            Assert.True(canvas.FocusDirectional(SceneUiFocusDirection.Right));
            Assert.Equal(3, canvas.FocusedNodeId);

            Assert.True(canvas.Focus(1));
            a.SetExplicitFocus(SceneUiFocusDirection.Down, 999);
            Assert.False(canvas.FocusDirectional(SceneUiFocusDirection.Down));
            Assert.Equal(1, canvas.FocusedNodeId);
            a.SetExplicitFocus(SceneUiFocusDirection.Left, 4);
            Assert.False(canvas.FocusDirectional(SceneUiFocusDirection.Left));
            Assert.Equal(1, canvas.FocusedNodeId);
            a.SetExplicitFocus(SceneUiFocusDirection.Up, 1);
            Assert.False(canvas.FocusDirectional(SceneUiFocusDirection.Up));
            Assert.Equal(1, canvas.FocusedNodeId);

            SceneUiNode modal = Place(new SceneUiNode(10, "Modal")
            {
                Interactable = true,
                Focusable = true,
                SizeDelta = new Vector2F(100f, 100f),
                MinSize = new Vector2F(100f, 100f)
            }, 250f, 150f);
            SceneUiNode modalButton = Place(SceneUiWidgets.Button(11, "N", null, 120f, 32f), 10f, 10f);
            modal.Add(modalButton);
            canvas.Root.Add(modal);
            canvas.InvalidateLayout();
            canvas.Layout();
            Assert.Equal(1, canvas.FocusedNodeId);
            Assert.True(canvas.OpenModal(10));
            Assert.Equal(10, canvas.FocusedNodeId);
            List<SceneUiNode> focusables = canvas.CollectFocusable();
            Assert.Equal(2, focusables.Count);
            Assert.Contains(focusables, node => node.Id == 10);
            Assert.Contains(focusables, node => node.Id == 11);
            Assert.DoesNotContain(focusables, node => node.Id == 1);
            Assert.False(canvas.Focus(1));
            Assert.False(canvas.Focus(2));
            Assert.True(canvas.Focus(11));
            Assert.Equal(11, canvas.FocusedNodeId);
            Assert.True(canvas.Focus(10));
            Assert.Equal(10, canvas.FocusedNodeId);
            Assert.True(canvas.CloseModal());
            Assert.Equal(0, canvas.ModalNodeId);
            Assert.Equal(1, canvas.FocusedNodeId);
        }

        /// <summary>
        /// Tests that canvas text input backspace and disabled target edges
        /// </summary>
        [Fact]
        public void Canvas_TextInputBackspaceAndDisabledTargetEdges()
        {
            SceneUiCanvas canvas = new SceneUiCanvas(new Vector2F(400f, 300f));
            SceneUiDispatchResult noFocusType = canvas.TypeText("a");
            Assert.False(noFocusType.Handled);
            Assert.Equal(0, noFocusType.TargetId);
            Assert.Equal("TextInput", noFocusType.EventName);
            Assert.Same(noFocusType, canvas.LastDispatch);
            SceneUiDispatchResult noFocusBackspace = canvas.Backspace();
            Assert.False(noFocusBackspace.Handled);
            Assert.Equal(0, noFocusBackspace.TargetId);
            Assert.Equal("Backspace", noFocusBackspace.EventName);

            SceneUiNode button = Place(SceneUiWidgets.Button(1, "Button"), 10f, 10f);
            canvas.Root.Add(button);
            canvas.Layout();
            Assert.True(canvas.Focus(1));
            Assert.False(canvas.TypeText("a").Handled);
            Assert.Equal(0, canvas.TypeText("a").TargetId);
            Assert.False(canvas.Backspace().Handled);
            Assert.Equal(0, canvas.Backspace().TargetId);

            int inputChanges = 0;
            string lastText = null;
            SceneUiNode input = Place(SceneUiWidgets.TextInput(2, "hi", (node, text) =>
            {
                inputChanges++;
                lastText = text;
            }, 200f, 30f, 5), 10f, 60f);
            canvas.Root.Add(input);
            canvas.Layout();
            Assert.True(canvas.Focus(2));
            SceneUiDispatchResult nullType = canvas.TypeText(null);
            Assert.False(nullType.Handled);
            Assert.Equal(0, nullType.TargetId);
            Assert.False(canvas.TypeText(string.Empty).Handled);
            Assert.Equal("hi", input.Text);
            Assert.Equal(0, inputChanges);

            SceneUiDispatchResult appendResult = canvas.TypeText("abc");
            Assert.True(appendResult.Handled);
            Assert.Equal(2, appendResult.TargetId);
            Assert.Equal("hiabc", input.Text);
            Assert.Equal(1, inputChanges);
            Assert.Equal("hiabc", lastText);
            SceneUiDispatchResult truncatedType = canvas.TypeText("XYZ");
            Assert.True(truncatedType.Handled);
            Assert.Equal(2, truncatedType.TargetId);
            Assert.Equal("hiabc", input.Text);
            Assert.Equal(1, inputChanges);

            SceneUiDispatchResult backspaceResult = canvas.Backspace();
            Assert.True(backspaceResult.Handled);
            Assert.Equal(2, backspaceResult.TargetId);
            Assert.Equal("hiab", input.Text);
            Assert.Equal(2, inputChanges);
            Assert.Equal("hiab", lastText);

            input.Text = "\U0001F600";
            Assert.True(canvas.Backspace().Handled);
            Assert.Equal(string.Empty, input.Text);
            Assert.Equal(3, inputChanges);
            Assert.Equal(string.Empty, lastText);
            Assert.True(canvas.Backspace().Handled);
            Assert.Equal(2, canvas.LastDispatch.TargetId);
            Assert.Equal(3, inputChanges);

            input.Text = null;
            Assert.True(canvas.TypeText("z").Handled);
            Assert.Equal("z", input.Text);
            Assert.Equal(4, inputChanges);
            Assert.Equal("z", lastText);

            SceneUiNode wrapper = Place(new SceneUiNode(10, "Wrapper")
            {
                SizeDelta = new Vector2F(100f, 60f),
                MinSize = new Vector2F(100f, 60f)
            }, 200f, 10f);
            canvas.Root.Add(wrapper);
            int wrappedChanges = 0;
            SceneUiNode wrappedInput = Place(SceneUiWidgets.TextInput(3, "ok", (node, text) => wrappedChanges++), 0f, 0f);
            wrapper.Add(wrappedInput);
            canvas.Layout();
            wrapper.Visible = false;
            canvas.InvalidateLayout();
            canvas.Layout();
            Assert.True(canvas.Focus(3));
            SceneUiDispatchResult hiddenType = canvas.TypeText("x");
            Assert.False(hiddenType.Handled);
            Assert.Equal(0, hiddenType.TargetId);
            Assert.False(canvas.Backspace().Handled);
            Assert.Equal(0, canvas.LastDispatch.TargetId);
            Assert.Equal("ok", wrappedInput.Text);
            Assert.Equal(0, wrappedChanges);
            wrapper.Visible = true;
            canvas.InvalidateLayout();
            canvas.Layout();
            Assert.True(canvas.TypeText("!").Handled);
            Assert.Equal("ok!", wrappedInput.Text);
            Assert.Equal(1, wrappedChanges);
            wrappedInput.Interactable = false;
            Assert.False(canvas.TypeText("x").Handled);
            Assert.False(canvas.Backspace().Handled);
            Assert.Equal("ok!", wrappedInput.Text);

            SceneUiNode zeroMax = Place(new SceneUiNode(4, "ZeroMax")
            {
                Widget = SceneUiWidgetKind.TextInput,
                Interactable = true,
                Focusable = true,
                MaxTextLength = 0,
                SizeDelta = new Vector2F(100f, 30f),
                MinSize = new Vector2F(100f, 30f)
            }, 10f, 150f);
            int zeroMaxChanges = 0;
            zeroMax.TextChanged = (node, text) => zeroMaxChanges++;
            canvas.Root.Add(zeroMax);
            canvas.Layout();
            Assert.True(canvas.Focus(4));
            SceneUiDispatchResult zeroType = canvas.TypeText("abc");
            Assert.True(zeroType.Handled);
            Assert.Equal(4, zeroType.TargetId);
            Assert.Equal(string.Empty, zeroMax.Text);
            Assert.Equal(0, zeroMaxChanges);
            SceneUiDispatchResult zeroBackspace = canvas.Backspace();
            Assert.True(zeroBackspace.Handled);
            Assert.Equal(4, zeroBackspace.TargetId);
            Assert.Equal(0, zeroMaxChanges);
        }

        /// <summary>
        /// Tests that widgets factory null and clamped argument edges
        /// </summary>
        [Fact]
        public void Widgets_FactoryNullAndClampedArgumentEdges()
        {
            SceneUiNode label = SceneUiWidgets.Label(1, null, 50f, 20f);
            Assert.Equal("Label", label.Name);
            Assert.Equal(string.Empty, label.Text);
            Assert.Equal(SceneUiWidgetKind.Label, label.Widget);
            Assert.False(label.Interactable);
            Assert.False(label.Focusable);
            Assert.Equal(new Vector2F(50f, 20f), label.SizeDelta);
            Assert.Equal(new Vector2F(50f, 20f), label.MinSize);

            SceneUiNode button = SceneUiWidgets.Button(2, null);
            Assert.Equal("Button", button.Name);
            Assert.Equal(string.Empty, button.Text);
            Assert.True(button.Interactable);
            Assert.True(button.Focusable);
            Assert.Null(button.Clicked);

            SceneUiNode toggle = SceneUiWidgets.Toggle(3, null, true);
            Assert.Equal("Toggle", toggle.Name);
            Assert.Equal(string.Empty, toggle.Text);
            Assert.True(toggle.IsChecked);
            Assert.Equal(SceneUiWidgetKind.Toggle, toggle.Widget);

            SceneUiNode slider = SceneUiWidgets.Slider(4, 10f, 5f, 100f, -2f);
            Assert.Equal(11f, slider.MaxValue, 3);
            Assert.Equal(11f, slider.Value, 3);
            Assert.Equal(0f, slider.Step, 3);
            Assert.Equal(1f, slider.NormalizedValue, 3);
            SceneUiNode flatSlider = SceneUiWidgets.Slider(5, 0f, 0f, 0f, 0f);
            Assert.Equal(1f, flatSlider.MaxValue, 3);
            Assert.Equal(0f, flatSlider.Value, 3);
            Assert.Equal(0f, flatSlider.NormalizedValue, 3);

            SceneUiNode progress = SceneUiWidgets.ProgressBar(6, 5f, 5f, 99f);
            Assert.Equal(6f, progress.MaxValue, 3);
            Assert.Equal(6f, progress.Value, 3);
            Assert.Equal(1f, progress.NormalizedValue, 3);
            Assert.False(progress.Interactable);
            Assert.False(progress.Focusable);
            SceneUiNode progressLow = SceneUiWidgets.ProgressBar(7, 0f, 10f, -5f);
            Assert.Equal(0f, progressLow.Value, 3);
            Assert.Equal(0f, progressLow.NormalizedValue, 3);

            SceneUiNode textNull = SceneUiWidgets.TextInput(8, null);
            Assert.Equal(string.Empty, textNull.Text);
            Assert.Equal(64, textNull.MaxTextLength);
            SceneUiNode textTruncated = SceneUiWidgets.TextInput(9, "abcdef", null, 220f, 30f, 3);
            Assert.Equal("abc", textTruncated.Text);
            Assert.Equal(3, textTruncated.MaxTextLength);
            SceneUiNode textZeroMax = SceneUiWidgets.TextInput(10, "abc", null, 220f, 30f, 0);
            Assert.Equal(string.Empty, textZeroMax.Text);
            Assert.Equal(1, textZeroMax.MaxTextLength);

            int nullDropdownChanges = 0;
            SceneUiNode nullDropdown = SceneUiWidgets.Dropdown(11, null, 5, (node, index) => nullDropdownChanges++);
            Assert.Empty(nullDropdown.Options);
            Assert.Equal(0, nullDropdown.SelectedIndex);
            Assert.Equal(string.Empty, nullDropdown.Text);
            Assert.Equal(0, nullDropdownChanges);
            SceneUiNode sparseDropdown = SceneUiWidgets.Dropdown(12,
                new List<string> {null, "Low", null, "High"}, -5);
            Assert.Equal(2, sparseDropdown.Options.Count);
            Assert.Equal("Low", sparseDropdown.Options[0]);
            Assert.Equal("High", sparseDropdown.Options[1]);
            Assert.Equal(0, sparseDropdown.SelectedIndex);
            Assert.Equal("Low", sparseDropdown.Text);
            SceneUiNode highDropdown = SceneUiWidgets.Dropdown(13, new List<string> {"A", "B"}, 99);
            Assert.Equal(1, highDropdown.SelectedIndex);
            Assert.Equal("B", highDropdown.Text);

            SceneUiNode scroll = SceneUiWidgets.ScrollView(14);
            Assert.Equal(SceneUiWidgetKind.ScrollView, scroll.Widget);
            Assert.True(scroll.Interactable);
            Assert.True(scroll.Focusable);
            Assert.True(scroll.ClipChildren);
            Assert.Equal(SceneUiLayoutMode.Vertical, scroll.LayoutMode);
            Assert.Equal(4f, scroll.Spacing, 3);
            Assert.Equal(4f, scroll.Padding, 3);
            Assert.Equal(new Vector2F(240f, 180f), scroll.SizeDelta);
            Assert.Equal(new Vector2F(240f, 180f), scroll.MinSize);

            SceneUiNode customContainer = SceneUiWidgets.Container(15, SceneUiLayoutMode.Grid, 100f, 50f, 3f, 2f, true);
            Assert.Equal(SceneUiLayoutMode.Grid, customContainer.LayoutMode);
            Assert.Equal(3f, customContainer.Spacing, 3);
            Assert.Equal(2f, customContainer.Padding, 3);
            Assert.True(customContainer.RightToLeft);
            Assert.Equal(new Vector2F(100f, 50f), customContainer.SizeDelta);
            SceneUiNode defaultContainer = SceneUiWidgets.Container(16);
            Assert.Equal(SceneUiLayoutMode.Vertical, defaultContainer.LayoutMode);
            Assert.Equal(6f, defaultContainer.Spacing, 3);
            Assert.Equal(6f, defaultContainer.Padding, 3);
            Assert.False(defaultContainer.RightToLeft);
            Assert.Equal(new Vector2F(240f, 180f), defaultContainer.SizeDelta);
        }

        /// <summary>
        /// Tests that world canvas invalid sizes flip offsets and pointer routing
        /// </summary>
        [Fact]
        public void WorldCanvas_InvalidSizesFlipOffsetsAndPointerRouting()
        {
            SceneUiWorldCanvas invalidZero = new SceneUiWorldCanvas(new Vector2F(0f, 50f), 0f);
            Assert.Equal(new Vector2F(200f, 100f), invalidZero.WorldSize);
            Assert.Equal(1f, invalidZero.PixelsPerUnit, 3);
            Assert.Equal(new Vector2F(200f, 100f), invalidZero.Canvas.CanvasSize);
            Assert.Equal(0, invalidZero.HostObjectId);

            SceneUiWorldCanvas invalidNegative = new SceneUiWorldCanvas(new Vector2F(-10f, float.NaN), -4f);
            Assert.Equal(new Vector2F(200f, 100f), invalidNegative.WorldSize);
            Assert.Equal(1f, invalidNegative.PixelsPerUnit, 3);
            SceneUiWorldCanvas invalidPixels = new SceneUiWorldCanvas(new Vector2F(50f, 0f), 0.000001f);
            Assert.Equal(new Vector2F(200f, 100f), invalidPixels.WorldSize);
            Assert.Equal(1f, invalidPixels.PixelsPerUnit, 3);

            SceneUiWorldCanvas resizable = new SceneUiWorldCanvas(new Vector2F(100f, 50f), 2f);
            resizable.HostObjectId = 7;
            Assert.Equal(7, resizable.HostObjectId);
            Assert.Equal(new Vector2F(200f, 100f), resizable.Canvas.CanvasSize);
            resizable.SetWorldSize(new Vector2F(0f, 20f));
            resizable.SetWorldSize(new Vector2F(-5f, 20f));
            resizable.SetWorldSize(new Vector2F(float.NaN, 20f));
            Assert.Equal(new Vector2F(100f, 50f), resizable.WorldSize);
            Assert.Equal(new Vector2F(200f, 100f), resizable.Canvas.CanvasSize);
            resizable.SetWorldSize(new Vector2F(50f, 25f));
            Assert.Equal(new Vector2F(50f, 25f), resizable.WorldSize);
            Assert.Equal(new Vector2F(100f, 50f), resizable.Canvas.CanvasSize);
            resizable.PixelsPerUnit = 3f;
            resizable.SetWorldSize(new Vector2F(20f, 10f));
            Assert.Equal(new Vector2F(60f, 30f), resizable.Canvas.CanvasSize);
            Assert.Equal(new Vector2F(20f, 10f), resizable.WorldSize);

            SceneUiWorldCanvas mapping = new SceneUiWorldCanvas(new Vector2F(100f, 50f), 2f);
            mapping.WorldOffset = new Vector2F(5f, -5f);
            Vector2F host = new Vector2F(10f, 20f);
            Bounds2D worldBounds = mapping.GetWorldBounds(host);
            Assert.Equal(new Vector2F(15f, 15f), worldBounds.Min);
            Assert.Equal(new Vector2F(115f, 65f), worldBounds.Max);
            Assert.Equal(new Vector2F(100f, 50f), worldBounds.Size);
            Assert.Equal(new Vector2F(20f, 20f), mapping.WorldToCanvas(new Vector2F(25f, 25f), host));
            Assert.Equal(new Vector2F(25f, 25f), mapping.CanvasToWorld(new Vector2F(20f, 20f), host));

            mapping.FlipX = true;
            Assert.Equal(new Vector2F(180f, 20f), mapping.WorldToCanvas(new Vector2F(25f, 25f), host));
            Assert.Equal(new Vector2F(25f, 25f), mapping.CanvasToWorld(new Vector2F(180f, 20f), host));
            mapping.FlipY = true;
            Assert.Equal(new Vector2F(180f, 80f), mapping.WorldToCanvas(new Vector2F(25f, 25f), host));
            Assert.Equal(new Vector2F(25f, 25f), mapping.CanvasToWorld(new Vector2F(180f, 80f), host));
            Assert.Equal(worldBounds.Max, mapping.CanvasToWorld(new Vector2F(0f, 0f), host));

            SceneUiWorldCanvas pointerCanvas = new SceneUiWorldCanvas(new Vector2F(200f, 100f), 2f);
            pointerCanvas.WorldOffset = new Vector2F(10f, 5f);
            Vector2F pointerHost = new Vector2F(100f, 50f);
            int clicks = 0;
            int lastButton = -1;
            Vector2F lastPosition = default;
            SceneUiNode button = Place(SceneUiWidgets.Button(1, "World", (node, evt) =>
            {
                clicks++;
                lastButton = evt.Button;
                lastPosition = evt.Position;
            }, 100f, 40f), 20f, 10f);
            pointerCanvas.Canvas.Root.Add(button);
            pointerCanvas.Canvas.Layout();
            Vector2F worldCenter = pointerCanvas.CanvasToWorld(button.Bounds.Center, pointerHost);

            SceneUiDispatchResult move = pointerCanvas.PointerMove(worldCenter, pointerHost, 2);
            Assert.True(move.Handled);
            Assert.Equal(1, move.TargetId);
            Assert.Equal("PointerMove", move.EventName);
            Assert.True(button.IsHovered);
            Vector2F outsideWorld = pointerCanvas.CanvasToWorld(new Vector2F(350f, 150f), pointerHost);
            SceneUiDispatchResult moveOutside = pointerCanvas.PointerMove(outsideWorld, pointerHost);
            Assert.False(moveOutside.Handled);
            Assert.Equal(0, moveOutside.TargetId);
            Assert.False(button.IsHovered);

            Assert.True(pointerCanvas.PointerDown(worldCenter, pointerHost, 2).Handled);
            Assert.Equal(1, pointerCanvas.Canvas.FocusedNodeId);
            SceneUiDispatchResult click = pointerCanvas.PointerUp(worldCenter, pointerHost, 2);
            Assert.True(click.Handled);
            Assert.Equal("Click", click.EventName);
            Assert.Equal(1, clicks);
            Assert.Equal(2, lastButton);
            Assert.InRange(lastPosition.X, button.Bounds.Center.X - 0.01f, button.Bounds.Center.X + 0.01f);
            Assert.InRange(lastPosition.Y, button.Bounds.Center.Y - 0.01f, button.Bounds.Center.Y + 0.01f);

            pointerCanvas.FlipX = true;
            pointerCanvas.FlipY = true;
            Vector2F flippedCenter = pointerCanvas.CanvasToWorld(button.Bounds.Center, pointerHost);
            SceneUiDispatchResult flippedMove = pointerCanvas.PointerMove(flippedCenter, pointerHost);
            Assert.True(flippedMove.Handled);
            Assert.Equal(1, flippedMove.TargetId);
            Assert.True(button.IsHovered);
            Assert.True(pointerCanvas.PointerDown(flippedCenter, pointerHost).Handled);
            SceneUiDispatchResult flippedClick = pointerCanvas.PointerUp(flippedCenter, pointerHost);
            Assert.Equal("Click", flippedClick.EventName);
            Assert.Equal(2, clicks);
            Assert.Equal(0, lastButton);
            Assert.InRange(lastPosition.X, button.Bounds.Center.X - 0.01f, button.Bounds.Center.X + 0.01f);
            Assert.InRange(lastPosition.Y, button.Bounds.Center.Y - 0.01f, button.Bounds.Center.Y + 0.01f);

            SceneUiWorldCanvas wheelCanvas = new SceneUiWorldCanvas(new Vector2F(200f, 100f), 2f);
            Vector2F wheelHost = new Vector2F(0f, 0f);
            SceneUiNode scroll = Place(SceneUiWidgets.ScrollView(20, 100f, 60f), 10f, 10f);
            wheelCanvas.Canvas.Root.Add(scroll);
            scroll.Add(SceneUiWidgets.Button(21, "One", null, 80f, 30f));
            scroll.Add(SceneUiWidgets.Button(22, "Two", null, 80f, 30f));
            scroll.Add(SceneUiWidgets.Button(23, "Three", null, 80f, 30f));
            wheelCanvas.Canvas.Layout();
            Assert.Equal(46f, scroll.ScrollMax, 3);

            SceneUiDispatchResult wheel = wheelCanvas.PointerWheel(
                wheelCanvas.CanvasToWorld(new Vector2F(12f, 50f), wheelHost), wheelHost, 1f);
            Assert.True(wheel.Handled);
            Assert.Equal(20, wheel.TargetId);
            Assert.Equal("Scroll", wheel.EventName);
            Assert.Equal(32f, scroll.ScrollOffset, 3);

            wheelCanvas.FlipX = true;
            SceneUiDispatchResult flippedWheel = wheelCanvas.PointerWheel(
                wheelCanvas.CanvasToWorld(new Vector2F(12f, 50f), wheelHost), wheelHost, -1f);
            Assert.True(flippedWheel.Handled);
            Assert.Equal(20, flippedWheel.TargetId);
            Assert.Equal(0f, scroll.ScrollOffset, 3);

            SceneUiDispatchResult outsideWheel = wheelCanvas.PointerWheel(
                wheelCanvas.CanvasToWorld(new Vector2F(350f, 180f), wheelHost), wheelHost, 1f);
            Assert.False(outsideWheel.Handled);
            Assert.Equal(0, outsideWheel.TargetId);
            Assert.Equal(0f, scroll.ScrollOffset, 3);
        }

        /// <summary>
        /// Tests that text layout empty whitespace newlines metrics and glyphs
        /// </summary>
        [Fact]
        public void TextLayout_EmptyWhitespaceNewlinesMetricsAndGlyphs()
        {
            SceneTextLayoutResult nullResult = SceneTextLayout.Layout(null, 10f);
            Assert.Single(nullResult.Lines);
            Assert.Equal(string.Empty, nullResult.Lines[0]);
            Assert.Equal(0f, nullResult.Width, 3);
            Assert.Equal(12f, nullResult.Height, 3);
            Assert.False(nullResult.Truncated);
            Assert.Equal(0, nullResult.GlyphCount);
            Assert.Equal(0, nullResult.FallbackGlyphCount);

            SceneTextLayoutResult emptyWrapped = SceneTextLayout.Layout(string.Empty, 10f, 100f);
            Assert.Single(emptyWrapped.Lines);
            Assert.Equal(string.Empty, emptyWrapped.Lines[0]);
            Assert.Equal(12f, emptyWrapped.Height, 3);

            SceneTextLayoutResult whitespaceUnwrapped = SceneTextLayout.Layout("   ", 10f);
            Assert.Single(whitespaceUnwrapped.Lines);
            Assert.Equal("   ", whitespaceUnwrapped.Lines[0]);
            Assert.Equal(16.8f, whitespaceUnwrapped.Width, 2);
            Assert.Equal(3, whitespaceUnwrapped.GlyphCount);
            Assert.Equal(0, whitespaceUnwrapped.FallbackGlyphCount);

            SceneTextLayoutResult whitespaceWrapped = SceneTextLayout.Layout("   ", 10f, 100f);
            Assert.Empty(whitespaceWrapped.Lines);
            Assert.Equal(0f, whitespaceWrapped.Width, 3);
            Assert.Equal(0f, whitespaceWrapped.Height, 3);
            Assert.Equal(3, whitespaceWrapped.GlyphCount);

            SceneTextLayoutResult lineBreaks = SceneTextLayout.Layout("a\r\nb\rc\nd", 10f);
            Assert.Equal(4, lineBreaks.Lines.Count);
            Assert.Equal("a", lineBreaks.Lines[0]);
            Assert.Equal("b", lineBreaks.Lines[1]);
            Assert.Equal("c", lineBreaks.Lines[2]);
            Assert.Equal("d", lineBreaks.Lines[3]);
            SceneTextLayoutResult blankLines = SceneTextLayout.Layout("\n\n", 10f);
            Assert.Equal(3, blankLines.Lines.Count);
            Assert.All(blankLines.Lines, line => Assert.Equal(string.Empty, line));

            SceneTextLayoutResult noWrap = SceneTextLayout.Layout("one two three", 10f, 10f,
                maxLines: 0, SceneTextAlign.Center, wrap: false);
            Assert.Single(noWrap.Lines);
            Assert.Equal("one two three", noWrap.Lines[0]);
            Assert.True(noWrap.Width > 10f);

            SceneTextLayoutResult clampedFont = SceneTextLayout.Layout("abc", 0f, 0f, 0,
                SceneTextAlign.Left, true, -1f);
            Assert.Equal(1.2f, clampedFont.Height, 3);
            Assert.Equal(1.68f, clampedFont.Width, 3); // font clamps to 1 and invalid factor falls back to 0.56
            Assert.Equal(0f, SceneTextLayout.MeasureWidth(null, 10f), 3);
            Assert.Equal(0f, SceneTextLayout.MeasureWidth(string.Empty, -5f), 3);
            Assert.Equal(1.68f, SceneTextLayout.MeasureWidth("abc", 0f, -2f), 3);
            Assert.Equal(16.8f, SceneTextLayout.MeasureWidth("A\U0001F600B", 10f), 3);
            Assert.Equal(5.6f, SceneTextLayout.MeasureWidth("\uDE00A", 10f), 3);
            Assert.Equal(11.2f, SceneTextLayout.MeasureWidth("\uD83DA", 10f), 3);

            SceneTextLayoutResult mixedGlyphs = SceneTextLayout.Layout("A\u0001\u03A9\u2026\U0001F600", 10f);
            Assert.Equal(4, mixedGlyphs.GlyphCount);
            Assert.Equal(2, mixedGlyphs.FallbackGlyphCount);
            SceneTextLayoutResult loneLow = SceneTextLayout.Layout("\uDE00A", 10f);
            Assert.Equal(1, loneLow.GlyphCount);
            Assert.Equal(0, loneLow.FallbackGlyphCount);
            SceneTextLayoutResult loneHigh = SceneTextLayout.Layout("\uD83DA", 10f);
            Assert.Equal(2, loneHigh.GlyphCount);
            Assert.Equal(1, loneHigh.FallbackGlyphCount);

            Assert.Equal(-15f, SceneTextLayout.GetAlignOffset(SceneTextAlign.Center, 50f, 80f), 3);
            Assert.Equal(-30f, SceneTextLayout.GetAlignOffset(SceneTextAlign.Right, 50f, 80f), 3);
            Assert.Equal(0f, SceneTextLayout.GetAlignOffset((SceneTextAlign) 99, 100f, 40f), 3);
        }

        /// <summary>
        /// Tests that text layout long words ellipsis and truncation edges
        /// </summary>
        [Fact]
        public void TextLayout_LongWordsEllipsisAndTruncationEdges()
        {
            SceneTextLayoutResult hardBreak = SceneTextLayout.Layout("abcdefghij", 10f, 12f);
            Assert.Equal(new[] {"ab", "cd", "ef", "gh", "ij"}, hardBreak.Lines);
            Assert.Equal(60f, hardBreak.Height, 3);
            Assert.True(hardBreak.Width <= 12.01f);
            Assert.False(hardBreak.Truncated);
            Assert.Equal(10, hardBreak.GlyphCount);

            SceneTextLayoutResult wordThenHardBreak = SceneTextLayout.Layout("ab cdefghij", 10f, 12f);
            Assert.Equal(new[] {"ab", "cd", "ef", "gh", "ij"}, wordThenHardBreak.Lines);
            Assert.Equal("abcdefghij", string.Concat(wordThenHardBreak.Lines));

            SceneTextLayoutResult surrogateBreak = SceneTextLayout.Layout("a\U0001F600b", 10f, 11.5f);
            Assert.Equal(2, surrogateBreak.Lines.Count);
            Assert.Equal("a\U0001F600", surrogateBreak.Lines[0]);
            Assert.Equal("b", surrogateBreak.Lines[1]);

            SceneTextLayoutResult oversizedGlyphs = SceneTextLayout.Layout("abc", 10f, 2f);
            Assert.Equal(new[] {"a", "b", "c"}, oversizedGlyphs.Lines);

            SceneTextLayoutResult narrowEllipsis = SceneTextLayout.Layout("abcdef", 10f, 2f, 1);
            Assert.True(narrowEllipsis.Truncated);
            Assert.Single(narrowEllipsis.Lines);
            Assert.Equal("...", narrowEllipsis.Lines[0]);

            SceneTextLayoutResult noWidthTruncated = SceneTextLayout.Layout("a\nb\nc", 10f, 0f, 2);
            Assert.True(noWidthTruncated.Truncated);
            Assert.Equal(new[] {"a", "b..."}, noWidthTruncated.Lines);
            Assert.Equal(24f, noWidthTruncated.Height, 3);
            Assert.Equal(22.4f, noWidthTruncated.Width, 2);

            SceneTextLayoutResult fittingEllipsis = SceneTextLayout.Layout("word word word", 10f, 40f, 1);
            Assert.True(fittingEllipsis.Truncated);
            Assert.Single(fittingEllipsis.Lines);
            Assert.Equal("word...", fittingEllipsis.Lines[0]);
            Assert.True(fittingEllipsis.Width <= 40.01f);

            SceneTextLayoutResult negativeMaxLines = SceneTextLayout.Layout("a\nb\nc", 10f, 0f, -2);
            Assert.False(negativeMaxLines.Truncated);
            Assert.Equal(3, negativeMaxLines.Lines.Count);

            Assert.Equal(string.Empty, SceneTextLayout.TruncateWithEllipsis(null, 10f, -1f));
            Assert.Equal("abc", SceneTextLayout.TruncateWithEllipsis("abc", 10f, -1f));
            Assert.Equal("abc", SceneTextLayout.TruncateWithEllipsis("abc", 10f, 100f));
            Assert.Equal("...", SceneTextLayout.TruncateWithEllipsis("abcdef", 10f, 15f));
            Assert.Equal("abcd...", SceneTextLayout.TruncateWithEllipsis("abcdefghij", 10f, 40f));
            Assert.Equal("a\U0001F600...", SceneTextLayout.TruncateWithEllipsis("a\U0001F600bcdefgh", 10f, 28.5f));
            Assert.Equal(string.Empty, SceneTextLayout.TruncateWithEllipsis(string.Empty, 10f, 10f));
        }

        /// <summary>
        /// Tests that software renderer errors empty scenes and normalized options
        /// </summary>
        [Fact]
        public void SoftwareRenderer_ErrorsEmptyScenesAndNormalizedOptions()
        {
            SceneDocument scene = BlackScene(10f);
            SceneView view = DefaultView(10f);
            SoftwareFramebuffer buffer = new SoftwareFramebuffer(4, 4);
            Assert.Throws<ArgumentNullException>(() => SoftwareSceneRenderer.RenderInto(null, scene, view));
            Assert.Throws<ArgumentNullException>(() => SoftwareSceneRenderer.RenderInto(buffer, null, view));
            Assert.Throws<ArgumentNullException>(() => SoftwareSceneRenderer.RenderInto(buffer, scene, null));
            Assert.Throws<ArgumentNullException>(() => SoftwareSceneRenderer.Render(null, view, 4, 4));
            Assert.Throws<ArgumentNullException>(() => SoftwareSceneRenderer.Render(scene, null, 4, 4));
            Assert.Throws<ArgumentOutOfRangeException>(() => SoftwareSceneRenderer.Render(scene, view, 0, 4));
            Assert.Throws<ArgumentOutOfRangeException>(() => SoftwareSceneRenderer.Render(scene, view, 4, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => SoftwareSceneRenderer.Render(scene, view,
                SoftwareFramebuffer.MaxDimension + 1, 1));

            SceneDocument zeroWorld = new SceneDocument
            {
                WorldSize = new Vector2F(0f, 0f),
                BackgroundColor = new Vector4F(1f, 0f, 0f, 1f)
            };
            SceneView zeroView = new SceneView
            {
                Origin = new Vector2F(0f, 0f),
                Size = new Vector2F(8f, 8f),
                Center = new Vector2F(0f, 0f),
                Zoom = 1f
            };
            SoftwareFramebuffer zeroBuffer = SoftwareSceneRenderer.Render(zeroWorld, zeroView, 8, 8);
            Assert.Equal(new Rgba32(14, 15, 18, 255), zeroBuffer.GetPixel(0, 0));
            Assert.Equal(0, SoftwareSceneRenderer.LastObjectsDrawn);
            Assert.Equal(0, SoftwareSceneRenderer.LastCulledObjects);
            Assert.Equal(0, SoftwareSceneRenderer.LastSpritesDrawn);

            SceneDocument worldScene = new SceneDocument
            {
                WorldSize = new Vector2F(20f, 20f),
                BackgroundColor = new Vector4F(1f, 0f, 0f, 1f)
            };
            SceneView worldView = new SceneView
            {
                Origin = new Vector2F(0f, 0f),
                Size = new Vector2F(20f, 20f),
                Center = new Vector2F(10f, 10f),
                Zoom = 1f
            };
            SoftwareFramebuffer worldBuffer = SoftwareSceneRenderer.Render(worldScene, worldView, 20, 20);
            Assert.Equal(new Rgba32(255, 0, 0, 255), worldBuffer.GetPixel(10, 10));
            Assert.Equal(0, SoftwareSceneRenderer.LastObjectsDrawn);
            Assert.Equal(0, SoftwareSceneRenderer.LastCulledObjects);
            Assert.Equal(0, SoftwareSceneRenderer.LastSpritesDrawn);

            SceneDocument objectScene = BlackScene(10f);
            objectScene.Objects.Add(new SceneObject
            {
                Id = 1,
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(5f, 5f),
                Size = new Vector2F(2f, 2f),
                Color = new Vector4F(1f, 1f, 1f, 1f)
            });
            GraphicsRenderOptions invalidOptions = new GraphicsRenderOptions
            {
                AntiAliasing = (GraphicsAntiAliasing) 99,
                Brightness = float.NaN,
                Contrast = float.PositiveInfinity,
                Saturation = float.NaN,
                Gamma = float.NegativeInfinity,
                Vignette = float.NaN,
                CullMarginPixels = -50,
                FrustumCulling = true
            };
            SoftwareFramebuffer normalized = SoftwareSceneRenderer.Render(objectScene, view, 10, 10, null, invalidOptions);
            Assert.Equal(1, SoftwareSceneRenderer.LastAntiAliasingFactor);
            Assert.Equal(1, SoftwareSceneRenderer.LastObjectsDrawn);
            Assert.Equal(0, SoftwareSceneRenderer.LastCulledObjects);
            Assert.Equal(new Rgba32(255, 255, 255, 255), normalized.GetPixel(5, 5));
        }

        /// <summary>
        /// Tests that software renderer all shapes inactive rotation scale and text
        /// </summary>
        [Fact]
        public void SoftwareRenderer_AllShapesInactiveRotationScaleAndText()
        {
            SceneDocument circleScene = BlackScene(100f);
            circleScene.Objects.Add(new SceneObject
            {
                Id = 1,
                Shape = SceneShapeKind.Circle,
                Position = new Vector2F(50f, 50f),
                Size = new Vector2F(20f, 10f),
                Color = new Vector4F(1f, 0f, 0f, 1f)
            });
            SoftwareFramebuffer circleBuffer = SoftwareSceneRenderer.Render(circleScene, DefaultView(100f), 100, 100);
            Assert.Equal(new Rgba32(255, 0, 0, 255), circleBuffer.GetPixel(50, 50));
            Assert.Equal(new Rgba32(255, 0, 0, 255), circleBuffer.GetPixel(54, 50));
            Assert.Equal(new Rgba32(0, 0, 0, 255), circleBuffer.GetPixel(55, 50));
            Assert.Equal(1, SoftwareSceneRenderer.LastObjectsDrawn);
            Assert.Equal(0, SoftwareSceneRenderer.LastCulledObjects);
            Assert.Equal(0, SoftwareSceneRenderer.LastSpritesDrawn);

            SceneDocument lineScene = BlackScene(100f);
            SceneObject line = new SceneObject
            {
                Id = 1,
                Shape = SceneShapeKind.Line,
                Position = new Vector2F(50f, 50f),
                Size = new Vector2F(20f, 4f),
                LineThickness = 4f,
                Rotation = 90f,
                TexturePath = "ignored.png",
                Color = new Vector4F(1f, 0f, 0f, 1f)
            };
            lineScene.Objects.Add(line);
            GraphicsRenderOptions pixelPerfect = new GraphicsRenderOptions { PixelPerfect = true };
            SoftwareFramebuffer lineBuffer = SoftwareSceneRenderer.Render(lineScene, DefaultView(100f), 100, 100, null, pixelPerfect);
            Assert.Equal(new Rgba32(255, 0, 0, 255), lineBuffer.GetPixel(50, 50));
            Assert.Equal(new Rgba32(0, 0, 0, 255), lineBuffer.GetPixel(40, 50));
            Assert.Equal(1, SoftwareSceneRenderer.LastObjectsDrawn);
            Assert.Equal(0, SoftwareSceneRenderer.LastSpritesDrawn);
            line.LineThickness = 0f;
            line.Position = new Vector2F(50.5f, 50.5f);
            SoftwareFramebuffer thinLineBuffer = SoftwareSceneRenderer.Render(lineScene, DefaultView(100f), 100, 100, null,
                new GraphicsRenderOptions { PixelPerfect = false });
            Assert.Equal(new Rgba32(255, 0, 0, 255), thinLineBuffer.GetPixel(50, 50));
            Assert.Equal(1, SoftwareSceneRenderer.LastObjectsDrawn);

            SceneDocument rotatedScene = BlackScene(100f);
            rotatedScene.Objects.Add(new SceneObject
            {
                Id = 1,
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(50f, 50f),
                Size = new Vector2F(20f, 20f),
                Rotation = 45f,
                Color = new Vector4F(0f, 1f, 0f, 1f)
            });
            SoftwareFramebuffer rotatedBuffer = SoftwareSceneRenderer.Render(rotatedScene, DefaultView(100f), 100, 100);
            Assert.Equal(new Rgba32(0, 255, 0, 255), rotatedBuffer.GetPixel(50, 50));
            Assert.Equal(new Rgba32(0, 0, 0, 255), rotatedBuffer.GetPixel(38, 38));

            SceneDocument mixScene = BlackScene(100f);
            mixScene.Objects.Add(new SceneObject
            {
                Id = 1, Shape = SceneShapeKind.Triangle, Position = new Vector2F(20f, 20f),
                Size = new Vector2F(10f, 10f), Color = new Vector4F(1f, 0f, 0f, 1f)
            });
            mixScene.Objects.Add(new SceneObject
            {
                Id = 2, Shape = SceneShapeKind.Capsule, Position = new Vector2F(50f, 20f),
                Size = new Vector2F(10f, 10f), Color = new Vector4F(0f, 1f, 0f, 1f)
            });
            mixScene.Objects.Add(new SceneObject
            {
                Id = 3, Shape = SceneShapeKind.Polygon, Position = new Vector2F(80f, 20f),
                Size = new Vector2F(10f, 10f), Color = new Vector4F(0f, 0f, 1f, 1f)
            });
            mixScene.Objects.Add(new SceneObject
            {
                Id = 4, Shape = SceneShapeKind.Text, Position = new Vector2F(50f, 50f),
                Size = new Vector2F(10f, 10f), TexturePath = "whatever.png",
                Color = new Vector4F(1f, 1f, 1f, 1f)
            });
            mixScene.Objects.Add(new SceneObject
            {
                Id = 5, Shape = SceneShapeKind.Empty, Position = new Vector2F(80f, 80f),
                Size = new Vector2F(10f, 10f), Color = new Vector4F(1f, 1f, 1f, 1f)
            });
            mixScene.Objects.Add(new SceneObject
            {
                Id = 6, Shape = SceneShapeKind.Rectangle, Position = new Vector2F(20f, 80f),
                Size = new Vector2F(10f, 10f), Active = false, Color = new Vector4F(1f, 0f, 0f, 1f)
            });
            mixScene.Objects.Add(new SceneObject
            {
                Id = 7, Shape = SceneShapeKind.Rectangle, Position = new Vector2F(50f, 80f),
                Size = new Vector2F(10f, 10f), Scale = new Vector2F(-2f, 1f),
                Color = new Vector4F(1f, 1f, 1f, 1f)
            });
            mixScene.Objects.Add(new SceneObject
            {
                Id = 8, Shape = SceneShapeKind.Rectangle, Position = new Vector2F(80f, 80f),
                Size = new Vector2F(10f, 10f), Scale = new Vector2F(0f, 0f),
                Color = new Vector4F(1f, 1f, 1f, 1f)
            });
            SoftwareFramebuffer mixBuffer = SoftwareSceneRenderer.Render(mixScene, DefaultView(100f), 100, 100);
            Assert.Equal(6, SoftwareSceneRenderer.LastObjectsDrawn);
            Assert.Equal(2, SoftwareSceneRenderer.LastCulledObjects);
            Assert.Equal(0, SoftwareSceneRenderer.LastSpritesDrawn);
            Assert.Equal(new Rgba32(255, 0, 0, 255), mixBuffer.GetPixel(20, 20));
            Assert.Equal(new Rgba32(0, 255, 0, 255), mixBuffer.GetPixel(50, 20));
            Assert.Equal(new Rgba32(0, 0, 255, 255), mixBuffer.GetPixel(80, 20));
            Assert.Equal(new Rgba32(0, 0, 0, 255), mixBuffer.GetPixel(50, 50));
            Assert.Equal(new Rgba32(0, 0, 0, 255), mixBuffer.GetPixel(80, 80));
            Rgba32 inactive = mixBuffer.GetPixel(20, 80);
            Assert.InRange(inactive.R, 87, 91);
            Assert.Equal(0, inactive.G);
            Assert.Equal(0, inactive.B);
            Assert.Equal(255, inactive.A);
            Assert.Equal(new Rgba32(255, 255, 255, 255), mixBuffer.GetPixel(50, 80));

            SceneDocument negativeZoomScene = BlackScene(20f);
            negativeZoomScene.Objects.Add(new SceneObject
            {
                Id = 1,
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(10f, 10f),
                Size = new Vector2F(4f, 4f),
                Color = new Vector4F(1f, 0f, 0f, 1f)
            });
            SceneView negativeZoomView = new SceneView
            {
                Origin = new Vector2F(0f, 0f),
                Size = new Vector2F(20f, 20f),
                Center = new Vector2F(10f, 10f),
                Zoom = -1f
            };
            GraphicsRenderOptions noCull = new GraphicsRenderOptions { FrustumCulling = false };
            SoftwareFramebuffer negativeZoomBuffer = SoftwareSceneRenderer.Render(
                negativeZoomScene, negativeZoomView, 20, 20, null, noCull);
            Assert.Equal(new Rgba32(255, 0, 0, 255), negativeZoomBuffer.GetPixel(10, 10));
            Assert.Equal(1, SoftwareSceneRenderer.LastObjectsDrawn);
        }

        /// <summary>
        /// Tests that software renderer pixel perfect culling and negative zoom
        /// </summary>
        [Fact]
        public void SoftwareRenderer_PixelPerfectCullingAndNegativeZoom()
        {
            SceneDocument pixelScene = BlackScene(20f);
            pixelScene.Objects.Add(new SceneObject
            {
                Id = 1,
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(10.4f, 10.4f),
                Size = new Vector2F(1f, 1f),
                Color = new Vector4F(1f, 1f, 1f, 1f)
            });
            SceneView pixelView = DefaultView(20f);
            GraphicsRenderOptions snappedOptions = new GraphicsRenderOptions { PixelPerfect = true };
            SoftwareFramebuffer snapped = SoftwareSceneRenderer.Render(
                pixelScene, pixelView, 20, 20, null, snappedOptions);
            Assert.Equal(1, SoftwareSceneRenderer.LastObjectsDrawn);
            Assert.Equal(new Rgba32(255, 255, 255, 255), snapped.GetPixel(9, 9));
            Assert.Equal(new Rgba32(255, 255, 255, 255), snapped.GetPixel(10, 10));
            Assert.Equal(new Rgba32(0, 0, 0, 255), snapped.GetPixel(11, 10));
            GraphicsRenderOptions unsnappedOptions = new GraphicsRenderOptions { PixelPerfect = false };
            SoftwareFramebuffer unsnapped = SoftwareSceneRenderer.Render(
                pixelScene, pixelView, 20, 20, null, unsnappedOptions);
            Assert.Equal(new Rgba32(255, 255, 255, 255), unsnapped.GetPixel(10, 10));
            Assert.Equal(new Rgba32(0, 0, 0, 255), unsnapped.GetPixel(9, 9));
            Assert.Equal(new Rgba32(0, 0, 0, 255), unsnapped.GetPixel(9, 10));

            SceneDocument cullScene = BlackScene(100f);
            cullScene.Objects.Add(new SceneObject
            {
                Id = 1,
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(78f, 50f),
                Size = new Vector2F(2f, 2f),
                Color = new Vector4F(1f, 0f, 0f, 1f)
            });
            SceneView zoomedView = new SceneView
            {
                Origin = new Vector2F(0f, 0f),
                Size = new Vector2F(100f, 100f),
                Center = new Vector2F(50f, 50f),
                Zoom = 2f
            };
            GraphicsRenderOptions zeroMargin = new GraphicsRenderOptions
            {
                FrustumCulling = true,
                CullMarginPixels = 0
            };
            SoftwareSceneRenderer.Render(cullScene, zoomedView, 100, 100, null, zeroMargin);
            Assert.Equal(0, SoftwareSceneRenderer.LastObjectsDrawn);
            Assert.Equal(1, SoftwareSceneRenderer.LastCulledObjects);
            GraphicsRenderOptions marginOptions = new GraphicsRenderOptions
            {
                FrustumCulling = true,
                CullMarginPixels = 10
            };
            SoftwareSceneRenderer.Render(cullScene, zoomedView, 100, 100, null, marginOptions);
            Assert.Equal(1, SoftwareSceneRenderer.LastObjectsDrawn);
            Assert.Equal(0, SoftwareSceneRenderer.LastCulledObjects);
            GraphicsRenderOptions noCull = new GraphicsRenderOptions
            {
                FrustumCulling = false,
                CullMarginPixels = 0
            };
            SoftwareSceneRenderer.Render(cullScene, zoomedView, 100, 100, null, noCull);
            Assert.Equal(1, SoftwareSceneRenderer.LastObjectsDrawn);
            Assert.Equal(0, SoftwareSceneRenderer.LastCulledObjects);
        }

        /// <summary>
        /// Tests that software renderer texture cache project root and flips
        /// </summary>
        [Fact]
        public void SoftwareRenderer_TextureCacheProjectRootAndFlips()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis_soft_cover_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(root, "Assets"));
            try
            {
                WriteBmp2x1(Path.Combine(root, "Assets", "flip.bmp"), 255, 0, 0, 0, 0, 255);
                SceneDocument scene = BlackScene(20f);
                SceneObject sprite = new SceneObject
                {
                    Id = 1,
                    Shape = SceneShapeKind.Rectangle,
                    Position = new Vector2F(10f, 10f),
                    Size = new Vector2F(10f, 10f),
                    TexturePath = "flip.bmp",
                    Color = new Vector4F(1f, 1f, 1f, 1f)
                };
                scene.Objects.Add(sprite);
                SceneView view = DefaultView(20f);

                SoftwareFramebuffer normal = SoftwareSceneRenderer.Render(scene, view, 20, 20, root);
                Assert.Equal(1, SoftwareSceneRenderer.LastSpritesDrawn);
                Assert.Equal(1, SoftwareSceneRenderer.LastObjectsDrawn);
                Assert.Equal(new Rgba32(255, 0, 0, 255), normal.GetPixel(7, 10));
                Assert.Equal(new Rgba32(0, 0, 255, 255), normal.GetPixel(12, 10));

                sprite.FlipX = true;
                SoftwareFramebuffer flipped = SoftwareSceneRenderer.Render(scene, view, 20, 20, root);
                Assert.Equal(1, SoftwareSceneRenderer.LastSpritesDrawn);
                Assert.Equal(new Rgba32(0, 0, 255, 255), flipped.GetPixel(7, 10));
                Assert.Equal(new Rgba32(255, 0, 0, 255), flipped.GetPixel(12, 10));

                sprite.FlipX = false;
                sprite.TexturePath = "  Assets\\flip.bmp  ";
                SoftwareFramebuffer trimmed = SoftwareSceneRenderer.Render(scene, view, 20, 20, root);
                Assert.Equal(1, SoftwareSceneRenderer.LastSpritesDrawn);
                Assert.Equal(new Rgba32(255, 0, 0, 255), trimmed.GetPixel(7, 10));

                sprite.TexturePath = "folder/missing.png";
                sprite.Color = new Vector4F(1f, 0f, 0f, 1f);
                SoftwareFramebuffer missing = SoftwareSceneRenderer.Render(scene, view, 20, 20, root);
                Assert.Equal(0, SoftwareSceneRenderer.LastSpritesDrawn);
                Assert.Equal(1, SoftwareSceneRenderer.LastObjectsDrawn);
                Assert.Equal(new Rgba32(255, 0, 0, 255), missing.GetPixel(10, 10));
                SoftwareFramebuffer missingCached = SoftwareSceneRenderer.Render(scene, view, 20, 20, root);
                Assert.Equal(0, SoftwareSceneRenderer.LastSpritesDrawn);
                Assert.Equal(1, SoftwareSceneRenderer.LastObjectsDrawn);
                Assert.Equal(new Rgba32(255, 0, 0, 255), missingCached.GetPixel(10, 10));

                sprite.TexturePath = "   ";
                SoftwareFramebuffer whitespacePath = SoftwareSceneRenderer.Render(scene, view, 20, 20, root);
                Assert.Equal(0, SoftwareSceneRenderer.LastSpritesDrawn);
                Assert.Equal(1, SoftwareSceneRenderer.LastObjectsDrawn);
                Assert.Equal(new Rgba32(255, 0, 0, 255), whitespacePath.GetPixel(10, 10));

                sprite.TexturePath = "flip.bmp";
                sprite.Color = new Vector4F(1f, 1f, 1f, 1f);
                SoftwareFramebuffer browserRoot = SoftwareSceneRenderer.Render(scene, view, 20, 20, "/alis/assets");
                Assert.Equal(0, SoftwareSceneRenderer.LastSpritesDrawn);
                Assert.Equal(1, SoftwareSceneRenderer.LastObjectsDrawn);
                Assert.Equal(new Rgba32(255, 255, 255, 255), browserRoot.GetPixel(10, 10));

                SoftwareSceneRenderer.ClearTextureCache();
                SoftwareFramebuffer reloaded = SoftwareSceneRenderer.Render(scene, view, 20, 20, root);
                Assert.Equal(1, SoftwareSceneRenderer.LastSpritesDrawn);
                Assert.Equal(new Rgba32(255, 0, 0, 255), reloaded.GetPixel(7, 10));
                Assert.Equal(new Rgba32(0, 0, 255, 255), reloaded.GetPixel(12, 10));
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        /// <summary>
        /// Tests that software renderer ssaa resize and factor caps
        /// </summary>
        [Fact]
        public void SoftwareRenderer_SsaaResizeAndFactorCaps()
        {
            SceneDocument scene = BlackScene(10f);
            SceneView view = DefaultView(10f);
            GraphicsRenderOptions ssaa2 = new GraphicsRenderOptions
            {
                AntiAliasing = GraphicsAntiAliasing.Ssaa2x
            };
            GraphicsRenderOptions ssaa4 = new GraphicsRenderOptions
            {
                AntiAliasing = GraphicsAntiAliasing.Ssaa4x
            };

            SoftwareFramebuffer first = SoftwareSceneRenderer.Render(scene, view, 30, 20, null, ssaa2);
            Assert.Equal(2, SoftwareSceneRenderer.LastAntiAliasingFactor);
            Assert.Equal(30, first.Width);
            Assert.Equal(20, first.Height);
            Assert.Equal(new Rgba32(0, 0, 0, 255), first.GetPixel(5, 5));
            Assert.Equal(new Rgba32(14, 15, 18, 255), first.GetPixel(25, 15));

            SoftwareFramebuffer second = SoftwareSceneRenderer.Render(scene, view, 40, 30, null, ssaa4);
            Assert.Equal(4, SoftwareSceneRenderer.LastAntiAliasingFactor);
            Assert.Equal(40, second.Width);
            Assert.Equal(30, second.Height);
            Assert.Equal(new Rgba32(0, 0, 0, 255), second.GetPixel(5, 5));
            Assert.Equal(new Rgba32(14, 15, 18, 255), second.GetPixel(35, 25));

            SoftwareFramebuffer third = SoftwareSceneRenderer.Render(scene, view, 30, 20, null, ssaa2);
            Assert.Equal(2, SoftwareSceneRenderer.LastAntiAliasingFactor);
            Assert.Equal(30, third.Width);
            Assert.Equal(20, third.Height);
            Assert.Equal(new Rgba32(0, 0, 0, 255), third.GetPixel(5, 5));

            SoftwareFramebuffer wide = new SoftwareFramebuffer(1025, 1);
            SoftwareSceneRenderer.RenderInto(wide, scene, view, null, ssaa4);
            Assert.Equal(2, SoftwareSceneRenderer.LastAntiAliasingFactor);
            Assert.Equal(1025, wide.Width);
            Assert.Equal(1, wide.Height);

            SoftwareFramebuffer tall = new SoftwareFramebuffer(1, 1025);
            SoftwareSceneRenderer.RenderInto(tall, scene, view, null, ssaa4);
            Assert.Equal(2, SoftwareSceneRenderer.LastAntiAliasingFactor);
            Assert.Equal(1, tall.Width);
            Assert.Equal(1025, tall.Height);

            SoftwareFramebuffer tooWide = new SoftwareFramebuffer(2049, 1);
            SoftwareSceneRenderer.RenderInto(tooWide, scene, view, null, ssaa4);
            Assert.Equal(1, SoftwareSceneRenderer.LastAntiAliasingFactor);
            Assert.Equal(2049, tooWide.Width);
            Assert.Equal(1, tooWide.Height);
        }

        /// <summary>
        /// Writes the bmp 2x 1 using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <param name="leftR">The left</param>
        /// <param name="leftG">The left</param>
        /// <param name="leftB">The left</param>
        /// <param name="rightR">The right</param>
        /// <param name="rightG">The right</param>
        /// <param name="rightB">The right</param>
        private static void WriteBmp2x1(string path, byte leftR, byte leftG, byte leftB,
            byte rightR, byte rightG, byte rightB)
        {
            const int width = 2;
            const int height = 1;
            int rowSize = (width * 3 + 3) & ~3;
            int pixelBytes = rowSize * height;
            using MemoryStream stream = new MemoryStream();
            using BinaryWriter writer = new BinaryWriter(stream);
            writer.Write((byte)'B');
            writer.Write((byte)'M');
            writer.Write(54 + pixelBytes);
            writer.Write(0);
            writer.Write(54);
            writer.Write(40);
            writer.Write(width);
            writer.Write(height);
            writer.Write((short)1);
            writer.Write((short)24);
            writer.Write(0);
            writer.Write(pixelBytes);
            writer.Write(2835);
            writer.Write(2835);
            writer.Write(0);
            writer.Write(0);
            writer.Write(leftB);
            writer.Write(leftG);
            writer.Write(leftR);
            writer.Write(rightB);
            writer.Write(rightG);
            writer.Write(rightR);
            for (int pad = width * 3; pad < rowSize; pad++)
            {
                writer.Write((byte)0);
            }

            File.WriteAllBytes(path, stream.ToArray());
        }
    }
}
