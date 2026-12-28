using System.Collections.Generic;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for built-in UI widgets, RTL layout, scrolling and world-space canvas mapping.</summary>
    public class SceneUiWidgetsTests
    {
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
        /// Tests that toggle dropdown and button activate with pointer and submit
        /// </summary>
        [Fact]
        public void Toggle_Dropdown_And_Button_ActivateWithPointerAndSubmit()
        {
            SceneUiCanvas canvas = new SceneUiCanvas(new Vector2F(400f, 300f));
            int toggled = 0;
            bool lastState = false;
            SceneUiNode toggle = Place(
                SceneUiWidgets.Toggle(1, "Fullscreen", false, (node, value) => { toggled++; lastState = value; }), 10f, 10f);
            canvas.Root.Add(toggle);
            int buttonClicks = 0;
            SceneUiNode button = Place(
                SceneUiWidgets.Button(2, "Play", (node, evt) => buttonClicks++), 10f, 50f);
            canvas.Root.Add(button);
            int selectionChanges = 0;
            SceneUiNode dropdown = Place(
                SceneUiWidgets.Dropdown(3, new List<string> {"Low", "Medium", "High"}, 0, (node, index) => selectionChanges++),
                10f, 90f);
            canvas.Root.Add(dropdown);
            canvas.Layout();

            canvas.PointerDown(new SceneUiPointerEvent { Position = toggle.Bounds.Center });
            canvas.PointerUp(new SceneUiPointerEvent { Position = toggle.Bounds.Center });
            Assert.True(toggle.IsChecked);
            Assert.Equal(1, toggled);
            Assert.True(lastState);
            canvas.Submit(1);
            Assert.False(toggle.IsChecked);
            Assert.Equal(2, toggled);

            canvas.PointerDown(new SceneUiPointerEvent { Position = button.Bounds.Center });
            canvas.PointerUp(new SceneUiPointerEvent { Position = button.Bounds.Center });
            Assert.Equal(1, buttonClicks);

            canvas.Focus(3);
            canvas.Submit();
            Assert.Equal(1, dropdown.SelectedIndex);
            Assert.Equal("Medium", dropdown.Text);
            canvas.PointerDown(new SceneUiPointerEvent { Position = dropdown.Bounds.Center });
            canvas.PointerUp(new SceneUiPointerEvent { Position = dropdown.Bounds.Center });
            Assert.Equal(2, dropdown.SelectedIndex);
            Assert.Equal("High", dropdown.Text);
            Assert.Equal(2, selectionChanges);
        }

        /// <summary>
        /// Tests that slider tracks pointer drag and quantizes value
        /// </summary>
        [Fact]
        public void Slider_TracksPointerDragAndQuantizesValue()
        {
            SceneUiCanvas canvas = new SceneUiCanvas(new Vector2F(400f, 300f));
            float lastValue = -1f;
            int changes = 0;
            SceneUiNode slider = Place(
                SceneUiWidgets.Slider(1, 0f, 100f, 25f, 5f, (node, value) => { changes++; lastValue = value; }), 10f, 10f);
            canvas.Root.Add(slider);
            canvas.Layout();

            canvas.PointerDown(new SceneUiPointerEvent { Position = new Vector2F(110f, 20f) });
            Assert.Equal(50f, slider.Value, 3);
            canvas.PointerMove(new SceneUiPointerEvent { Position = new Vector2F(210f, 20f) });
            Assert.Equal(100f, slider.Value, 3);
            canvas.PointerMove(new SceneUiPointerEvent { Position = new Vector2F(10f, 20f) });
            Assert.Equal(0f, slider.Value, 3);
            canvas.PointerMove(new SceneUiPointerEvent { Position = new Vector2F(47f, 20f) });
            Assert.Equal(20f, slider.Value, 3);
            canvas.PointerUp(new SceneUiPointerEvent { Position = new Vector2F(47f, 20f) });
            Assert.True(changes >= 3);
            Assert.Equal(slider.Value, lastValue, 3);
            Assert.Equal(0.2f, slider.NormalizedValue, 3);

            slider.SetValue(200f);
            Assert.Equal(100f, slider.Value, 3);
            slider.SetValue(float.NaN);
            Assert.Equal(100f, slider.Value, 3);
        }

        /// <summary>
        /// Tests that text input types backspaces and honors max length
        /// </summary>
        [Fact]
        public void TextInput_TypesBackspacesAndHonorsMaxLength()
        {
            SceneUiCanvas canvas = new SceneUiCanvas(new Vector2F(400f, 300f));
            string lastText = null;
            SceneUiNode input = Place(
                SceneUiWidgets.TextInput(1, "ab", (node, text) => lastText = text, 220f, 30f, 8), 10f, 10f);
            canvas.Root.Add(input);
            canvas.Layout();

            canvas.PointerDown(new SceneUiPointerEvent { Position = input.Bounds.Center });
            Assert.Equal(1, canvas.FocusedNodeId);
            Assert.True(canvas.TypeText("cdefg").Handled);
            Assert.Equal("abcdefg", input.Text);
            canvas.TypeText("12345");
            Assert.Equal("abcdefg1", input.Text);
            Assert.Equal("abcdefg1", lastText);
            canvas.Backspace();
            Assert.Equal("abcdefg", input.Text);
            input.Text = "x😀";
            canvas.Backspace();
            Assert.Equal("x", input.Text);
        }

        /// <summary>
        /// Tests that scroll view computes clamps and applies wheel offset
        /// </summary>
        [Fact]
        public void ScrollView_ComputesClampsAndAppliesWheelOffset()
        {
            SceneUiCanvas canvas = new SceneUiCanvas(new Vector2F(400f, 300f));
            SceneUiNode scroll = Place(SceneUiWidgets.ScrollView(10, 120f, 100f), 250f, 10f);
            canvas.Root.Add(scroll);
            SceneUiNode first = SceneUiWidgets.Button(11, "One", null, 100f, 40f);
            scroll.Add(first);
            scroll.Add(SceneUiWidgets.Button(12, "Two", null, 100f, 40f));
            scroll.Add(SceneUiWidgets.Button(13, "Three", null, 100f, 40f));
            scroll.Add(SceneUiWidgets.Button(14, "Four", null, 100f, 40f));
            canvas.Layout();

            Assert.True(scroll.ScrollMax > 0f);
            float initialY = first.Bounds.Min.Y;
            SceneUiDispatchResult wheel = canvas.PointerWheel(new Vector2F(300f, 30f), 1f);
            Assert.True(wheel.Handled);
            Assert.Equal(32f, scroll.ScrollOffset, 3);
            canvas.Layout();
            Assert.Equal(initialY - 32f, first.Bounds.Min.Y, 3);

            canvas.PointerWheel(new Vector2F(300f, 30f), 100f);
            Assert.Equal(scroll.ScrollMax, scroll.ScrollOffset, 3);
            canvas.PointerWheel(new Vector2F(300f, 30f), -100f);
            Assert.Equal(0f, scroll.ScrollOffset, 3);
        }

        /// <summary>
        /// Tests that right to left container places first child on right
        /// </summary>
        [Fact]
        public void RightToLeftContainer_PlacesFirstChildOnRight()
        {
            SceneUiCanvas canvas = new SceneUiCanvas(new Vector2F(400f, 300f));
            SceneUiNode row = Place(
                SceneUiWidgets.Container(1, SceneUiLayoutMode.Horizontal, 300f, 40f, 10f, 0f, true), 0f, 0f);
            canvas.Root.Add(row);
            SceneUiNode first = SceneUiWidgets.Button(2, "A", null, 80f, 30f);
            SceneUiNode second = SceneUiWidgets.Button(3, "B", null, 80f, 30f);
            row.Add(first);
            row.Add(second);
            canvas.Layout();

            Assert.Equal(300f, first.Bounds.Max.X, 2);
            Assert.Equal(210f, second.Bounds.Max.X, 2);
        }

        /// <summary>
        /// Tests that world canvas maps coordinates and routes pointer
        /// </summary>
        [Fact]
        public void WorldCanvas_MapsCoordinatesAndRoutesPointer()
        {
            SceneUiWorldCanvas worldCanvas = new SceneUiWorldCanvas(new Vector2F(200f, 100f), 2f);
            int clicks = 0;
            SceneUiNode button = SceneUiWidgets.Button(1, "World", (node, evt) => clicks++, 100f, 40f);
            button.AnchorMin = new Vector2F(0f, 0f);
            button.AnchorMax = new Vector2F(0f, 0f);
            button.Pivot = new Vector2F(0f, 0f);
            button.AnchoredPosition = new Vector2F(20f, 10f);
            worldCanvas.Canvas.Root.Add(button);
            worldCanvas.Canvas.Layout();

            Vector2F host = new Vector2F(100f, 50f);
            Assert.Equal(new Vector2F(40f, 20f), worldCanvas.WorldToCanvas(new Vector2F(120f, 60f), host));
            Assert.Equal(new Vector2F(120f, 60f), worldCanvas.CanvasToWorld(new Vector2F(40f, 20f), host));

            Vector2F worldCenter = worldCanvas.CanvasToWorld(button.Bounds.Center, host);
            Assert.True(worldCanvas.PointerDown(worldCenter, host).Handled);
            Assert.True(worldCanvas.PointerUp(worldCenter, host).Handled);
            Assert.Equal(1, clicks);

            worldCanvas.FlipX = true;
            Assert.Equal(400f, worldCanvas.WorldToCanvas(new Vector2F(100f, 50f), host).X, 2);
            Assert.Equal(new Vector2F(100f, 50f), worldCanvas.CanvasToWorld(worldCanvas.WorldToCanvas(new Vector2F(100f, 50f), host), host));
        }
    }
}
