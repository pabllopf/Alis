using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for action maps, contexts, buffered edges, rebinding, deadzones and viewport mapping.</summary>
    public class SceneInputActionsTests
    {
        /// <summary>
        /// Tests that default map combines keyboard and gamepad into move
        /// </summary>
        [Fact]
        public void DefaultMap_CombinesKeyboardAndGamepadIntoMove()
        {
            SceneInputActions input = new SceneInputActions(InputActionMap.CreateDefault());
            InputRawState raw = new InputRawState();
            raw.SetHeld(InputControl.Key("D").ToToken(), true);
            raw.SetHeld(InputControl.Key("W").ToToken(), true);

            input.ApplySnapshot(raw);
            input.BeginTick();

            Vector2F move = input.Current.GetVector("Move");
            Assert.True(move.X > 0.7f, $"move={move.X},{move.Y}");
            Assert.True(move.Y < -0.7f);
            Assert.InRange(move.X * move.X + move.Y * move.Y, 0.99f, 1.01f);
            Assert.True(input.Current.IsHeld("Move"));

            InputRawState pad = new InputRawState();
            pad.ConnectGamepad(0);
            pad.Set(InputControl.GamepadAxis(0, 0, 1).ToToken(), 1f);
            input.ApplySnapshot(pad);
            input.BeginTick();
            move = input.Current.GetVector("Move");
            Assert.True(move.X > 0.9f);
            Assert.Equal(0f, move.Y);
        }

        /// <summary>
        /// Tests that context disable blocks all bindings in context and priority overrides
        /// </summary>
        [Fact]
        public void ContextDisable_BlocksAllBindingsInContext_AndPriorityOverrides()
        {
            InputActionMap map = InputActionMap.CreateDefault();
            map.SetContextEnabled(InputContext.DefaultName, false);
            SceneInputActions input = new SceneInputActions(map);
            InputRawState raw = new InputRawState();
            raw.SetHeld(InputControl.Key("D").ToToken(), true);
            raw.SetHeld(InputControl.Key("Space").ToToken(), true);

            input.ApplySnapshot(raw);
            input.BeginTick();
            Assert.False(input.Current.IsHeld("Move"));
            Assert.False(input.Current.IsHeld("Jump"));

            map.SetContextEnabled(InputContext.DefaultName, true);
            map.AddBinding("Jump", InputControl.Key("Enter").ToToken(), "UI");
            map.SetContextEnabled("UI", true);
            input.ApplySnapshot(new InputRawState());
            input.BeginTick();
            raw.SetHeld(InputControl.Key("Enter").ToToken(), true);
            input.ApplySnapshot(raw);
            input.BeginTick();
            // Space and Enter both held; UI has higher priority for Jump, so only Enter contributes.
            Assert.True(input.Current.WasPressed("Jump"));
            Assert.True(input.Current.IsHeld("Jump"));
        }

        /// <summary>
        /// Tests that press between ticks is buffered and consumed once
        /// </summary>
        [Fact]
        public void PressBetweenTicks_IsBufferedAndConsumedOnce()
        {
            SceneInputActions input = new SceneInputActions(InputActionMap.CreateDefault());
            InputRawState pressed = new InputRawState();
            pressed.SetHeld(InputControl.Key("Space").ToToken(), true);
            InputRawState released = new InputRawState();

            input.ApplySnapshot(pressed);
            input.ApplySnapshot(released);
            input.BeginTick();

            Assert.True(input.Current.WasPressed("Jump"));
            Assert.False(input.Current.IsHeld("Jump"));
            Assert.True(input.Current.WasReleased("Jump"));
            Assert.True(input.ConsumePressed("Jump"));
            Assert.False(input.ConsumePressed("Jump"));

            input.ApplySnapshot(released);
            input.BeginTick();
            Assert.False(input.Current.WasPressed("Jump"));
            Assert.False(input.Current.IsHeld("Jump"));
        }

        /// <summary>
        /// Tests that focus loss and gamepad disconnect release held actions
        /// </summary>
        [Fact]
        public void FocusLossAndGamepadDisconnect_ReleaseHeldActions()
        {
            SceneInputActions input = new SceneInputActions(InputActionMap.CreateDefault());
            InputRawState raw = new InputRawState();
            raw.ConnectGamepad(0);
            raw.SetHeld(InputControl.GamepadButton(0, 0).ToToken(), true);
            raw.SetHeld(InputControl.Key("Space").ToToken(), true);
            input.ApplySnapshot(raw);
            input.BeginTick();
            Assert.True(input.Current.IsHeld("Jump"));

            InputRawState unfocused = raw.Clone();
            unfocused.LoseFocus();
            input.ApplySnapshot(unfocused);
            input.BeginTick();
            Assert.False(input.Current.IsHeld("Jump"));
            Assert.False(input.Raw.Controls.Count > 0);

            InputRawState pad = new InputRawState();
            pad.ConnectGamepad(0);
            pad.Set(InputControl.GamepadAxis(0, 0, 1).ToToken(), 1f);
            input.ApplySnapshot(pad);
            input.BeginTick();
            Assert.True(input.Current.IsHeld("Move"));
            pad.DisconnectGamepad(0);
            input.ApplySnapshot(pad);
            input.BeginTick();
            Assert.False(input.Current.IsHeld("Move"));
            Assert.Equal(default, input.Current.GetVector("Move"));
        }

        /// <summary>
        /// Tests that deadzones invert sensitivity and axis actions are applied
        /// </summary>
        [Fact]
        public void DeadzonesInvertSensitivityAndAxisActions_AreApplied()
        {
            InputActionMap map = InputActionMap.CreateDefault();
            map.Settings("Move").Deadzone = 0.25f;
            map.Settings("Move").AxialDeadzone = 0f;
            map.Settings("Move").InvertX = true;
            map.Settings("Move").Sensitivity = 1f;
            SceneInputActions input = new SceneInputActions(map);
            InputRawState raw = new InputRawState();
            raw.Set(InputControl.Key("D").ToToken(), 0.5f);
            input.ApplySnapshot(raw);
            input.BeginTick();
            Vector2F move = input.Current.GetVector("Move");
            Assert.True(move.X < -0.3f && move.X > -0.4f);

            InputRawState slow = new InputRawState();
            slow.Set(InputControl.Key("D").ToToken(), 0.1f);
            input.ApplySnapshot(slow);
            input.BeginTick();
            Assert.Equal(0f, input.Current.GetVector("Move").X);

            Vector2F radial = SceneInputActions.ApplyRadialDeadzone(new Vector2F(0.6f, 0.8f), 0.2f);
            Assert.InRange(radial.X, 0.59f, 0.61f);
            Assert.InRange(radial.Y, 0.79f, 0.81f);
            Assert.Equal(0f, SceneInputActions.ApplyRadialDeadzone(new Vector2F(0.1f, 0.1f), 0.2f).X);
        }

        /// <summary>
        /// Tests that rebinding validates conflicts reserved and persists overrides
        /// </summary>
        [Fact]
        public void Rebinding_ValidatesConflictsReservedAndPersistsOverrides()
        {
            InputActionMap defaults = InputActionMap.CreateDefault();
            InputActionMap map = defaults.Clone();
            int index = map.Bindings.FindIndex(b => b.Action == "Jump" && b.Context == InputContext.DefaultName);

            InputRebindResult reserved = map.Rebind("Jump", index, InputControl.Key("Escape").ToToken());
            Assert.False(reserved.Succeeded);
            Assert.Contains("reserved", reserved.Message, System.StringComparison.OrdinalIgnoreCase);

            InputRebindResult conflict = map.Rebind("Jump", index, InputControl.Key("E").ToToken(),
                InputRebindMode.KeepExisting);
            Assert.False(conflict.Succeeded);
            Assert.Single(conflict.Conflicts);

            InputRebindResult replaced = map.Rebind("Jump", index, InputControl.Key("E").ToToken(),
                InputRebindMode.ReplaceConflicts);
            Assert.True(replaced.Succeeded);
            Assert.DoesNotContain(map.Bindings, b => b.Action == "Action" && b.Context == InputContext.DefaultName &&
                                                      b.Control == InputControl.Key("E").ToToken());
            Assert.Equal(InputControl.Key("E").ToToken(), map.Bindings[index].Control);

            string saved = map.SerializeOverrides(defaults);
            InputActionMap loaded = defaults.Clone();
            Assert.True(loaded.ApplyOverrides(defaults, saved, out string error), error);
            int loadedIndex = loaded.Bindings.FindIndex(b => b.Action == "Jump" && b.Context == InputContext.DefaultName);
            Assert.Equal(InputControl.Key("E").ToToken(), loaded.Bindings[loadedIndex].Control);

            InputActionMap reset = defaults.Clone();
            Assert.True(reset.ApplyOverrides(defaults, string.Empty, out error), error);
            Assert.Equal(defaults.SerializeOverrides(defaults), reset.SerializeOverrides(defaults));
            Assert.False(map.ApplyOverrides(defaults, "{\"0\":{\"action\":\"Missing\",\"control\":\"key:Q\",\"context\":\"Gameplay\"}}", out error));
            Assert.Contains("Unknown override action", error);
        }

        /// <summary>
        /// Tests that viewport mapping rejects letterbox and applies dpi
        /// </summary>
        [Fact]
        public void ViewportMapping_RejectsLetterboxAndAppliesDpi()
        {
            InputViewportMapping mapping = new InputViewportMapping
            {
                DpiScale = 2f,
                ViewportOrigin = new Vector2F(100f, 50f),
                ViewportSize = new Vector2F(400f, 200f),
                WorldOrigin = new Vector2F(-100f, -50f),
                WorldSize = new Vector2F(800f, 400f)
            };

            Assert.False(mapping.TryPixelToWorld(new Vector2F(50f, 50f), out _));
            Assert.True(mapping.TryPixelToWorld(new Vector2F(200f, 100f), out Vector2F world));
            Assert.Equal(-100f, world.X, 3);
            Assert.Equal(-50f, world.Y, 3);
            Assert.Equal(new Vector2F(300f, 150f), mapping.PixelToLogical(new Vector2F(600f, 300f)));
            Vector2F logical = mapping.WorldToLogical(new Vector2F(-100f, -50f));
            Assert.Equal(100f, logical.X);
            Assert.Equal(50f, logical.Y);
        }

        /// <summary>
        /// Tests that scene input system raw snapshot feeds legacy state and jump edge
        /// </summary>
        [Fact]
        public void SceneInputSystem_RawSnapshotFeedsLegacyStateAndJumpEdge()
        {
            SceneInputSystem input = new SceneInputSystem();
            InputRawState raw = new InputRawState();
            raw.SetHeld(InputControl.Key("D").ToToken(), true);
            raw.SetHeld(InputControl.Key("Space").ToToken(), true);
            input.SetRaw(raw);
            input.BeginStep();
            Assert.True(input.Current.MoveRight);
            Assert.True(input.JumpPressed);
            input.SetRaw(raw);
            input.BeginStep();
            Assert.True(input.Current.MoveRight);
            Assert.False(input.JumpPressed);
            input.Reset();
            Assert.Equal(0, input.Actions.Tick);
        }
    }
}
