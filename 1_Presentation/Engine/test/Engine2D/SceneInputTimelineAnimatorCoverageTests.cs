using System;
using System.Collections.Generic;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>
    ///     Additional edge coverage for input actions, animation timelines/players and animator state machines.
    /// </summary>
    public class SceneInputTimelineAnimatorCoverageTests
    {
        /// <summary>
        /// Adds the timeline object using the specified scene
        /// </summary>
        /// <param name="scene">The scene</param>
        /// <param name="id">The id</param>
        /// <param name="physics">The physics</param>
        /// <returns>The obj</returns>
        private static SceneObject AddTimelineObject(SceneDocument scene, int id, bool physics = false)
        {
            SceneObject obj = new SceneObject
            {
                Id = id,
                Name = "Obj" + id,
                Position = new Vector2F(5f, 5f),
                Rotation = 0f,
                Scale = new Vector2F(1f, 1f),
                Color = new Vector4F(0f, 0f, 0f, 1f),
                PhysicsEnabled = physics
            };
            scene.Objects.Add(obj);
            if (scene.NextId <= id)
            {
                scene.NextId = id + 1;
            }

            return obj;
        }

        /// <summary>
        /// Creates the move timeline using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="duration">The duration</param>
        /// <param name="fromX">The from</param>
        /// <param name="toX">The to</param>
        /// <param name="mode">The mode</param>
        /// <returns>The timeline</returns>
        private static SceneAnimationTimeline CreateMoveTimeline(int id, float duration, float fromX, float toX,
            SceneAnimationLoopMode mode = SceneAnimationLoopMode.Once)
        {
            SceneAnimationTimeline timeline = new SceneAnimationTimeline
            {
                Id = id,
                Name = "Move" + id,
                Duration = duration,
                LoopMode = mode,
                Speed = 1f
            };
            SceneAnimationTrack position = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.Position);
            position.SetKey(new SceneAnimationKey
            {
                Time = 0f,
                VectorValue = new Vector2F(fromX, 0f),
                Interpolation = SceneAnimationInterpolation.Linear
            });
            position.SetKey(new SceneAnimationKey
            {
                Time = duration,
                VectorValue = new Vector2F(toX, 0f),
                Interpolation = SceneAnimationInterpolation.Linear
            });
            return timeline;
        }

        /// <summary>
        /// Creates the all property timeline using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The timeline</returns>
        private static SceneAnimationTimeline CreateAllPropertyTimeline(int id)
        {
            SceneAnimationTimeline timeline = new SceneAnimationTimeline
            {
                Id = id,
                Name = "All" + id,
                Duration = 1f,
                LoopMode = SceneAnimationLoopMode.Once,
                Speed = 1f
            };

            SceneAnimationTrack position = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.Position);
            position.SetKey(new SceneAnimationKey
            {
                Time = 0f,
                VectorValue = new Vector2F(0f, 0f),
                Interpolation = SceneAnimationInterpolation.Linear
            });
            position.SetKey(new SceneAnimationKey
            {
                Time = 1f,
                VectorValue = new Vector2F(100f, 50f),
                Interpolation = SceneAnimationInterpolation.Linear
            });

            SceneAnimationTrack rotation = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.Rotation);
            rotation.SetKey(new SceneAnimationKey { Time = 0f, FloatValue = 0f });
            rotation.SetKey(new SceneAnimationKey { Time = 1f, FloatValue = 90f });

            SceneAnimationTrack scale = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.Scale);
            scale.SetKey(new SceneAnimationKey { Time = 0f, VectorValue = new Vector2F(1f, 1f) });
            scale.SetKey(new SceneAnimationKey { Time = 1f, VectorValue = new Vector2F(3f, 5f) });

            SceneAnimationTrack color = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.Color);
            color.SetKey(new SceneAnimationKey { Time = 0f, ColorValue = new Vector4F(0f, 0f, 0f, 1f) });
            color.SetKey(new SceneAnimationKey { Time = 1f, ColorValue = new Vector4F(1f, 0.5f, 0.5f, 0f) });

            SceneAnimationTrack sprite = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.SpriteFrame);
            sprite.SetKey(new SceneAnimationKey { Time = 0f, IntValue = 1 });
            sprite.SetKey(new SceneAnimationKey { Time = 0.5f, IntValue = 9 });

            SceneAnimationTrack flipX = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.FlipX);
            flipX.SetKey(new SceneAnimationKey { Time = 0f, BoolValue = false });
            flipX.SetKey(new SceneAnimationKey { Time = 0.5f, BoolValue = true });

            SceneAnimationTrack flipY = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.FlipY);
            flipY.SetKey(new SceneAnimationKey { Time = 0f, BoolValue = true });
            flipY.SetKey(new SceneAnimationKey { Time = 0.5f, BoolValue = false });

            SceneAnimationTrack active = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.Active);
            active.SetKey(new SceneAnimationKey { Time = 0f, BoolValue = true });
            active.SetKey(new SceneAnimationKey { Time = 0.5f, BoolValue = false });
            return timeline;
        }

        /// <summary>
        /// Creates the weighted timeline using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="endRotation">The end rotation</param>
        /// <param name="endScale">The end scale</param>
        /// <param name="endColor">The end color</param>
        /// <param name="spriteFrame">The sprite frame</param>
        /// <param name="flipX">The flip</param>
        /// <param name="flipY">The flip</param>
        /// <param name="active">The active</param>
        /// <returns>The timeline</returns>
        private static SceneAnimationTimeline CreateWeightedTimeline(int id, float endRotation, float endScale,
            float endColor, int spriteFrame, bool flipX, bool flipY, bool active)
        {
            SceneAnimationTimeline timeline = new SceneAnimationTimeline
            {
                Id = id,
                Name = "Weighted" + id,
                Duration = 1f,
                LoopMode = SceneAnimationLoopMode.Once,
                Speed = 1f
            };

            SceneAnimationTrack rotation = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.Rotation);
            rotation.SetKey(new SceneAnimationKey { Time = 0f, FloatValue = 0f });
            rotation.SetKey(new SceneAnimationKey { Time = 1f, FloatValue = endRotation });

            SceneAnimationTrack scale = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.Scale);
            scale.SetKey(new SceneAnimationKey { Time = 0f, VectorValue = new Vector2F(0f, 0f) });
            scale.SetKey(new SceneAnimationKey { Time = 1f, VectorValue = new Vector2F(endScale, endScale) });

            SceneAnimationTrack color = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.Color);
            color.SetKey(new SceneAnimationKey { Time = 0f, ColorValue = new Vector4F(0f, 0f, 0f, 0f) });
            color.SetKey(new SceneAnimationKey
            {
                Time = 1f,
                ColorValue = new Vector4F(endColor, endColor, endColor, endColor)
            });

            SceneAnimationTrack sprite = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.SpriteFrame);
            sprite.SetKey(new SceneAnimationKey { Time = 0f, IntValue = spriteFrame });
            sprite.SetKey(new SceneAnimationKey { Time = 1f, IntValue = spriteFrame });

            SceneAnimationTrack flipXTrack = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.FlipX);
            flipXTrack.SetKey(new SceneAnimationKey { Time = 0f, BoolValue = flipX });
            flipXTrack.SetKey(new SceneAnimationKey { Time = 1f, BoolValue = flipX });

            SceneAnimationTrack flipYTrack = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.FlipY);
            flipYTrack.SetKey(new SceneAnimationKey { Time = 0f, BoolValue = flipY });
            flipYTrack.SetKey(new SceneAnimationKey { Time = 1f, BoolValue = flipY });

            SceneAnimationTrack activeTrack = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.Active);
            activeTrack.SetKey(new SceneAnimationKey { Time = 0f, BoolValue = active });
            activeTrack.SetKey(new SceneAnimationKey { Time = 1f, BoolValue = active });
            return timeline;
        }

        /// <summary>
        /// Animators the condition holds using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="condition">The condition</param>
        /// <param name="boolValue">The bool value</param>
        /// <param name="intValue">The int value</param>
        /// <param name="floatValue">The float value</param>
        /// <param name="triggerValue">The trigger value</param>
        /// <exception cref="InvalidOperationException"></exception>
        /// <exception cref="InvalidOperationException"></exception>
        /// <returns>The bool</returns>
        private static bool AnimatorConditionHolds(SceneAnimatorParameterKind kind, SceneAnimatorCondition condition,
            bool boolValue = false, int intValue = 0, float floatValue = 0f, bool triggerValue = false)
        {
            SceneAnimatorStateMachine machine = new SceneAnimatorStateMachine();
            machine.AddParameter(condition.Parameter, kind);
            machine.AddState("A", isDefault: true);
            machine.AddState("B");
            machine.AddTransition("A", "B", conditions: condition);
            if (!machine.Initialize(out string error))
            {
                throw new InvalidOperationException(error);
            }

            if (!machine.TryGetParameter(condition.Parameter, out SceneAnimatorParameter parameter))
            {
                throw new InvalidOperationException("Missing parameter " + condition.Parameter);
            }

            switch (kind)
            {
                case SceneAnimatorParameterKind.Bool:
                    parameter.BoolValue = boolValue;
                    break;
                case SceneAnimatorParameterKind.Int:
                    parameter.IntValue = intValue;
                    break;
                case SceneAnimatorParameterKind.Float:
                    parameter.FloatValue = floatValue;
                    break;
                case SceneAnimatorParameterKind.Trigger:
                    parameter.TriggerValue = triggerValue;
                    break;
            }

            machine.Update(0.01f);
            return machine.CurrentState == "B";
        }

        /// <summary>
        /// Tests that input coverage input control tokens parsing equality and cloning
        /// </summary>
        [Fact]
        public void InputCoverage_InputControlTokensParsingEqualityAndCloning()
        {
            InputControl key = new InputControl(InputDeviceKind.Keyboard, -5, "  Space  ", 0);
            Assert.Equal(0, key.DeviceId);
            Assert.Equal("Space", key.Code);
            Assert.Equal(0, key.AxisDirection);
            Assert.Equal("key:Space", key.ToToken());
            Assert.Equal("key:Space", key.ToString());
            Assert.Equal(InputControl.Key("space"), key);
            Assert.Equal(InputControl.Key("SPACE").GetHashCode(), key.GetHashCode());
            Assert.True(InputControl.Key("A") != InputControl.Key("B"));
            Assert.False(key.Equals("key:Space"));

            InputControl directional = new InputControl(InputDeviceKind.Gamepad, -5, " axis:0 ", 7);
            Assert.Equal(0, directional.DeviceId);
            Assert.Equal(1, directional.AxisDirection);
            Assert.Equal("axis:0", directional.Code);
            Assert.Equal("pad:0:axis:0:+", directional.ToToken());

            InputControl blank = new InputControl(InputDeviceKind.Keyboard, 4, "   ", -3);
            Assert.Equal(string.Empty, blank.Code);
            Assert.Equal(-1, blank.AxisDirection);
            Assert.Equal("key:", blank.ToToken());

            InputControl gamepadNeutral = new InputControl(InputDeviceKind.Gamepad, 2, "axis:1", 0);
            Assert.Equal("pad:2:axis:1", gamepadNeutral.ToToken());
            Assert.Equal("pad:2:axis:1:+", InputControl.GamepadAxis(2, 1, 5).ToToken());
            Assert.Equal("pad:2:axis:1:-", InputControl.GamepadAxis(2, 1, -5).ToToken());
            Assert.Equal("mouse:3", InputControl.MouseButton(3).ToToken());

            Assert.False(InputControl.TryParse(null, out _));
            Assert.False(InputControl.TryParse("   ", out _));
            Assert.False(InputControl.TryParse("key", out _));
            Assert.False(InputControl.TryParse("key:", out _));
            Assert.False(InputControl.TryParse("mouse:", out _));
            Assert.False(InputControl.TryParse("foo:bar", out _));
            Assert.False(InputControl.TryParse("pad:x:button:0", out _));
            Assert.False(InputControl.TryParse("pad:0:button:abc", out _));
            Assert.False(InputControl.TryParse("pad:0:axis:abc", out _));

            Assert.True(InputControl.TryParse("KEY:Space", out InputControl parsedKey));
            Assert.Equal(InputControl.Key("Space"), parsedKey);
            Assert.True(InputControl.TryParse("MOUSE:0", out InputControl parsedMouse));
            Assert.Equal(InputDeviceKind.Mouse, parsedMouse.Device);
            Assert.Equal("0", parsedMouse.Code);
            Assert.True(InputControl.TryParse("pad:1:button:2", out InputControl padButton));
            Assert.Equal(InputControl.GamepadButton(1, 2), padButton);
            Assert.True(InputControl.TryParse("PAD:1:AXIS:0:-", out InputControl padAxis));
            Assert.Equal(1, padAxis.DeviceId);
            Assert.Equal("axis:0", padAxis.Code);
            Assert.Equal(-1, padAxis.AxisDirection);
            Assert.True(InputControl.TryParse("pad:1:axis:0", out InputControl padAxisDefault));
            Assert.Equal(1, padAxisDefault.AxisDirection);

            InputModifier modifier = new InputModifier
            {
                Control = "key:Shift",
                Kind = InputModifierKind.NotHeld
            };
            InputModifier modifierClone = modifier.Clone();
            Assert.NotSame(modifier, modifierClone);
            Assert.Equal("key:Shift", modifierClone.Control);
            Assert.Equal(InputModifierKind.NotHeld, modifierClone.Kind);

            InputBinding binding = new InputBinding
            {
                Control = "key:A",
                Action = "Jump",
                Context = "UI",
                Scale = 2f,
                DeviceId = 3
            };
            binding.Modifiers.Add(modifier);
            InputBinding bindingClone = binding.Clone();
            Assert.NotSame(binding, bindingClone);
            Assert.Equal(binding.Control, bindingClone.Control);
            Assert.Equal(binding.Action, bindingClone.Action);
            Assert.Equal(binding.Context, bindingClone.Context);
            Assert.Equal(binding.Scale, bindingClone.Scale);
            Assert.Equal(binding.DeviceId, bindingClone.DeviceId);
            Assert.NotSame(binding.Modifiers[0], bindingClone.Modifiers[0]);
            Assert.Equal(binding.Modifiers[0].Control, bindingClone.Modifiers[0].Control);

            InputContext context = new InputContext { Name = "UI", Priority = 5, Enabled = false };
            InputContext contextClone = context.Clone();
            Assert.NotSame(context, contextClone);
            Assert.Equal("UI", contextClone.Name);
            Assert.Equal(5, contextClone.Priority);
            Assert.False(contextClone.Enabled);

            InputAxisSettings settings = new InputAxisSettings
            {
                Deadzone = 0.3f,
                AxialDeadzone = 0.1f,
                Sensitivity = 2f,
                InvertX = true,
                InvertY = true
            };
            InputAxisSettings settingsClone = settings.Clone();
            Assert.NotSame(settings, settingsClone);
            Assert.Equal(0.3f, settingsClone.Deadzone);
            Assert.Equal(0.1f, settingsClone.AxialDeadzone);
            Assert.Equal(2f, settingsClone.Sensitivity);
            Assert.True(settingsClone.InvertX);
            Assert.True(settingsClone.InvertY);
        }

        /// <summary>
        /// Tests that input coverage action map validation clone conflicts rebind and overrides
        /// </summary>
        [Fact]
        public void InputCoverage_ActionMapValidationCloneConflictsRebindAndOverrides()
        {
            InputActionMap map = new InputActionMap();
            Assert.Throws<ArgumentException>(() => map.DefineAction(" ", InputActionKind.Digital));
            Assert.Throws<ArgumentException>(() => map.DefineAction(null, InputActionKind.Digital));
            Assert.Throws<ArgumentException>(() => map.AddContext(" ", 1));
            Assert.Throws<ArgumentException>(() => map.AddContext(null));
            Assert.False(map.SetContextEnabled(null, true));
            Assert.False(map.SetContextEnabled("   ", true));
            Assert.False(map.SetContextEnabled("Missing", true));

            InputContext ui = map.AddContext("UI", 5, false);
            Assert.False(ui.Enabled);
            Assert.Equal(5, ui.Priority);
            InputContext sameUi = map.AddContext("ui", 7, true);
            Assert.Same(ui, sameUi);
            Assert.Equal("UI", sameUi.Name);
            Assert.Equal(7, sameUi.Priority);
            Assert.True(sameUi.Enabled);
            Assert.True(map.SetContextEnabled("ui", false));
            Assert.False(ui.Enabled);

            Assert.Same(map, map.DefineAction("Fire", InputActionKind.Digital));
            InputAxisSettings defaults = map.Settings("Fire");
            Assert.Equal(0.2f, defaults.Deadzone);
            Assert.Same(defaults, map.Settings("Fire"));
            map.DefineAction("fire", InputActionKind.Axis1D);
            Assert.Equal(InputActionKind.Axis1D, map.Actions["Fire"]);
            Assert.Same(defaults, map.Settings("Fire"));

            Assert.Throws<ArgumentException>(() => map.AddBinding("Missing", "key:A"));
            InputBinding binding = map.AddBinding("fire", "key:Q", "  ");
            Assert.Equal(InputContext.DefaultName, binding.Context);
            Assert.Equal("fire", binding.Action);
            Assert.Equal(1f, binding.Scale);
            Assert.Equal(-1, binding.DeviceId);
            Assert.Throws<ArgumentNullException>(() => map.WithModifier(null, InputControl.Key("Q")));
            InputBinding withModifier = map.WithModifier(binding, InputControl.Key("Shift"),
                InputModifierKind.NotHeld);
            Assert.Same(binding, withModifier);
            Assert.Single(binding.Modifiers);
            Assert.Equal("key:Shift", binding.Modifiers[0].Control);
            Assert.Equal(InputModifierKind.NotHeld, binding.Modifiers[0].Kind);

            InputActionMap conflictMap = new InputActionMap();
            conflictMap.DefineAction("Jump", InputActionKind.Digital);
            conflictMap.DefineAction("Action", InputActionKind.Digital);
            conflictMap.AddContext("UI", 1);
            conflictMap.AddBinding("Action", "key:E", "Gameplay");
            conflictMap.AddBinding("Jump", "key:Space", "Gameplay");
            conflictMap.AddBinding("Jump", "KEY:E", "Gameplay");
            conflictMap.AddBinding("Jump", "key:E", "UI");

            List<InputBinding> conflicts = conflictMap.FindConflicts("Jump", 1, "key:E", "gameplay");
            Assert.Equal(2, conflicts.Count);
            Assert.Same(conflictMap.Bindings[0], conflicts[0]);
            Assert.Same(conflictMap.Bindings[2], conflicts[1]);
            Assert.Single(conflictMap.FindConflicts("Jump", 2, "key:E", "Gameplay"));
            Assert.Single(conflictMap.FindConflicts("Jump", -1, "key:E", "ui"));
            Assert.Empty(conflictMap.FindConflicts("Jump", 1, "key:Q", "Gameplay"));

            InputActionMap rebindMap = new InputActionMap();
            rebindMap.DefineAction("Jump", InputActionKind.Digital);
            rebindMap.DefineAction("Action", InputActionKind.Digital);
            InputBinding earlier = rebindMap.AddBinding("Action", InputControl.Key("E").ToToken());
            InputBinding later = rebindMap.AddBinding("Jump", InputControl.Key("Space").ToToken());
            rebindMap.AddBinding("Jump", InputControl.Key("E").ToToken());

            Assert.False(rebindMap.Rebind("Jump", -1, "key:Q").Succeeded);
            Assert.False(rebindMap.Rebind("Jump", 3, "key:Q").Succeeded);
            Assert.Contains("belong", rebindMap.Rebind("Action", 1, "key:Q").Message,
                StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Unsupported", rebindMap.Rebind("Jump", 1, "   ").Message,
                StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Unsupported", rebindMap.Rebind("Jump", 1, null).Message,
                StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Unsupported", rebindMap.Rebind("Jump", 1, "not-a-token").Message,
                StringComparison.OrdinalIgnoreCase);
            Assert.Contains("reserved", rebindMap.Rebind("Jump", 1, "KEY:escape").Message,
                StringComparison.OrdinalIgnoreCase);

            InputRebindResult replaced = rebindMap.Rebind("Jump", 1, "key:E",
                InputRebindMode.ReplaceConflicts);
            Assert.True(replaced.Succeeded);
            Assert.Equal(2, replaced.Conflicts.Count);
            Assert.Single(rebindMap.Bindings);
            Assert.Same(later, rebindMap.Bindings[0]);
            Assert.Equal("key:E", later.Control);

            InputRebindResult keep = rebindMap.Rebind("Jump", 0, "KEY:Q", InputRebindMode.KeepExisting);
            Assert.True(keep.Succeeded);
            Assert.Empty(keep.Conflicts);
            Assert.Equal("key:Q", rebindMap.Bindings[0].Control);
            Assert.NotNull(earlier);

            InputActionMap defaultsMap = InputActionMap.CreateDefault();
            defaultsMap.Contexts["UI"].Enabled = false;
            InputActionMap clone = defaultsMap.Clone();
            Assert.Equal(defaultsMap.Name, clone.Name);
            Assert.Equal(defaultsMap.Actions.Count, clone.Actions.Count);
            Assert.Equal(defaultsMap.Bindings.Count, clone.Bindings.Count);
            Assert.NotSame(defaultsMap.Bindings[0], clone.Bindings[0]);
            Assert.NotSame(defaultsMap.Contexts["Gameplay"], clone.Contexts["Gameplay"]);
            Assert.NotSame(defaultsMap.Settings("Move"), clone.Settings("Move"));
            clone.Bindings[0].Control = "key:Z";
            clone.Settings("Move").Deadzone = 0.9f;
            clone.Contexts["UI"].Enabled = true;
            clone.DefineAction("Extra", InputActionKind.Digital);
            Assert.NotEqual("key:Z", defaultsMap.Bindings[0].Control);
            Assert.NotEqual(0.9f, defaultsMap.Settings("Move").Deadzone);
            Assert.False(defaultsMap.Contexts["UI"].Enabled);
            Assert.False(defaultsMap.Actions.ContainsKey("Extra"));

            InputActionMap target = defaultsMap.Clone();
            string error;
            Assert.Throws<ArgumentNullException>(() => { target.ApplyOverrides(null, "{}", out _); });
            Assert.True(target.ApplyOverrides(defaultsMap, null, out error));
            Assert.Equal(string.Empty, error);
            Assert.Equal(defaultsMap.SerializeOverrides(defaultsMap), target.SerializeOverrides(defaultsMap));
            Assert.True(target.ApplyOverrides(defaultsMap, "   ", out error));
            Assert.True(target.ApplyOverrides(defaultsMap, "{}", out error));

            Assert.False(target.ApplyOverrides(defaultsMap, "{\"0\":{\"action\":\"Jump\"", out error));
            Assert.False(string.IsNullOrEmpty(error));
            Assert.False(target.ApplyOverrides(defaultsMap,
                "{\"x\":{\"action\":\"Jump\",\"control\":\"key:Q\",\"context\":\"Gameplay\",\"scale\":1}}",
                out error));
            Assert.Contains("ordinal", error, StringComparison.OrdinalIgnoreCase);
            Assert.False(target.ApplyOverrides(defaultsMap,
                "{\"0\":{\"control\":\"key:Q\",\"context\":\"Gameplay\"}}", out error));
            Assert.Contains("Unknown override action", error);
            Assert.False(target.ApplyOverrides(defaultsMap,
                "{\"0\":{\"action\":\"Jump\",\"control\":\"bad\",\"context\":\"Gameplay\"}}", out error));
            Assert.Contains("Invalid control token", error);
            Assert.False(target.ApplyOverrides(defaultsMap,
                "{\"0\":{\"action\":\"Jump\",\"control\":\"key:Q\",\"context\":\"Nowhere\"}}", out error));
            Assert.Contains("Unknown override context", error);
            Assert.False(target.ApplyOverrides(defaultsMap,
                "{\"0\":{\"action\":\"Jump\",\"control\":\"key:Q\",\"context\":\"Gameplay\",\"scale\":\"nope\"}}",
                out error));
            Assert.Contains("Invalid scale", error);

            string unordered =
                "{ \"10\" : { \"action\" : \"Jump\", \"control\" : \"KEY:Space\" }, " +
                "\"2\" : { \"action\" : \"Fire\", \"control\" : \"pad:0:button:2\", " +
                "\"context\" : \"Gameplay\", \"scale\" : 0.5 } }";
            Assert.True(target.ApplyOverrides(defaultsMap, unordered, out error), error);
            Assert.Equal(string.Empty, error);
            Assert.Equal(2, target.Bindings.Count);
            Assert.Equal("Fire", target.Bindings[0].Action);
            Assert.Equal("pad:0:button:2", target.Bindings[0].Control);
            Assert.Equal(InputContext.DefaultName, target.Bindings[0].Context);
            Assert.Equal(0.5f, target.Bindings[0].Scale);
            Assert.Equal("Jump", target.Bindings[1].Action);
            Assert.Equal("key:Space", target.Bindings[1].Control);
            Assert.Equal(1f, target.Bindings[1].Scale);

            InputActionMap quoted = new InputActionMap();
            quoted.DefineAction("A\"B\\C", InputActionKind.Digital);
            quoted.AddContext("Ctx\"1", 1);
            quoted.AddBinding("A\"B\\C", "key:Q", "Ctx\"1", 1.25f);
            string quotedJson = quoted.SerializeOverrides(quoted);
            Assert.Contains("\\\"", quotedJson);
            Assert.Contains("\\\\", quotedJson);
            InputActionMap quotedLoaded = quoted.Clone();
            Assert.True(quotedLoaded.ApplyOverrides(quoted, quotedJson, out error), error);
            Assert.Single(quotedLoaded.Bindings);
            Assert.Equal("A\"B\\C", quotedLoaded.Bindings[0].Action);
            Assert.Equal("Ctx\"1", quotedLoaded.Bindings[0].Context);
            Assert.Equal(1.25f, quotedLoaded.Bindings[0].Scale);
        }

        /// <summary>
        /// Tests that input coverage raw state tick state and viewport edges
        /// </summary>
        [Fact]
        public void InputCoverage_RawStateTickStateAndViewportEdges()
        {
            InputRawState raw = new InputRawState();
            Assert.True(raw.HasFocus);
            Assert.Equal(string.Empty, raw.Text);
            raw.Set(null, 1f);
            raw.Set("   ", 1f);
            raw.Set("key:A", 0.0001f);
            Assert.Empty(raw.Controls);

            raw.Set("key:A", 2f);
            Assert.Equal(1f, raw.Strength("key:A"));
            Assert.True(raw.IsHeld("key:A"));
            raw.Set("key:A", 0.5f);
            Assert.Equal(0.5f, raw.Strength("key:A"));
            raw.SetHeld("key:B", true);
            Assert.True(raw.IsHeld("key:B"));
            raw.SetHeld("key:B", false);
            Assert.False(raw.IsHeld("key:B"));
            Assert.False(raw.IsHeld(null));
            Assert.False(raw.IsHeld(string.Empty));
            Assert.Equal(0f, raw.Strength(null));
            Assert.Equal(0f, raw.Strength("Missing"));

            raw.ConnectGamepad(-1);
            Assert.Empty(raw.ConnectedGamepads);
            raw.ConnectGamepad(0);
            raw.ConnectGamepad(2);
            raw.Set("pad:0:button:0", 1f);
            raw.Set("pad:2:axis:0", 1f);
            raw.Set("key:C", 1f);
            raw.DisconnectGamepad(0);
            Assert.False(raw.ConnectedGamepads.Contains(0));
            Assert.False(raw.IsHeld("pad:0:button:0"));
            Assert.True(raw.IsHeld("pad:2:axis:0"));
            Assert.True(raw.IsHeld("key:C"));

            raw.Text = "hello";
            raw.PointerPixel = new Vector2F(10f, 20f);
            raw.PointerDelta = new Vector2F(3f, 4f);
            raw.WheelDelta = 3f;
            raw.LoseFocus();
            Assert.False(raw.HasFocus);
            Assert.Empty(raw.Controls);
            Assert.Equal(default(Vector2F), raw.PointerDelta);
            Assert.Equal(0f, raw.WheelDelta);
            Assert.Equal("hello", raw.Text);
            Assert.Equal(new Vector2F(10f, 20f), raw.PointerPixel);

            raw.HasFocus = true;
            raw.Set("key:A", 0.75f);
            raw.ConnectGamepad(5);
            raw.Text = "abc";
            raw.PointerDelta = new Vector2F(1f, 2f);
            InputRawState clone = raw.Clone();
            Assert.NotSame(raw, clone);
            Assert.Equal(raw.HasFocus, clone.HasFocus);
            Assert.Equal(raw.Text, clone.Text);
            Assert.Equal(raw.PointerPixel, clone.PointerPixel);
            Assert.Equal(raw.PointerDelta, clone.PointerDelta);
            Assert.Equal(raw.WheelDelta, clone.WheelDelta);
            Assert.Equal(0.75f, clone.Strength("key:A"));
            Assert.True(clone.ConnectedGamepads.Contains(5));
            clone.Set("key:A", 0.25f);
            clone.ConnectGamepad(6);
            clone.Text = "changed";
            Assert.Equal(0.75f, raw.Strength("key:A"));
            Assert.False(raw.ConnectedGamepads.Contains(6));
            Assert.Equal("abc", raw.Text);

            InputTickState tick = new InputTickState();
            Assert.Equal(0, tick.Tick);
            Assert.False(tick.IsHeld(null));
            Assert.False(tick.IsHeld(string.Empty));
            Assert.False(tick.IsHeld("Missing"));
            Assert.False(tick.WasPressed("Missing"));
            Assert.False(tick.WasReleased("Missing"));
            Assert.Equal(0f, tick.GetStrength("Missing"));
            Assert.Equal(default(Vector2F), tick.GetVector("Missing"));

            InputViewportMapping mapping = new InputViewportMapping
            {
                DpiScale = 0f,
                ViewportOrigin = new Vector2F(10f, 20f),
                ViewportSize = new Vector2F(100f, 50f),
                WorldOrigin = new Vector2F(5f, 6f),
                WorldSize = new Vector2F(200f, 100f)
            };
            Assert.Equal(new Vector2F(30f, 40f), mapping.PixelToLogical(new Vector2F(30f, 40f)));
            mapping.DpiScale = -2f;
            Assert.Equal(new Vector2F(30f, 40f), mapping.PixelToLogical(new Vector2F(30f, 40f)));
            mapping.DpiScale = 4f;
            Assert.Equal(new Vector2F(10f, 20f), mapping.PixelToLogical(new Vector2F(40f, 80f)));

            Assert.False(mapping.TryLogicalToWorld(new Vector2F(9.9f, 30f), out _));
            Assert.False(mapping.TryLogicalToWorld(new Vector2F(110.1f, 30f), out _));
            Assert.False(mapping.TryLogicalToWorld(new Vector2F(50f, 19.9f), out _));
            Assert.False(mapping.TryLogicalToWorld(new Vector2F(50f, 70.1f), out _));
            Assert.True(mapping.TryLogicalToWorld(new Vector2F(10f, 20f), out Vector2F minWorld));
            Assert.Equal(new Vector2F(5f, 6f), minWorld);
            Assert.True(mapping.TryLogicalToWorld(new Vector2F(110f, 70f), out Vector2F maxWorld));
            Assert.Equal(new Vector2F(205f, 106f), maxWorld);

            mapping.DpiScale = 2f;
            Assert.True(mapping.TryPixelToWorld(new Vector2F(20f, 40f), out Vector2F pixelWorld));
            Assert.Equal(new Vector2F(5f, 6f), pixelWorld);
            Assert.False(mapping.TryPixelToWorld(new Vector2F(0f, 0f), out _));

            mapping.WorldSize = new Vector2F(0f, 0f);
            Vector2F logical = mapping.WorldToLogical(new Vector2F(5f, 6f));
            Assert.Equal(new Vector2F(10f, 20f), logical);
            mapping.CursorHidden = true;
            Assert.True(mapping.CursorHidden);
        }

        /// <summary>
        /// Tests that input coverage scene input actions map switching snapshots modifiers and priority
        /// </summary>
        [Fact]
        public void InputCoverage_SceneInputActionsMapSwitchingSnapshotsModifiersAndPriority()
        {
            SceneInputActions defaultInput = new SceneInputActions();
            Assert.NotNull(defaultInput.Map);
            Assert.True(defaultInput.Map.Actions.ContainsKey("Jump"));
            Assert.NotNull(defaultInput.Current);
            Assert.NotNull(defaultInput.Raw);
            Assert.Equal(0, defaultInput.Tick);
            Assert.Throws<ArgumentNullException>(() => defaultInput.SetActionMap(null));

            InputActionMap custom = new InputActionMap { Name = "Custom" };
            custom.DefineAction("Dash", InputActionKind.Digital);
            custom.AddBinding("Dash", InputControl.Key("E").ToToken());
            defaultInput.SetActionMap(custom);
            Assert.Same(custom, defaultInput.Map);
            InputRawState dashRaw = new InputRawState();
            dashRaw.SetHeld(InputControl.Key("E").ToToken(), true);
            defaultInput.ApplySnapshot(dashRaw);
            defaultInput.BeginTick();
            Assert.True(defaultInput.Current.IsHeld("Dash"));
            Assert.True(defaultInput.Current.WasPressed("Dash"));
            Assert.False(defaultInput.Current.IsHeld("Jump"));
            Assert.Equal(1, defaultInput.Tick);

            SceneInputActions input = new SceneInputActions(InputActionMap.CreateDefault());
            InputRawState raw = new InputRawState();
            raw.SetHeld(InputControl.Key("Space").ToToken(), true);
            raw.SetHeld(InputControl.Key("D").ToToken(), true);
            input.ApplySnapshot(raw);
            input.BeginTick();
            Assert.True(input.Current.IsHeld("Jump"));
            Assert.True(input.Current.IsHeld("Move"));
            Assert.True(input.Current.WasPressed("Jump"));

            InputRawState unfocused = raw.Clone();
            unfocused.HasFocus = false;
            input.ApplySnapshot(unfocused);
            Assert.Equal(2, unfocused.Controls.Count);
            input.BeginTick();
            Assert.False(input.Current.IsHeld("Jump"));
            Assert.False(input.Current.IsHeld("Move"));
            Assert.True(input.Current.WasReleased("Jump"));
            Assert.False(input.Current.WasReleased("Move"));
            Assert.Empty(input.Raw.Controls);
            Assert.False(input.Raw.HasFocus);

            InputRawState held = new InputRawState();
            held.SetHeld(InputControl.Key("Space").ToToken(), true);
            input.ApplySnapshot(held);
            input.BeginTick();
            Assert.True(input.Current.IsHeld("Jump"));
            input.ApplySnapshot(null);
            input.BeginTick();
            Assert.False(input.Current.IsHeld("Jump"));
            Assert.True(input.Current.WasReleased("Jump"));
            Assert.True(input.ConsumeReleased("Jump"));
            Assert.False(input.Current.WasReleased("Jump"));
            Assert.False(input.ConsumeReleased("Jump"));
            Assert.False(input.ConsumePressed(null));
            Assert.False(input.ConsumePressed(string.Empty));
            Assert.False(input.ConsumePressed("Missing"));
            Assert.False(input.ConsumeReleased(null));
            Assert.False(input.ConsumeReleased(string.Empty));
            Assert.True(input.Raw.HasFocus);
            Assert.Empty(input.Raw.Controls);

            input.Reset();
            Assert.Equal(0, input.Tick);
            Assert.Empty(input.Raw.Controls);
            Assert.False(input.Current.IsHeld("Jump"));
            Assert.False(input.Current.WasPressed("Jump"));
            Assert.False(input.Current.WasReleased("Jump"));
            Assert.Equal(0f, input.Current.GetStrength("Jump"));
            Assert.Equal(default(Vector2F), input.Current.GetVector("Move"));
            Assert.False(input.Current.IsHeld(null));
            Assert.False(input.Current.WasPressed(string.Empty));
            Assert.False(input.Current.WasReleased(null));
            Assert.Equal(0f, input.Current.GetStrength(null));
            Assert.Equal(default(Vector2F), input.Current.GetVector(string.Empty));

            InputRawState again = new InputRawState();
            again.SetHeld(InputControl.Key("Space").ToToken(), true);
            input.ApplySnapshot(again);
            input.BeginTick();
            Assert.Equal(1, input.Tick);
            Assert.True(input.Current.WasPressed("Jump"));

            InputActionMap modMap = new InputActionMap();
            modMap.DefineAction("Fire", InputActionKind.Digital);
            modMap.DefineAction("Guard", InputActionKind.Digital);
            modMap.DefineAction("Broken", InputActionKind.Digital);
            modMap.DefineAction("Throttle", InputActionKind.Axis1D);

            InputBinding lowFire = modMap.AddBinding("Fire", InputControl.Key("F").ToToken(), "Low");
            modMap.WithModifier(lowFire, InputControl.Key("Shift"), InputModifierKind.Held);
            modMap.AddBinding("Fire", InputControl.Key("G").ToToken(), "High");

            modMap.AddBinding("Guard", InputControl.Key("H").ToToken(), "AnyCtx");
            InputBinding guardNotHeld = modMap.AddBinding("Guard", InputControl.Key("J").ToToken(), "AnyCtx");
            modMap.WithModifier(guardNotHeld, InputControl.Key("Ctrl"), InputModifierKind.NotHeld);
            InputBinding noContext = modMap.AddBinding("Guard", InputControl.Key("K").ToToken(), "Temp");
            modMap.WithModifier(noContext, InputControl.Key("Alt"), InputModifierKind.Held);

            modMap.AddBinding("Broken", "not-a-token", "AnyCtx");
            InputBinding nullModifiers = modMap.AddBinding("Broken", InputControl.Key("L").ToToken(), "AnyCtx");
            nullModifiers.Modifiers = null;

            modMap.AddBinding("Throttle", InputControl.Key("Q").ToToken(), "Low");
            modMap.AddBinding("Throttle", InputControl.Key("W").ToToken(), "High", scale: -1f);

            // AddBinding refreshes context defaults, so priorities are configured afterward.
            modMap.AddContext("Low", 1, true);
            modMap.AddContext("High", 5, false);
            modMap.AddContext("AnyCtx", 0, true);
            modMap.Contexts.Remove("Temp");

            SceneInputActions modInput = new SceneInputActions(modMap);
            InputRawState modRaw = new InputRawState();
            modRaw.SetHeld(InputControl.Key("F").ToToken(), true);
            modInput.ApplySnapshot(modRaw);
            modInput.BeginTick();
            Assert.False(modInput.Current.IsHeld("Fire"));

            modRaw = new InputRawState();
            modRaw.SetHeld(InputControl.Key("F").ToToken(), true);
            modRaw.SetHeld(InputControl.Key("Shift").ToToken(), true);
            modInput.ApplySnapshot(modRaw);
            modInput.BeginTick();
            Assert.True(modInput.Current.IsHeld("Fire"));

            modRaw = new InputRawState();
            modRaw.SetHeld(InputControl.Key("G").ToToken(), true);
            modInput.ApplySnapshot(modRaw);
            modInput.BeginTick();
            Assert.False(modInput.Current.IsHeld("Fire"));

            modRaw = new InputRawState();
            modRaw.SetHeld(InputControl.Key("Q").ToToken(), true);
            modRaw.SetHeld(InputControl.Key("W").ToToken(), true);
            modInput.ApplySnapshot(modRaw);
            modInput.BeginTick();
            Assert.Equal(1f, modInput.Current.GetVector("Throttle").X, 3);
            Assert.True(modInput.Current.IsHeld("Throttle"));

            modMap.SetContextEnabled("High", true);
            modInput.ApplySnapshot(modRaw);
            modInput.BeginTick();
            Assert.Equal(-1f, modInput.Current.GetVector("Throttle").X, 3);

            modRaw = new InputRawState();
            modRaw.SetHeld(InputControl.Key("G").ToToken(), true);
            modInput.ApplySnapshot(modRaw);
            modInput.BeginTick();
            Assert.True(modInput.Current.IsHeld("Fire"));

            modRaw = new InputRawState();
            modRaw.SetHeld(InputControl.Key("H").ToToken(), true);
            modInput.ApplySnapshot(modRaw);
            modInput.BeginTick();
            Assert.True(modInput.Current.IsHeld("Guard"));

            modRaw = new InputRawState();
            modRaw.SetHeld(InputControl.Key("J").ToToken(), true);
            modInput.ApplySnapshot(modRaw);
            modInput.BeginTick();
            Assert.True(modInput.Current.IsHeld("Guard"));

            modRaw = new InputRawState();
            modRaw.SetHeld(InputControl.Key("J").ToToken(), true);
            modRaw.SetHeld(InputControl.Key("Ctrl").ToToken(), true);
            modInput.ApplySnapshot(modRaw);
            modInput.BeginTick();
            Assert.False(modInput.Current.IsHeld("Guard"));

            modRaw = new InputRawState();
            modRaw.SetHeld(InputControl.Key("K").ToToken(), true);
            modRaw.SetHeld(InputControl.Key("Alt").ToToken(), true);
            modInput.ApplySnapshot(modRaw);
            modInput.BeginTick();
            Assert.False(modInput.Current.IsHeld("Guard"));
            Assert.False(modInput.Current.WasPressed("Guard"));

            modRaw = new InputRawState();
            modRaw.SetHeld("not-a-token", true);
            modInput.ApplySnapshot(modRaw);
            modInput.BeginTick();
            Assert.False(modInput.Current.IsHeld("Broken"));

            modRaw = new InputRawState();
            modRaw.SetHeld(InputControl.Key("L").ToToken(), true);
            modInput.ApplySnapshot(modRaw);
            modInput.BeginTick();
            Assert.True(modInput.Current.IsHeld("Broken"));
        }

        /// <summary>
        /// Tests that input coverage scene input actions deadzones axis bindings and projection
        /// </summary>
        [Fact]
        public void InputCoverage_SceneInputActionsDeadzonesAxisBindingsAndProjection()
        {
            Assert.Equal(default(Vector2F), SceneInputActions.ApplyRadialDeadzone(new Vector2F(0f, 0f), 0.2f));
            Assert.Equal(default(Vector2F),
                SceneInputActions.ApplyRadialDeadzone(new Vector2F(0.19f, 0f), 0.2f));
            Assert.Equal(default(Vector2F),
                SceneInputActions.ApplyRadialDeadzone(new Vector2F(0.00005f, 0f), 0f));
            Vector2F radialHigh = SceneInputActions.ApplyRadialDeadzone(new Vector2F(2f, 0f), 2f);
            Assert.Equal(1f, radialHigh.X, 4);
            Assert.Equal(0f, radialHigh.Y, 4);
            Vector2F radialZeroThreshold =
                SceneInputActions.ApplyRadialDeadzone(new Vector2F(0.5f, 0f), -3f);
            Assert.Equal(0.5f, radialZeroThreshold.X, 4);

            Assert.Equal(0f, SceneInputActions.ApplyAxialDeadzone(0f, 0f));
            Assert.Equal(0f, SceneInputActions.ApplyAxialDeadzone(0.2f, 0.2f));
            Assert.Equal(0f, SceneInputActions.ApplyAxialDeadzone(-0.2f, 0.2f));
            Assert.Equal(0.5f, SceneInputActions.ApplyAxialDeadzone(0.6f, 0.2f), 4);
            Assert.Equal(-0.5f, SceneInputActions.ApplyAxialDeadzone(-0.6f, 0.2f), 4);
            Assert.Equal(1f, SceneInputActions.ApplyAxialDeadzone(5f, 0.5f), 4);
            Assert.Equal(-1f, SceneInputActions.ApplyAxialDeadzone(-5f, 0.5f), 4);
            Assert.Equal(0.5f, SceneInputActions.ApplyAxialDeadzone(0.5f, -1f), 4);
            Assert.Equal(0f, SceneInputActions.ApplyAxialDeadzone(0.99f, 5f));

            InputActionMap axisMap = new InputActionMap();
            axisMap.DefineAction("Steer", InputActionKind.Axis1D);
            axisMap.Settings("Steer").AxialDeadzone = 0f;
            axisMap.Settings("Steer").Sensitivity = 0.5f;
            axisMap.AddBinding("Steer", InputControl.Key("X").ToToken(), scale: 0.5f);
            axisMap.AddBinding("Steer", InputControl.Key("Y").ToToken(), scale: 0.25f);
            axisMap.AddBinding("Steer", InputControl.Key("Z").ToToken(), scale: -0.5f);

            SceneInputActions axisInput = new SceneInputActions(axisMap);
            InputRawState axisRaw = new InputRawState();
            axisRaw.SetHeld(InputControl.Key("X").ToToken(), true);
            axisRaw.SetHeld(InputControl.Key("Y").ToToken(), true);
            axisInput.ApplySnapshot(axisRaw);
            axisInput.BeginTick();
            Assert.Equal(0.375f, axisInput.Current.GetVector("Steer").X, 3);
            Assert.Equal(0f, axisInput.Current.GetVector("Steer").Y);
            Assert.Equal(0.375f, axisInput.Current.GetStrength("Steer"), 3);
            Assert.True(axisInput.Current.IsHeld("Steer"));

            axisRaw = new InputRawState();
            axisRaw.SetHeld(InputControl.Key("Z").ToToken(), true);
            axisInput.ApplySnapshot(axisRaw);
            axisInput.BeginTick();
            Assert.Equal(-0.25f, axisInput.Current.GetVector("Steer").X, 3);
            Assert.Equal(0.25f, axisInput.Current.GetStrength("Steer"), 3);
            Assert.True(axisInput.Current.IsHeld("Steer"));

            axisMap.Settings("Steer").Sensitivity = 4f;
            axisRaw = new InputRawState();
            axisRaw.SetHeld(InputControl.Key("X").ToToken(), true);
            axisInput.ApplySnapshot(axisRaw);
            axisInput.BeginTick();
            Assert.Equal(1f, axisInput.Current.GetVector("Steer").X, 3);
            Assert.Equal(1f, axisInput.Current.GetStrength("Steer"), 3);

            axisMap.Settings("Steer").AxialDeadzone = 0.5f;
            axisMap.Settings("Steer").Sensitivity = 1f;
            axisInput.ApplySnapshot(axisRaw);
            axisInput.BeginTick();
            Assert.Equal(default(Vector2F), axisInput.Current.GetVector("Steer"));
            Assert.Equal(0f, axisInput.Current.GetStrength("Steer"));
            Assert.False(axisInput.Current.IsHeld("Steer"));

            InputActionMap padMap = new InputActionMap();
            padMap.DefineAction("Look", InputActionKind.Axis2D);
            padMap.Settings("Look").Deadzone = 0f;
            padMap.Settings("Look").AxialDeadzone = 0f;
            padMap.Settings("Look").Sensitivity = 1f;
            padMap.AddBinding("Look", InputControl.GamepadAxis(1, 0, 1).ToToken());
            padMap.AddBinding("Look", InputControl.GamepadAxis(1, 1, -1).ToToken());
            padMap.AddBinding("Look", InputControl.GamepadAxis(1, 2, 1).ToToken());
            padMap.DefineAction("ZeroAxis", InputActionKind.Axis2D);
            padMap.Settings("ZeroAxis").Deadzone = 0f;
            padMap.Settings("ZeroAxis").AxialDeadzone = 0f;
            padMap.Settings("ZeroAxis").Sensitivity = 1f;
            padMap.AddBinding("ZeroAxis", InputControl.Key("D").ToToken(), scale: 0f);
            padMap.DefineAction("Tilt", InputActionKind.Axis2D);
            padMap.Settings("Tilt").Deadzone = 0f;
            padMap.Settings("Tilt").AxialDeadzone = 0.5f;
            padMap.Settings("Tilt").Sensitivity = 3f;
            padMap.Settings("Tilt").InvertY = true;
            padMap.AddBinding("Tilt", InputControl.Key("A").ToToken());
            padMap.AddBinding("Tilt", InputControl.Key("Z").ToToken());
            padMap.DefineAction("Dead", InputActionKind.Axis2D);
            padMap.Settings("Dead").Deadzone = 0.5f;
            padMap.Settings("Dead").AxialDeadzone = 0.2f;
            padMap.AddBinding("Dead", InputControl.Key("D").ToToken());

            SceneInputActions padInput = new SceneInputActions(padMap);
            InputRawState padRaw = new InputRawState();
            padRaw.Set(InputControl.GamepadAxis(1, 0, 1).ToToken(), 1f);
            padRaw.Set(InputControl.GamepadAxis(1, 1, -1).ToToken(), 1f);
            padRaw.Set(InputControl.GamepadAxis(1, 2, 1).ToToken(), 1f);
            padInput.ApplySnapshot(padRaw);
            padInput.BeginTick();
            Vector2F look = padInput.Current.GetVector("Look");
            Assert.Equal(0.7071f, look.X, 3);
            Assert.Equal(-0.7071f, look.Y, 3);
            Assert.Equal(1f, padInput.Current.GetStrength("Look"), 3);
            Assert.True(padInput.Current.IsHeld("Look"));

            padRaw = new InputRawState();
            padRaw.Set(InputControl.Key("D").ToToken(), 0.5f);
            padInput.ApplySnapshot(padRaw);
            padInput.BeginTick();
            Assert.Equal(0.5f, padInput.Current.GetVector("ZeroAxis").X, 3);
            Assert.Equal(0.5f, padInput.Current.GetStrength("ZeroAxis"), 3);
            Assert.True(padInput.Current.IsHeld("ZeroAxis"));

            padRaw = new InputRawState();
            padRaw.SetHeld(InputControl.Key("A").ToToken(), true);
            padRaw.SetHeld(InputControl.Key("Z").ToToken(), true);
            padInput.ApplySnapshot(padRaw);
            padInput.BeginTick();
            Vector2F tilt = padInput.Current.GetVector("Tilt");
            Assert.Equal(0.7071f, tilt.X, 3);
            Assert.Equal(-0.7071f, tilt.Y, 3);
            Assert.Equal(1f, padInput.Current.GetStrength("Tilt"), 3);

            padRaw = new InputRawState();
            padRaw.Set(InputControl.Key("D").ToToken(), 0.3f);
            padInput.ApplySnapshot(padRaw);
            padInput.BeginTick();
            Assert.Equal(default(Vector2F), padInput.Current.GetVector("Dead"));
            Assert.Equal(0f, padInput.Current.GetStrength("Dead"));
            Assert.False(padInput.Current.IsHeld("Dead"));

            InputActionMap projectionMap = new InputActionMap();
            projectionMap.DefineAction("Move", InputActionKind.Axis2D);
            projectionMap.DefineAction("Jump", InputActionKind.Digital);
            projectionMap.DefineAction("Action", InputActionKind.Digital);
            projectionMap.DefineAction("Fire", InputActionKind.Digital);
            projectionMap.AddBinding("Move", InputControl.Key("A").ToToken(), scale: -1f);
            projectionMap.AddBinding("Move", InputControl.Key("Z").ToToken());
            projectionMap.AddBinding("Jump", InputControl.Key("Space").ToToken(), deviceId: 2);
            projectionMap.AddBinding("Action", InputControl.Key("E").ToToken());
            projectionMap.AddBinding("Fire", InputControl.MouseButton(0).ToToken());
            SceneInputActions projectionInput = new SceneInputActions(projectionMap);
            InputRawState projectionRaw = new InputRawState();
            projectionRaw.SetHeld(InputControl.Key("A").ToToken(), true);
            projectionRaw.SetHeld(InputControl.Key("Z").ToToken(), true);
            projectionRaw.SetHeld(InputControl.Key("Space").ToToken(), true);
            projectionRaw.SetHeld(InputControl.Key("E").ToToken(), true);
            projectionRaw.SetHeld(InputControl.MouseButton(0).ToToken(), true);
            projectionInput.ApplySnapshot(projectionRaw);
            projectionInput.BeginTick();
            SceneInputState state = projectionInput.ToSceneInputState();
            Assert.True(state.MoveLeft);
            Assert.False(state.MoveRight);
            Assert.False(state.MoveUp);
            Assert.True(state.MoveDown);
            Assert.True(state.Jump);
            Assert.True(state.Action);
            Assert.True(state.Fire);

            projectionMap.Settings("Move").Deadzone = 0f;
            projectionMap.Settings("Move").AxialDeadzone = 0f;
            projectionMap.Settings("Move").Sensitivity = 0.005f;
            projectionRaw = new InputRawState();
            projectionRaw.SetHeld(InputControl.Key("A").ToToken(), true);
            projectionInput.ApplySnapshot(projectionRaw);
            projectionInput.BeginTick();
            state = projectionInput.ToSceneInputState();
            Assert.False(state.MoveLeft);
            Assert.False(state.MoveRight);
            Assert.True(projectionInput.Current.IsHeld("Move"));
        }

        /// <summary>
        /// Tests that timeline coverage track evaluation interpolation and timeline validation
        /// </summary>
        [Fact]
        public void TimelineCoverage_TrackEvaluationInterpolationAndTimelineValidation()
        {
            SceneAnimationKey key = new SceneAnimationKey
            {
                Time = 1.5f,
                VectorValue = new Vector2F(1f, 2f),
                ColorValue = new Vector4F(0.1f, 0.2f, 0.3f, 0.4f),
                FloatValue = 7f,
                IntValue = 8,
                BoolValue = true,
                Interpolation = SceneAnimationInterpolation.Cubic,
                TangentIn = 3f,
                TangentOut = 4f
            };
            SceneAnimationKey keyClone = key.Clone();
            Assert.NotSame(key, keyClone);
            Assert.Equal(key.Time, keyClone.Time);
            Assert.Equal(key.VectorValue, keyClone.VectorValue);
            Assert.Equal(key.ColorValue.X, keyClone.ColorValue.X);
            Assert.Equal(key.ColorValue.Y, keyClone.ColorValue.Y);
            Assert.Equal(key.ColorValue.Z, keyClone.ColorValue.Z);
            Assert.Equal(key.ColorValue.W, keyClone.ColorValue.W);
            Assert.Equal(key.FloatValue, keyClone.FloatValue);
            Assert.Equal(key.IntValue, keyClone.IntValue);
            Assert.Equal(key.BoolValue, keyClone.BoolValue);
            Assert.Equal(key.Interpolation, keyClone.Interpolation);
            Assert.Equal(key.TangentIn, keyClone.TangentIn);
            Assert.Equal(key.TangentOut, keyClone.TangentOut);

            SceneAnimationTimelineEvent timelineEvent = new SceneAnimationTimelineEvent
            {
                Time = 2f,
                Name = "Hit",
                StringParameter = "Target",
                FloatParameter = 1.25f,
                AudioClipId = 8
            };
            SceneAnimationTimelineEvent eventClone = timelineEvent.Clone();
            Assert.NotSame(timelineEvent, eventClone);
            Assert.Equal(2f, eventClone.Time);
            Assert.Equal("Hit", eventClone.Name);
            Assert.Equal("Target", eventClone.StringParameter);
            Assert.Equal(1.25f, eventClone.FloatParameter);
            Assert.Equal(8, eventClone.AudioClipId);

            SceneAnimationTrack track = new SceneAnimationTrack
            {
                ObjectId = 1,
                Property = SceneAnimationPropertyKind.Position
            };
            Assert.Null(track.Evaluate(0f));
            Assert.Throws<ArgumentNullException>(() => track.SetKey(null));
            SceneAnimationKey passed = new SceneAnimationKey
            {
                Time = 1f,
                VectorValue = new Vector2F(10f, 10f)
            };
            track.SetKey(passed);
            passed.FloatValue = 999f;
            Assert.Equal(0f, track.Keys[0].FloatValue);
            track.SetKey(new SceneAnimationKey { Time = 0f, VectorValue = new Vector2F(1f, 1f) });
            Assert.Equal(2, track.Keys.Count);
            Assert.Equal(0f, track.Keys[0].Time);
            track.SetKey(new SceneAnimationKey { Time = 0f, VectorValue = new Vector2F(5f, 5f) });
            Assert.Equal(2, track.Keys.Count);
            Assert.Equal(new Vector2F(5f, 5f), track.Evaluate(0f).VectorValue);
            SceneAnimationKey evaluated = track.Evaluate(0f);
            evaluated.VectorValue = new Vector2F(99f, 99f);
            Assert.Equal(new Vector2F(5f, 5f), track.Keys[0].VectorValue);
            Assert.Equal(new Vector2F(5f, 5f), track.Evaluate(-5f).VectorValue);
            Assert.Equal(new Vector2F(10f, 10f), track.Evaluate(5f).VectorValue);

            SceneAnimationTrack manual = new SceneAnimationTrack { Property = SceneAnimationPropertyKind.Position };
            manual.Keys.Add(new SceneAnimationKey { Time = 2f });
            manual.Keys.Add(new SceneAnimationKey { Time = 0f });
            manual.SortKeys();
            Assert.Equal(0f, manual.Keys[0].Time);
            Assert.Equal(2f, manual.Keys[1].Time);

            SceneAnimationTrack tiny = new SceneAnimationTrack { Property = SceneAnimationPropertyKind.Position };
            tiny.Keys.Add(new SceneAnimationKey { Time = 0f, VectorValue = new Vector2F(0f, 0f) });
            tiny.Keys.Add(new SceneAnimationKey { Time = 0.0000005f, VectorValue = new Vector2F(1f, 0f) });
            tiny.Keys.Add(new SceneAnimationKey { Time = 1f, VectorValue = new Vector2F(2f, 0f) });
            SceneAnimationKey tinySample = tiny.Evaluate(0.0000002f);
            Assert.Equal(new Vector2F(1f, 0f), tinySample.VectorValue);
            Assert.Equal(0.0000005f, tinySample.Time);

            SceneAnimationTrack linear = new SceneAnimationTrack { Property = SceneAnimationPropertyKind.Position };
            linear.SetKey(new SceneAnimationKey
            {
                Time = 0f,
                VectorValue = new Vector2F(0f, 0f),
                ColorValue = new Vector4F(0f, 0f, 0f, 0f),
                FloatValue = 0f,
                IntValue = 0,
                BoolValue = false,
                Interpolation = SceneAnimationInterpolation.Linear
            });
            linear.SetKey(new SceneAnimationKey
            {
                Time = 1f,
                VectorValue = new Vector2F(10f, 20f),
                ColorValue = new Vector4F(1f, 0.5f, 0.25f, 0f),
                FloatValue = 10f,
                IntValue = 10,
                BoolValue = true,
                Interpolation = SceneAnimationInterpolation.Linear
            });
            SceneAnimationKey quarter = linear.Evaluate(0.25f);
            Assert.Equal(0.25f, quarter.Time);
            Assert.Equal(2.5f, quarter.VectorValue.X, 3);
            Assert.Equal(5f, quarter.VectorValue.Y, 3);
            Assert.Equal(0.25f, quarter.ColorValue.X, 3);
            Assert.Equal(0.125f, quarter.ColorValue.Y, 3);
            Assert.Equal(0.0625f, quarter.ColorValue.Z, 3);
            Assert.Equal(2.5f, quarter.FloatValue, 3);
            Assert.Equal(0, quarter.IntValue);
            Assert.False(quarter.BoolValue);
            SceneAnimationKey half = linear.Evaluate(0.5f);
            Assert.Equal(5f, half.VectorValue.X, 3);
            Assert.Equal(10f, half.VectorValue.Y, 3);
            Assert.Equal(0.5f, half.ColorValue.X, 3);
            Assert.Equal(0.25f, half.ColorValue.Y, 3);
            Assert.Equal(0.125f, half.ColorValue.Z, 3);
            Assert.Equal(5f, half.FloatValue, 3);
            Assert.Equal(10, half.IntValue);
            Assert.False(half.BoolValue);

            SceneAnimationTrack cubic = new SceneAnimationTrack { Property = SceneAnimationPropertyKind.Position };
            cubic.SetKey(new SceneAnimationKey
            {
                Time = 0f,
                VectorValue = new Vector2F(0f, 0f),
                ColorValue = new Vector4F(0f, 0f, 0f, 0f),
                FloatValue = 0f,
                IntValue = 3,
                BoolValue = true,
                Interpolation = SceneAnimationInterpolation.Cubic,
                TangentOut = 2f
            });
            cubic.SetKey(new SceneAnimationKey
            {
                Time = 1f,
                VectorValue = new Vector2F(10f, 10f),
                ColorValue = new Vector4F(1f, 1f, 1f, 1f),
                FloatValue = 10f,
                IntValue = 7,
                BoolValue = false,
                Interpolation = SceneAnimationInterpolation.Cubic,
                TangentIn = 4f
            });
            SceneAnimationKey cubicHalf = cubic.Evaluate(0.5f);
            Assert.Equal(0.5f, cubicHalf.Time);
            Assert.Equal(4.75f, cubicHalf.VectorValue.X, 3);
            Assert.Equal(4.75f, cubicHalf.VectorValue.Y, 3);
            Assert.Equal(0.25f, cubicHalf.ColorValue.X, 3);
            Assert.Equal(0.25f, cubicHalf.ColorValue.Y, 3);
            Assert.Equal(0.25f, cubicHalf.ColorValue.Z, 3);
            Assert.Equal(0.25f, cubicHalf.ColorValue.W, 3);
            Assert.Equal(4.75f, cubicHalf.FloatValue, 3);
            Assert.Equal(3, cubicHalf.IntValue);
            Assert.True(cubicHalf.BoolValue);

            SceneAnimationTrack step = new SceneAnimationTrack { Property = SceneAnimationPropertyKind.Position };
            step.SetKey(new SceneAnimationKey
            {
                Time = 0f,
                VectorValue = new Vector2F(1f, 2f),
                FloatValue = 7f,
                Interpolation = SceneAnimationInterpolation.Step
            });
            step.SetKey(new SceneAnimationKey
            {
                Time = 1f,
                VectorValue = new Vector2F(9f, 9f),
                FloatValue = 20f,
                Interpolation = SceneAnimationInterpolation.Linear
            });
            SceneAnimationKey stepHalf = step.Evaluate(0.5f);
            Assert.Equal(0.5f, stepHalf.Time);
            Assert.Equal(new Vector2F(1f, 2f), stepHalf.VectorValue);
            Assert.Equal(7f, stepHalf.FloatValue);

            SceneAnimationTrack flipX = new SceneAnimationTrack { Property = SceneAnimationPropertyKind.FlipX };
            flipX.SetKey(new SceneAnimationKey { Time = 0f, BoolValue = false });
            flipX.SetKey(new SceneAnimationKey { Time = 1f, BoolValue = true });
            SceneAnimationKey flipXMid = flipX.Evaluate(0.5f);
            Assert.False(flipXMid.BoolValue);
            Assert.Equal(0.5f, flipXMid.Time);

            SceneAnimationTrack flipY = new SceneAnimationTrack { Property = SceneAnimationPropertyKind.FlipY };
            flipY.SetKey(new SceneAnimationKey { Time = 0f, BoolValue = true });
            flipY.SetKey(new SceneAnimationKey { Time = 1f, BoolValue = false });
            Assert.True(flipY.Evaluate(0.5f).BoolValue);

            SceneAnimationTrack single = new SceneAnimationTrack { Property = SceneAnimationPropertyKind.Position };
            single.SetKey(new SceneAnimationKey { Time = 5f, VectorValue = new Vector2F(3f, 4f) });
            SceneAnimationKey singleSample = single.Evaluate(-100f);
            Assert.Equal(5f, singleSample.Time);
            Assert.Equal(3f, singleSample.VectorValue.X);
            Assert.NotSame(single.Keys[0], singleSample);

            SceneAnimationTimeline timeline = new SceneAnimationTimeline { Id = 1, Name = "T" };
            SceneAnimationTrack created = timeline.GetOrCreateTrack(2, SceneAnimationPropertyKind.Scale);
            Assert.Same(created, timeline.GetOrCreateTrack(2, SceneAnimationPropertyKind.Scale));
            Assert.NotSame(created, timeline.GetOrCreateTrack(2, SceneAnimationPropertyKind.Position));
            Assert.Equal(2, timeline.Tracks.Count);

            SceneAnimationTimeline durationTimeline = new SceneAnimationTimeline();
            Assert.Equal(0.001f, durationTimeline.EffectiveDuration, 5);
            durationTimeline.Duration = float.NaN;
            Assert.Equal(0.001f, durationTimeline.EffectiveDuration, 5);
            durationTimeline.Duration = float.PositiveInfinity;
            Assert.Equal(0.001f, durationTimeline.EffectiveDuration, 5);
            durationTimeline.Duration = -3f;
            Assert.Equal(0.001f, durationTimeline.EffectiveDuration, 5);
            durationTimeline.Duration = 0.0001f;
            Assert.Equal(0.001f, durationTimeline.EffectiveDuration, 5);
            durationTimeline.Duration = 2f;
            Assert.Equal(2f, durationTimeline.EffectiveDuration);
            durationTimeline.Duration = 0f;
            durationTimeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.Position)
                .SetKey(new SceneAnimationKey { Time = 1.5f });
            durationTimeline.Events.Add(new SceneAnimationTimelineEvent { Time = 3f });
            Assert.Equal(3f, durationTimeline.EffectiveDuration);
            durationTimeline.Events.Clear();
            Assert.Equal(1.5f, durationTimeline.EffectiveDuration);

            string error;
            SceneAnimationTimeline empty = new SceneAnimationTimeline();
            Assert.False(empty.Validate(out error));
            Assert.Contains("duration", error, StringComparison.OrdinalIgnoreCase);
            SceneAnimationTimeline durationOnly = new SceneAnimationTimeline { Duration = 1f };
            Assert.True(durationOnly.Validate(out error));
            Assert.Equal(string.Empty, error);
            SceneAnimationTimeline nullTrack = new SceneAnimationTimeline { Duration = 1f };
            nullTrack.Tracks.Add(null);
            Assert.False(nullTrack.Validate(out error));
            Assert.Contains("no keys", error, StringComparison.OrdinalIgnoreCase);
            SceneAnimationTimeline emptyTrack = new SceneAnimationTimeline { Duration = 1f };
            emptyTrack.Tracks.Add(new SceneAnimationTrack());
            Assert.False(emptyTrack.Validate(out error));
            Assert.Contains("no keys", error, StringComparison.OrdinalIgnoreCase);
            SceneAnimationTimeline negativeKey = new SceneAnimationTimeline { Duration = 1f };
            negativeKey.GetOrCreateTrack(1, SceneAnimationPropertyKind.Position).Keys
                .Add(new SceneAnimationKey { Time = -0.01f });
            Assert.False(negativeKey.Validate(out error));
            Assert.Contains("outside", error, StringComparison.OrdinalIgnoreCase);
            SceneAnimationTimeline lateKey = new SceneAnimationTimeline { Duration = 1f };
            lateKey.GetOrCreateTrack(1, SceneAnimationPropertyKind.Position).Keys
                .Add(new SceneAnimationKey { Time = 1.01f });
            Assert.False(lateKey.Validate(out error));
            Assert.Contains("outside", error, StringComparison.OrdinalIgnoreCase);
            SceneAnimationTimeline unsorted = new SceneAnimationTimeline { Duration = 1f };
            SceneAnimationTrack unsortedTrack = unsorted.GetOrCreateTrack(1, SceneAnimationPropertyKind.Position);
            unsortedTrack.Keys.Add(new SceneAnimationKey { Time = 0.5f });
            unsortedTrack.Keys.Add(new SceneAnimationKey { Time = 0.25f });
            Assert.False(unsorted.Validate(out error));
            Assert.Contains("sorted", error, StringComparison.OrdinalIgnoreCase);
            SceneAnimationTimeline nullEvent = new SceneAnimationTimeline { Duration = 1f };
            nullEvent.Events.Add(null);
            Assert.False(nullEvent.Validate(out error));
            Assert.Contains("event", error, StringComparison.OrdinalIgnoreCase);
            SceneAnimationTimeline negativeEvent = new SceneAnimationTimeline { Duration = 1f };
            negativeEvent.Events.Add(new SceneAnimationTimelineEvent { Time = -0.1f });
            Assert.False(negativeEvent.Validate(out error));
            Assert.Contains("event", error, StringComparison.OrdinalIgnoreCase);
            SceneAnimationTimeline derivedEvents = new SceneAnimationTimeline();
            derivedEvents.Events.Add(new SceneAnimationTimelineEvent { Time = 0.5f });
            Assert.True(derivedEvents.Validate(out error), error);
            SceneAnimationTimeline tolerance = new SceneAnimationTimeline { Duration = 1f };
            tolerance.GetOrCreateTrack(1, SceneAnimationPropertyKind.Position)
                .Keys.Add(new SceneAnimationKey { Time = 1.0005f });
            tolerance.Events.Add(new SceneAnimationTimelineEvent { Time = 1.0005f });
            Assert.True(tolerance.Validate(out error), error);
        }

        /// <summary>
        /// Tests that timeline coverage mixer cloning and event instances
        /// </summary>
        [Fact]
        public void TimelineCoverage_MixerCloningAndEventInstances()
        {
            Assert.Equal(3f, SceneAnimationMixer.Blend(2f, 6f, 0.25f), 4);
            Assert.Equal(2f, SceneAnimationMixer.Blend(2f, 6f, -1f), 4);
            Assert.Equal(6f, SceneAnimationMixer.Blend(2f, 6f, 2f), 4);
            Vector2F vectorBlend = SceneAnimationMixer.Blend(new Vector2F(0f, 10f), new Vector2F(10f, 20f), 2f);
            Assert.Equal(new Vector2F(10f, 20f), vectorBlend);
            Vector4F colorBlend = SceneAnimationMixer.Blend(
                new Vector4F(0f, 0f, 0f, 0f), new Vector4F(1f, 2f, 3f, 4f), -1f);
            Assert.Equal(0f, colorBlend.X);
            Assert.Equal(0f, colorBlend.W);

            SceneAnimationTrack fromTrack = new SceneAnimationTrack { Property = SceneAnimationPropertyKind.Position };
            fromTrack.SetKey(new SceneAnimationKey
            {
                Time = 0f,
                VectorValue = new Vector2F(0f, 0f),
                ColorValue = new Vector4F(0f, 0f, 0f, 0f),
                FloatValue = 0f,
                IntValue = 1,
                BoolValue = true
            });
            fromTrack.SetKey(new SceneAnimationKey
            {
                Time = 1f,
                VectorValue = new Vector2F(10f, 0f),
                ColorValue = new Vector4F(1f, 1f, 1f, 1f),
                FloatValue = 10f,
                IntValue = 5,
                BoolValue = false
            });
            SceneAnimationTrack toTrack = new SceneAnimationTrack { Property = SceneAnimationPropertyKind.Position };
            toTrack.SetKey(new SceneAnimationKey
            {
                Time = 0f,
                VectorValue = new Vector2F(20f, 40f),
                ColorValue = new Vector4F(1f, 2f, 3f, 4f),
                FloatValue = 20f,
                IntValue = 9,
                BoolValue = false
            });
            toTrack.SetKey(new SceneAnimationKey
            {
                Time = 1f,
                VectorValue = new Vector2F(60f, 80f),
                ColorValue = new Vector4F(2f, 3f, 4f, 5f),
                FloatValue = 60f,
                IntValue = 11,
                BoolValue = true
            });

            Assert.Null(SceneAnimationMixer.Blend(null, null, 0.5f, 0.5f));
            SceneAnimationKey onlyTo = SceneAnimationMixer.Blend(null, toTrack, 0f, 0.2f);
            Assert.NotNull(onlyTo);
            Assert.Equal(new Vector2F(20f, 40f), onlyTo.VectorValue);
            SceneAnimationKey onlyFrom = SceneAnimationMixer.Blend(fromTrack, null, 0f, 0.2f);
            Assert.NotNull(onlyFrom);
            Assert.Equal(new Vector2F(0f, 0f), onlyFrom.VectorValue);
            Assert.NotSame(fromTrack.Keys[0], onlyFrom);

            SceneAnimationKey lowWeight = SceneAnimationMixer.Blend(fromTrack, toTrack, 0f, 0.25f);
            Assert.Equal(0f, lowWeight.Time);
            Assert.Equal(5f, lowWeight.VectorValue.X, 3);
            Assert.Equal(10f, lowWeight.VectorValue.Y, 3);
            Assert.Equal(0.25f, lowWeight.ColorValue.X, 3);
            Assert.Equal(1f, lowWeight.ColorValue.W, 3);
            Assert.Equal(5f, lowWeight.FloatValue, 3);
            Assert.Equal(1, lowWeight.IntValue);
            Assert.True(lowWeight.BoolValue);

            SceneAnimationKey halfWeight = SceneAnimationMixer.Blend(fromTrack, toTrack, 0f, 0.5f);
            Assert.Equal(10f, halfWeight.VectorValue.X, 3);
            Assert.Equal(9, halfWeight.IntValue);
            Assert.False(halfWeight.BoolValue);

            SceneAnimationKey fullWeight = SceneAnimationMixer.Blend(fromTrack, toTrack, 0f, 5f);
            Assert.Equal(new Vector2F(20f, 40f), fullWeight.VectorValue);
            Assert.Equal(9, fullWeight.IntValue);
            Assert.False(fullWeight.BoolValue);

            SceneAnimationTimelineEvent sourceEvent = new SceneAnimationTimelineEvent
            {
                Time = 1.25f,
                Name = "Hit"
            };
            SceneAnimationTimelineEventInstance instance = new SceneAnimationTimelineEventInstance(7, sourceEvent);
            Assert.Equal(7, instance.TimelineId);
            Assert.Same(sourceEvent, instance.Event);
            Assert.Equal("Hit", instance.Name);
            Assert.Equal(1.25f, instance.Time);
            SceneAnimationTimelineEventInstance emptyInstance = new SceneAnimationTimelineEventInstance(9, null);
            Assert.Equal(9, emptyInstance.TimelineId);
            Assert.Null(emptyInstance.Event);
            Assert.Equal(string.Empty, emptyInstance.Name);
            Assert.Equal(0f, emptyInstance.Time);
        }

        /// <summary>
        /// Tests that timeline coverage player registration playback stops and step guards
        /// </summary>
        [Fact]
        public void TimelineCoverage_PlayerRegistrationPlaybackStopsAndStepGuards()
        {
            SceneAnimationTimelinePlayer player = new SceneAnimationTimelinePlayer();
            string error;
            Assert.Null(player.Scene);
            Assert.Equal(0, player.ActiveLayerCount);
            Assert.Equal(0, player.LastEvaluatedTracks);
            Assert.Equal(0, player.LastMissingTargets);
            Assert.False(player.AllowPhysicsTransformOverride);
            Assert.Empty(player.Events);
            Assert.False(player.Register(null, out error));
            Assert.Contains("positive Id", error, StringComparison.OrdinalIgnoreCase);
            Assert.False(player.Register(new SceneAnimationTimeline { Id = 0, Duration = 1f }, out error));
            Assert.Contains("positive Id", error, StringComparison.OrdinalIgnoreCase);
            Assert.False(player.Register(new SceneAnimationTimeline { Id = 1 }, out error));
            Assert.NotEqual(string.Empty, error);
            Assert.Equal(0, player.Play(99));
            Assert.Equal(0, player.ActiveLayerCount);

            SceneAnimationTimeline valid = CreateMoveTimeline(1, 1f, 0f, 100f);
            Assert.True(player.Register(valid, out error));
            Assert.Equal(string.Empty, error);
            int first = player.Play(1);
            int second = player.Play(1);
            Assert.True(first > 0);
            Assert.True(second > 0);
            Assert.NotEqual(first, second);
            Assert.Equal(2, player.ActiveLayerCount);
            Assert.True(player.StopLayer(first));
            Assert.False(player.StopLayer(first));
            Assert.Equal(1, player.ActiveLayerCount);
            Assert.Equal(1, player.Stop(1));
            Assert.Equal(0, player.ActiveLayerCount);
            Assert.Equal(0, player.Stop(1));

            SceneDocument scene = new SceneDocument();
            SceneObject obj = AddTimelineObject(scene, 1);
            player.Scene = scene;
            SceneAnimationTimeline replacement = CreateMoveTimeline(1, 1f, 0f, 200f);
            Assert.True(player.Register(replacement, out error));
            int replacedLayer = player.Play(1);
            Assert.True(replacedLayer > 0);
            player.Step(0.5f);
            Assert.Equal(100f, obj.Position.X, 3);

            SceneAnimationTimelinePlayer nullScenePlayer = new SceneAnimationTimelinePlayer();
            nullScenePlayer.Step(0.5f);
            Assert.Equal(0, nullScenePlayer.LastEvaluatedTracks);
            SceneAnimationTimelinePlayer noLayers = new SceneAnimationTimelinePlayer(scene);
            noLayers.Step(0.5f);
            Assert.Equal(0, noLayers.LastEvaluatedTracks);
            Assert.Equal(0, noLayers.LastMissingTargets);
            Assert.Empty(noLayers.Events);

            SceneDocument guardScene = new SceneDocument();
            SceneObject guardObj = AddTimelineObject(guardScene, 1);
            SceneAnimationTimelinePlayer guardPlayer = new SceneAnimationTimelinePlayer(guardScene);
            Assert.True(guardPlayer.Register(CreateMoveTimeline(2, 1f, 0f, 100f), out error));
            guardPlayer.Play(2);
            guardPlayer.Step(0f);
            guardPlayer.Step(-1f);
            guardPlayer.Step(float.NaN);
            guardPlayer.Step(0.1f, null);
            Assert.Equal(0, guardPlayer.LastEvaluatedTracks);
            Assert.Equal(new Vector2F(5f, 5f), guardObj.Position);
            guardPlayer.Step(0.25f);
            Assert.Equal(25f, guardObj.Position.X, 3);

            SceneDocument weightScene = new SceneDocument();
            SceneObject weightObj = AddTimelineObject(weightScene, 1);
            SceneAnimationTimelinePlayer weightPlayer = new SceneAnimationTimelinePlayer(weightScene);
            Assert.True(weightPlayer.Register(CreateMoveTimeline(3, 1f, 0f, 100f), out error));
            Assert.True(weightPlayer.Play(3, float.NaN) > 0);
            Assert.Equal(1, weightPlayer.ActiveLayerCount);
            weightPlayer.Step(0.5f);
            Assert.Equal(0, weightPlayer.LastEvaluatedTracks);
            Assert.Equal(new Vector2F(5f, 5f), weightObj.Position);
            weightPlayer.Stop(3);
            Assert.True(weightPlayer.Play(3, -2f) > 0);
            weightPlayer.Step(0.5f);
            Assert.Equal(0, weightPlayer.LastEvaluatedTracks);

            SceneDocument startScene = new SceneDocument();
            SceneObject startObj = AddTimelineObject(startScene, 1);
            SceneAnimationTimelinePlayer startPlayer = new SceneAnimationTimelinePlayer(startScene);
            Assert.True(startPlayer.Register(CreateMoveTimeline(4, 1f, 0f, 100f), out error));
            int startLayer = startPlayer.Play(4, 1f, false, null, 5f);
            startPlayer.Step(0.25f);
            Assert.Equal(100f, startObj.Position.X, 3);
            Assert.True(startPlayer.StopLayer(startLayer));
            startPlayer.Play(4, 1f, true, null, 0.25f);
            startPlayer.Step(0.1f);
            Assert.Equal(15f, startObj.Position.X, 3);

            SceneDocument speedScene = new SceneDocument();
            SceneObject speedObj = AddTimelineObject(speedScene, 1);
            SceneAnimationTimeline speedTimeline = CreateMoveTimeline(5, 1f, 0f, 100f);
            speedTimeline.Speed = float.NaN;
            SceneAnimationTimelinePlayer speedPlayer = new SceneAnimationTimelinePlayer(speedScene);
            Assert.True(speedPlayer.Register(speedTimeline, out error));
            speedPlayer.Play(5);
            speedPlayer.Step(0.5f);
            Assert.Equal(50f, speedObj.Position.X, 3);

            SceneDocument infScene = new SceneDocument();
            SceneObject infObj = AddTimelineObject(infScene, 1);
            SceneAnimationTimeline infTimeline = CreateMoveTimeline(6, 1f, 0f, 100f);
            infTimeline.Speed = float.PositiveInfinity;
            SceneAnimationTimelinePlayer infPlayer = new SceneAnimationTimelinePlayer(infScene);
            Assert.True(infPlayer.Register(infTimeline, out error));
            infPlayer.Play(6);
            infPlayer.Step(0.25f);
            Assert.Equal(25f, infObj.Position.X, 3);

            SceneDocument retargetScene = new SceneDocument();
            AddTimelineObject(retargetScene, 7);
            SceneAnimationTimelinePlayer retargetPlayer = new SceneAnimationTimelinePlayer(retargetScene);
            Assert.True(retargetPlayer.Register(CreateMoveTimeline(7, 1f, 0f, 100f), out error));
            Dictionary<int, int> retargetMap = new Dictionary<int, int> { { 1, 7 } };
            retargetPlayer.Play(7, 1f, false, retargetMap);
            retargetMap[1] = 999;
            retargetPlayer.Step(0.5f);
            Assert.Equal(50f, retargetScene.FindObject(7).Position.X, 3);

            SceneDocument clearScene = new SceneDocument();
            AddTimelineObject(clearScene, 1);
            SceneAnimationTimeline clearTimeline = CreateMoveTimeline(8, 1f, 0f, 100f);
            clearTimeline.Events.Add(new SceneAnimationTimelineEvent { Time = 0.5f, Name = "Ping" });
            SceneAnimationTimelinePlayer clearPlayer = new SceneAnimationTimelinePlayer(clearScene);
            Assert.True(clearPlayer.Register(clearTimeline, out error), error);
            clearPlayer.Play(8);
            clearPlayer.Step(0.5f);
            Assert.Single(clearPlayer.Events);
            clearPlayer.Clear();
            Assert.Equal(0, clearPlayer.ActiveLayerCount);
            Assert.Empty(clearPlayer.Events);
        }

        /// <summary>
        /// Tests that timeline coverage player properties physics retarget and weighted layers
        /// </summary>
        [Fact]
        public void TimelineCoverage_PlayerPropertiesPhysicsRetargetAndWeightedLayers()
        {
            SceneDocument scene = new SceneDocument();
            SceneObject obj = AddTimelineObject(scene, 1);
            SceneAnimationTimeline full = CreateAllPropertyTimeline(1);
            SceneAnimationTimelinePlayer player = new SceneAnimationTimelinePlayer(scene);
            string error;
            Assert.True(player.Register(full, out error), error);
            player.Play(1);
            player.Step(0.25f);
            Assert.Equal(25f, obj.Position.X, 3);
            Assert.Equal(12.5f, obj.Position.Y, 3);
            Assert.Equal(22.5f, obj.Rotation, 3);
            Assert.Equal(1.5f, obj.Scale.X, 3);
            Assert.Equal(2f, obj.Scale.Y, 3);
            Assert.Equal(0.25f, obj.Color.X, 3);
            Assert.Equal(0.125f, obj.Color.Y, 3);
            Assert.Equal(0.125f, obj.Color.Z, 3);
            Assert.Equal(0.75f, obj.Color.W, 3);
            Assert.Equal(1, obj.SpriteFrame);
            Assert.False(obj.FlipX);
            Assert.True(obj.FlipY);
            Assert.True(obj.Active);
            Assert.Equal(8, player.LastEvaluatedTracks);
            Assert.Equal(0, player.LastMissingTargets);

            player.Step(0.25f);
            Assert.Equal(50f, obj.Position.X, 3);
            Assert.Equal(25f, obj.Position.Y, 3);
            Assert.Equal(45f, obj.Rotation, 3);
            Assert.Equal(2f, obj.Scale.X, 3);
            Assert.Equal(3f, obj.Scale.Y, 3);
            Assert.Equal(0.5f, obj.Color.X, 3);
            Assert.Equal(0.25f, obj.Color.Y, 3);
            Assert.Equal(0.25f, obj.Color.Z, 3);
            Assert.Equal(0.5f, obj.Color.W, 3);
            Assert.Equal(9, obj.SpriteFrame);
            Assert.True(obj.FlipX);
            Assert.False(obj.FlipY);
            Assert.False(obj.Active);
            Assert.Equal(8, player.LastEvaluatedTracks);

            SceneDocument physicsScene = new SceneDocument();
            SceneObject body = AddTimelineObject(physicsScene, 1, physics: true);
            body.Position = new Vector2F(9f, 9f);
            body.Rotation = 9f;
            body.FlipY = false;
            SceneAnimationTimeline physicsTimeline = CreateAllPropertyTimeline(2);
            SceneAnimationTimelinePlayer physicsPlayer = new SceneAnimationTimelinePlayer(physicsScene);
            Assert.True(physicsPlayer.Register(physicsTimeline, out error), error);
            physicsPlayer.Play(2);
            physicsPlayer.Step(0.25f);
            Assert.Equal(new Vector2F(9f, 9f), body.Position);
            Assert.Equal(9f, body.Rotation);
            Assert.Equal(1.5f, body.Scale.X, 3);
            Assert.Equal(2f, body.Scale.Y, 3);
            Assert.Equal(0.25f, body.Color.X, 3);
            Assert.Equal(1, body.SpriteFrame);
            Assert.True(body.FlipY);
            Assert.True(body.Active);
            Assert.Equal(6, physicsPlayer.LastEvaluatedTracks);
            physicsPlayer.AllowPhysicsTransformOverride = true;
            physicsPlayer.Step(0.25f);
            Assert.Equal(50f, body.Position.X, 3);
            Assert.Equal(25f, body.Position.Y, 3);
            Assert.Equal(45f, body.Rotation, 3);
            Assert.Equal(8, physicsPlayer.LastEvaluatedTracks);

            SceneDocument missingScene = new SceneDocument();
            SceneObject untouched = AddTimelineObject(missingScene, 2);
            SceneAnimationTimelinePlayer missingPlayer = new SceneAnimationTimelinePlayer(missingScene);
            Assert.True(missingPlayer.Register(CreateAllPropertyTimeline(3), out error), error);
            missingPlayer.Play(3, 1f, false, new Dictionary<int, int> { { 1, 99 } });
            missingPlayer.Step(0.25f);
            Assert.Equal(8, missingPlayer.LastMissingTargets);
            Assert.Equal(0, missingPlayer.LastEvaluatedTracks);
            Assert.Equal(new Vector2F(5f, 5f), untouched.Position);
            Assert.Equal(0f, untouched.Rotation);

            SceneDocument emptyTrackScene = new SceneDocument();
            SceneObject emptyTrackObj = AddTimelineObject(emptyTrackScene, 1);
            SceneAnimationTimeline emptyTrackTimeline = CreateMoveTimeline(4, 1f, 0f, 100f);
            SceneAnimationTimelinePlayer emptyTrackPlayer = new SceneAnimationTimelinePlayer(emptyTrackScene);
            Assert.True(emptyTrackPlayer.Register(emptyTrackTimeline, out error), error);
            emptyTrackTimeline.Tracks.Add(new SceneAnimationTrack
            {
                ObjectId = 1,
                Property = SceneAnimationPropertyKind.Rotation
            });
            emptyTrackPlayer.Play(4);
            emptyTrackPlayer.Step(0.5f);
            Assert.Equal(50f, emptyTrackObj.Position.X, 3);
            Assert.Equal(0f, emptyTrackObj.Rotation);
            Assert.Equal(1, emptyTrackPlayer.LastEvaluatedTracks);
            Assert.Equal(0, emptyTrackPlayer.LastMissingTargets);

            SceneAnimationTimeline a = CreateWeightedTimeline(5, 100f, 100f, 100f, 3, false, true, true);
            SceneAnimationTimeline b = CreateWeightedTimeline(6, 200f, 200f, 200f, 8, true, false, false);
            SceneDocument weightedScene = new SceneDocument();
            SceneObject weightedObj = AddTimelineObject(weightedScene, 1);
            SceneAnimationTimelinePlayer weightedPlayer = new SceneAnimationTimelinePlayer(weightedScene);
            Assert.True(weightedPlayer.Register(a, out error), error);
            Assert.True(weightedPlayer.Register(b, out error), error);
            weightedPlayer.Play(5, 0.75f);
            weightedPlayer.Play(6, 0.25f);
            weightedPlayer.Step(0.25f);
            Assert.Equal(31.25f, weightedObj.Rotation, 3);
            Assert.Equal(31.25f, weightedObj.Scale.X, 3);
            Assert.Equal(31.25f, weightedObj.Scale.Y, 3);
            Assert.Equal(31.25f, weightedObj.Color.X, 3);
            Assert.Equal(31.25f, weightedObj.Color.W, 3);
            Assert.Equal(3, weightedObj.SpriteFrame);
            Assert.False(weightedObj.FlipX);
            Assert.True(weightedObj.FlipY);
            Assert.True(weightedObj.Active);

            SceneDocument tieScene = new SceneDocument();
            SceneObject tieObj = AddTimelineObject(tieScene, 1);
            SceneAnimationTimelinePlayer tiePlayer = new SceneAnimationTimelinePlayer(tieScene);
            Assert.True(tiePlayer.Register(a, out error), error);
            Assert.True(tiePlayer.Register(b, out error), error);
            tiePlayer.Play(5, 1f);
            tiePlayer.Play(6, 1f);
            tiePlayer.Step(0.25f);
            Assert.Equal(37.5f, tieObj.Rotation, 3);
            Assert.Equal(8, tieObj.SpriteFrame);
            Assert.True(tieObj.FlipX);
            Assert.False(tieObj.FlipY);
            Assert.False(tieObj.Active);
        }

        /// <summary>
        /// Tests that timeline coverage player events loop ping pong reverse and clone
        /// </summary>
        [Fact]
        public void TimelineCoverage_PlayerEventsLoopPingPongReverseAndClone()
        {
            string error;
            SceneDocument startScene = new SceneDocument();
            AddTimelineObject(startScene, 1);
            SceneAnimationTimeline startTimeline = CreateMoveTimeline(1, 1f, 0f, 100f);
            startTimeline.Events.Add(new SceneAnimationTimelineEvent { Time = 0f, Name = "Start" });
            startTimeline.Events.Add(new SceneAnimationTimelineEvent { Time = 1f, Name = "End" });
            SceneAnimationTimelinePlayer startPlayer = new SceneAnimationTimelinePlayer(startScene);
            Assert.True(startPlayer.Register(startTimeline, out error), error);
            startPlayer.Play(1);
            startPlayer.Step(0.1f);
            Assert.Single(startPlayer.Events);
            Assert.Equal("Start", startPlayer.Events[0].Name);
            SceneAnimationTimelineEventInstance emitted = startPlayer.Events[0];
            Assert.NotSame(startTimeline.Events[0], emitted.Event);
            emitted.Event.Name = "Changed";
            Assert.Equal("Start", startTimeline.Events[0].Name);
            startPlayer.Step(0f);
            Assert.Empty(startPlayer.Events);
            startPlayer.Step(0.1f);
            Assert.Empty(startPlayer.Events);

            SceneDocument reverseScene = new SceneDocument();
            AddTimelineObject(reverseScene, 1);
            SceneAnimationTimeline reverseTimeline = CreateMoveTimeline(2, 1f, 0f, 100f);
            reverseTimeline.Events.Add(new SceneAnimationTimelineEvent { Time = 0.25f, Name = "Quarter" });
            reverseTimeline.Events.Add(new SceneAnimationTimelineEvent { Time = 0.75f, Name = "ThreeQuarter" });
            SceneAnimationTimelinePlayer reversePlayer = new SceneAnimationTimelinePlayer(reverseScene);
            Assert.True(reversePlayer.Register(reverseTimeline, out error), error);
            reversePlayer.Play(2, reverse: true);
            reversePlayer.Step(0.75f);
            Assert.Equal(25f, reverseScene.FindObject(1).Position.X, 3);
            Assert.Equal(2, reversePlayer.Events.Count);
            Assert.Equal("ThreeQuarter", reversePlayer.Events[0].Name);
            Assert.Equal("Quarter", reversePlayer.Events[1].Name);

            SceneDocument endScene = new SceneDocument();
            AddTimelineObject(endScene, 1);
            SceneAnimationTimeline endTimeline = CreateMoveTimeline(3, 1f, 0f, 100f);
            endTimeline.Events.Add(new SceneAnimationTimelineEvent { Time = 1f, Name = "End" });
            SceneAnimationTimelinePlayer endPlayer = new SceneAnimationTimelinePlayer(endScene);
            Assert.True(endPlayer.Register(endTimeline, out error), error);
            endPlayer.Play(3, reverse: true);
            endPlayer.Step(0.25f);
            Assert.Single(endPlayer.Events);
            Assert.Equal("End", endPlayer.Events[0].Name);
            endPlayer.Step(0.25f);
            Assert.Empty(endPlayer.Events);

            SceneDocument wrapScene = new SceneDocument();
            AddTimelineObject(wrapScene, 1);
            SceneAnimationTimeline wrapTimeline = CreateMoveTimeline(4, 1f, 0f, 100f, SceneAnimationLoopMode.Loop);
            wrapTimeline.Events.Add(new SceneAnimationTimelineEvent { Time = 0.4f, Name = "MidWrap" });
            SceneAnimationTimelinePlayer wrapPlayer = new SceneAnimationTimelinePlayer(wrapScene);
            Assert.True(wrapPlayer.Register(wrapTimeline, out error), error);
            wrapPlayer.Play(4, reverse: true, startTime: 0.5f);
            wrapPlayer.Step(0.75f);
            Assert.Equal(75f, wrapScene.FindObject(1).Position.X, 3);
            Assert.Single(wrapPlayer.Events);
            Assert.Equal("MidWrap", wrapPlayer.Events[0].Name);

            SceneDocument pingScene = new SceneDocument();
            AddTimelineObject(pingScene, 1);
            SceneAnimationTimeline pingTimeline =
                CreateMoveTimeline(5, 1f, 0f, 100f, SceneAnimationLoopMode.PingPong);
            pingTimeline.Events.Add(new SceneAnimationTimelineEvent { Time = 0.25f, Name = "Quarter" });
            pingTimeline.Events.Add(new SceneAnimationTimelineEvent { Time = 0.75f, Name = "ThreeQuarter" });
            SceneAnimationTimelinePlayer pingPlayer = new SceneAnimationTimelinePlayer(pingScene);
            Assert.True(pingPlayer.Register(pingTimeline, out error), error);
            pingPlayer.Play(5);
            pingPlayer.Step(1.25f);
            Assert.Equal(75f, pingScene.FindObject(1).Position.X, 3);
            Assert.Equal(3, pingPlayer.Events.Count);
            Assert.Equal("Quarter", pingPlayer.Events[0].Name);
            Assert.Equal("ThreeQuarter", pingPlayer.Events[1].Name);
            Assert.Equal("ThreeQuarter", pingPlayer.Events[2].Name);

            SceneDocument pingBackScene = new SceneDocument();
            AddTimelineObject(pingBackScene, 1);
            SceneAnimationTimeline pingBackTimeline =
                CreateMoveTimeline(6, 1f, 0f, 100f, SceneAnimationLoopMode.PingPong);
            SceneAnimationTimelinePlayer pingBackPlayer = new SceneAnimationTimelinePlayer(pingBackScene);
            Assert.True(pingBackPlayer.Register(pingBackTimeline, out error), error);
            pingBackPlayer.Play(6, reverse: true, startTime: 0.25f);
            pingBackPlayer.Step(0.5f);
            Assert.Equal(25f, pingBackScene.FindObject(1).Position.X, 3);
            Assert.Equal(1, pingBackPlayer.LastEvaluatedTracks);
        }

        /// <summary>
        /// Tests that timeline coverage flipbook edge cases
        /// </summary>
        [Fact]
        public void TimelineCoverage_FlipbookEdgeCases()
        {
            SceneFlipbook empty = new SceneFlipbook();
            Assert.Equal(0f, empty.Duration);
            Assert.Equal(0, empty.Evaluate(0f));
            Assert.Equal(0, empty.Evaluate(5f));

            SceneFlipbook single = new SceneFlipbook { LoopMode = SceneAnimationLoopMode.Once };
            single.Frames.Add(new SceneFlipbookFrame(4, -2f));
            Assert.Equal(0.0001f, single.Duration, 5);
            Assert.Equal(4, single.Evaluate(-5f));
            Assert.Equal(4, single.Evaluate(5f));

            SceneFlipbook loop = new SceneFlipbook { LoopMode = SceneAnimationLoopMode.Loop };
            loop.Frames.Add(new SceneFlipbookFrame(10, 0.1f));
            loop.Frames.Add(new SceneFlipbookFrame(20, 0.2f));
            loop.Frames.Add(new SceneFlipbookFrame(30, 0.1f));
            Assert.Equal(0.4f, loop.Duration, 3);
            Assert.Equal(30, loop.Evaluate(-0.05f));
            Assert.Equal(30, loop.Evaluate(-0.45f));
            Assert.Equal(10, loop.Evaluate(0.4f));
            loop.Reverse = true;
            Assert.Equal(10, loop.Evaluate(0f));
            Assert.Equal(30, loop.Evaluate(0.05f));
            loop.LoopMode = SceneAnimationLoopMode.PingPong;
            Assert.Equal(30, loop.Evaluate(0.05f));
            Assert.Equal(10, loop.Evaluate(0.45f));
            loop.Reverse = false;
            Assert.Equal(30, loop.Evaluate(0.45f));
            loop.LoopMode = SceneAnimationLoopMode.Once;
            Assert.Equal(30, loop.Evaluate(99f));
            Assert.Equal(10, loop.Evaluate(-99f));

            SceneFlipbook variable = new SceneFlipbook { LoopMode = SceneAnimationLoopMode.Once };
            variable.Frames.Add(new SceneFlipbookFrame(1, -1f));
            variable.Frames.Add(new SceneFlipbookFrame(2, 0.2f));
            Assert.Equal(0.2001f, variable.Duration, 4);
            Assert.Equal(1, variable.Evaluate(0.00005f));
            Assert.Equal(2, variable.Evaluate(0.0005f));
        }

        /// <summary>
        /// Tests that animator coverage definitions cloning and initialization validation
        /// </summary>
        [Fact]
        public void AnimatorCoverage_DefinitionsCloningAndInitializationValidation()
        {
            SceneAnimatorParameter parameter = new SceneAnimatorParameter
            {
                Name = "Speed",
                Kind = SceneAnimatorParameterKind.Float,
                BoolValue = true,
                IntValue = 3,
                FloatValue = 1.5f,
                TriggerValue = true
            };
            SceneAnimatorParameter parameterClone = parameter.Clone();
            Assert.NotSame(parameter, parameterClone);
            Assert.Equal(parameter.Name, parameterClone.Name);
            Assert.Equal(parameter.Kind, parameterClone.Kind);
            Assert.Equal(parameter.BoolValue, parameterClone.BoolValue);
            Assert.Equal(parameter.IntValue, parameterClone.IntValue);
            Assert.Equal(parameter.FloatValue, parameterClone.FloatValue);
            Assert.Equal(parameter.TriggerValue, parameterClone.TriggerValue);

            SceneAnimatorCondition condTrue = SceneAnimatorCondition.Bool("Flag", true);
            Assert.Equal("Flag", condTrue.Parameter);
            Assert.Equal(SceneAnimatorConditionMode.If, condTrue.Mode);
            Assert.True(condTrue.BoolValue);
            SceneAnimatorCondition condFalse = SceneAnimatorCondition.Bool("Flag", false);
            Assert.Equal(SceneAnimatorConditionMode.IfNot, condFalse.Mode);
            Assert.False(condFalse.BoolValue);
            SceneAnimatorCondition condCompare =
                SceneAnimatorCondition.Compare("Speed", SceneAnimatorConditionMode.Greater, 2.5f);
            Assert.Equal("Speed", condCompare.Parameter);
            Assert.Equal(SceneAnimatorConditionMode.Greater, condCompare.Mode);
            Assert.Equal(2.5f, condCompare.Threshold);
            SceneAnimatorCondition condTrigger = SceneAnimatorCondition.Trigger("Jump");
            Assert.Equal("Jump", condTrigger.Parameter);
            Assert.Equal(SceneAnimatorConditionMode.If, condTrigger.Mode);
            SceneAnimatorCondition condClone = condCompare.Clone();
            Assert.NotSame(condCompare, condClone);
            Assert.Equal(condCompare.Parameter, condClone.Parameter);
            Assert.Equal(condCompare.Mode, condClone.Mode);
            Assert.Equal(condCompare.BoolValue, condClone.BoolValue);
            Assert.Equal(condCompare.Threshold, condClone.Threshold);
            condClone.Threshold = 9f;
            Assert.Equal(2.5f, condCompare.Threshold);

            SceneAnimatorState state = new SceneAnimatorState
            {
                Name = "Run",
                TimelineId = 4,
                Speed = 2f,
                Length = 3f,
                IsDefault = true
            };
            SceneAnimatorState stateClone = state.Clone();
            Assert.NotSame(state, stateClone);
            Assert.Equal("Run", stateClone.Name);
            Assert.Equal(4, stateClone.TimelineId);
            Assert.Equal(2f, stateClone.Speed);
            Assert.Equal(3f, stateClone.Length);
            Assert.True(stateClone.IsDefault);

            SceneAnimatorTransition transition = new SceneAnimatorTransition
            {
                FromState = "A",
                ToState = "B",
                ExitTime = 0.5f,
                Duration = 0.2f,
                Priority = 3,
                ConsumeTriggers = false,
                AllowSelf = true
            };
            transition.Conditions.Add(condCompare);
            SceneAnimatorTransition transitionClone = transition.Clone();
            Assert.NotSame(transition, transitionClone);
            Assert.Equal("A", transitionClone.FromState);
            Assert.Equal("B", transitionClone.ToState);
            Assert.Equal(0.5f, transitionClone.ExitTime);
            Assert.Equal(0.2f, transitionClone.Duration);
            Assert.Equal(3, transitionClone.Priority);
            Assert.False(transitionClone.ConsumeTriggers);
            Assert.True(transitionClone.AllowSelf);
            Assert.Single(transitionClone.Conditions);
            Assert.NotSame(transition.Conditions[0], transitionClone.Conditions[0]);
            Assert.Equal("Speed", transitionClone.Conditions[0].Parameter);

            SceneAnimatorStateMachine machine = new SceneAnimatorStateMachine();
            Assert.Equal("Animator", machine.Name);
            Assert.Equal(8, machine.MaxTransitionsPerTick);
            Assert.Equal(string.Empty, machine.CurrentState);
            Assert.Equal(string.Empty, machine.PreviousState);
            Assert.Equal(0f, machine.StateTime);
            Assert.Equal(0f, machine.NormalizedTime);
            Assert.Equal(0f, machine.LastTransitionDuration);
            Assert.Equal(1f, machine.LastBlendWeight);
            Assert.Equal(0, machine.LastTransitionsTaken);
            Assert.Equal(0, machine.TotalTransitions);
            Assert.Empty(machine.Diagnostics);
            Assert.Same(machine, machine.AddParameter("Flag", SceneAnimatorParameterKind.Bool, boolDefault: true));
            SceneAnimatorState idle = machine.AddState("Idle", 5, true, 1.5f, -2f);
            Assert.Equal("Idle", idle.Name);
            Assert.Equal(5, idle.TimelineId);
            Assert.True(idle.IsDefault);
            Assert.Equal(1.5f, idle.Speed);
            Assert.Equal(0.0001f, idle.Length, 5);
            Assert.Same(idle, machine.FindState("Idle"));
            Assert.Null(machine.FindState("idle"));
            Assert.Null(machine.FindState(null));
            SceneAnimatorState other = machine.AddState("Other");
            Assert.False(other.IsDefault);
            Assert.Equal(0, other.TimelineId);
            Assert.Equal(1f, other.Length);
            Assert.Equal(1f, other.Speed);
            SceneAnimatorTransition auto = machine.AddTransition("Idle", "Other", priority: 2,
                duration: -3f, exitTime: 0.5f, conditions: (SceneAnimatorCondition[])null);
            Assert.Equal("Idle", auto.FromState);
            Assert.Equal("Other", auto.ToState);
            Assert.Equal(2, auto.Priority);
            Assert.Equal(0f, auto.Duration);
            Assert.Equal(0.5f, auto.ExitTime);
            Assert.Empty(auto.Conditions);

            string error;
            SceneAnimatorStateMachine empty = new SceneAnimatorStateMachine();
            Assert.False(empty.Initialize(out error));
            Assert.Contains("at least one state", error, StringComparison.OrdinalIgnoreCase);

            SceneAnimatorStateMachine badTarget = new SceneAnimatorStateMachine();
            badTarget.AddState("A", isDefault: true);
            badTarget.AddTransition("A", "Missing");
            Assert.False(badTarget.Initialize(out error));
            Assert.Contains("target", error, StringComparison.OrdinalIgnoreCase);

            SceneAnimatorStateMachine badSource = new SceneAnimatorStateMachine();
            badSource.AddState("A", isDefault: true);
            badSource.AddTransition("Ghost", "A");
            Assert.False(badSource.Initialize(out error));
            Assert.Contains("source", error, StringComparison.OrdinalIgnoreCase);

            SceneAnimatorStateMachine badCondition = new SceneAnimatorStateMachine();
            badCondition.AddParameter("Known", SceneAnimatorParameterKind.Bool);
            badCondition.AddState("A", isDefault: true);
            badCondition.AddTransition("A", "A",
                conditions: SceneAnimatorCondition.Bool("Unknown", true));
            Assert.False(badCondition.Initialize(out error));
            Assert.Contains("unknown parameter", error, StringComparison.OrdinalIgnoreCase);

            SceneAnimatorStateMachine defaults = new SceneAnimatorStateMachine();
            defaults.AddParameter("Go", SceneAnimatorParameterKind.Trigger);
            defaults.AddState("First");
            defaults.AddState("Default", isDefault: true);
            defaults.AddState("Other");
            defaults.AddTransition("Default", "Other",
                conditions: SceneAnimatorCondition.Trigger("Go"));
            defaults.AddTransition(SceneAnimatorTransition.AnyState, "First");
            Assert.True(defaults.Initialize(out error), error);
            Assert.Equal("Default", defaults.CurrentState);
            Assert.Equal(string.Empty, defaults.PreviousState);
            Assert.Equal(0f, defaults.StateTime);
            Assert.Equal(0f, defaults.LastTransitionDuration);
            Assert.Equal(1f, defaults.LastBlendWeight);
            Assert.Equal(0, defaults.LastTransitionsTaken);

            SceneAnimatorStateMachine firstDefault = new SceneAnimatorStateMachine();
            firstDefault.AddState("First");
            firstDefault.AddState("Second");
            Assert.True(firstDefault.Initialize(out error), error);
            Assert.Equal("First", firstDefault.CurrentState);

            SceneAnimatorStateMachine reset = new SceneAnimatorStateMachine();
            reset.AddState("A", isDefault: true);
            reset.AddState("B");
            Assert.True(reset.Play("B", 0.5f));
            reset.Update(0.1f);
            Assert.Equal(0.1f, reset.StateTime, 3);
            Assert.True(reset.Initialize(out error), error);
            Assert.Equal("A", reset.CurrentState);
            Assert.Equal(string.Empty, reset.PreviousState);
            Assert.Equal(0f, reset.StateTime);
            Assert.Equal(0f, reset.LastTransitionDuration);
            Assert.Equal(1f, reset.LastBlendWeight);
            Assert.Equal(0, reset.LastTransitionsTaken);
            Assert.Equal(1, reset.TotalTransitions);
        }

        /// <summary>
        /// Tests that animator coverage typed parameters and condition evaluation modes
        /// </summary>
        [Fact]
        public void AnimatorCoverage_TypedParametersAndConditionEvaluationModes()
        {
            SceneAnimatorStateMachine parameters = new SceneAnimatorStateMachine();
            parameters.AddParameter("B", SceneAnimatorParameterKind.Bool, boolDefault: true)
                .AddParameter("I", SceneAnimatorParameterKind.Int, intDefault: 4)
                .AddParameter("F", SceneAnimatorParameterKind.Float, floatDefault: 2.5f)
                .AddParameter("T", SceneAnimatorParameterKind.Trigger);
            Assert.True(parameters.TryGetParameter("B", out SceneAnimatorParameter boolParam));
            Assert.True(parameters.TryGetParameter("I", out SceneAnimatorParameter intParam));
            Assert.True(parameters.TryGetParameter("F", out SceneAnimatorParameter floatParam));
            Assert.True(parameters.TryGetParameter("T", out SceneAnimatorParameter triggerParam));
            Assert.True(boolParam.BoolValue);
            Assert.Equal(4, intParam.IntValue);
            Assert.Equal(2.5f, floatParam.FloatValue);
            Assert.False(triggerParam.TriggerValue);
            Assert.Equal(SceneAnimatorParameterKind.Bool, boolParam.Kind);
            Assert.False(parameters.TryGetParameter(null, out SceneAnimatorParameter missing));
            Assert.False(parameters.TryGetParameter("Missing", out missing));

            Assert.False(parameters.SetBool("I", true));
            Assert.False(parameters.SetInt("F", 1));
            Assert.False(parameters.SetFloat("I", 1f));
            Assert.False(parameters.SetTrigger("F"));
            Assert.False(parameters.SetBool("Missing", true));
            Assert.False(parameters.SetInt("Missing", 1));
            Assert.False(parameters.SetFloat("Missing", 1f));
            Assert.False(parameters.SetTrigger("Missing"));

            Assert.True(parameters.SetBool("B", false));
            Assert.False(boolParam.BoolValue);
            Assert.True(parameters.SetInt("I", -7));
            Assert.Equal(-7, intParam.IntValue);
            Assert.True(parameters.SetFloat("F", 9.5f));
            Assert.Equal(9.5f, floatParam.FloatValue);
            Assert.True(parameters.SetTrigger("T"));
            Assert.True(triggerParam.TriggerValue);

            parameters.AddParameter("B", SceneAnimatorParameterKind.Int, intDefault: 42);
            Assert.True(parameters.TryGetParameter("B", out SceneAnimatorParameter replaced));
            Assert.Equal(SceneAnimatorParameterKind.Int, replaced.Kind);
            Assert.Equal(42, replaced.IntValue);

            SceneAnimatorCondition ifCondition = new SceneAnimatorCondition
            {
                Parameter = "P",
                Mode = SceneAnimatorConditionMode.If
            };
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Trigger, ifCondition, triggerValue: true));
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Trigger, ifCondition, triggerValue: false));
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Bool, ifCondition, boolValue: true));
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Bool, ifCondition, boolValue: false));
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Int, ifCondition, intValue: 1));
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Int, ifCondition, intValue: -1));
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Int, ifCondition, intValue: 0));
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Float, ifCondition, floatValue: 0.001f));
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Float, ifCondition, floatValue: 0.00005f));
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Float, ifCondition, floatValue: -1f));

            SceneAnimatorCondition ifNotCondition = new SceneAnimatorCondition
            {
                Parameter = "P",
                Mode = SceneAnimatorConditionMode.IfNot
            };
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Trigger, ifNotCondition,
                triggerValue: false));
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Trigger, ifNotCondition,
                triggerValue: true));
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Bool, ifNotCondition, boolValue: false));
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Bool, ifNotCondition, boolValue: true));
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Int, ifNotCondition, intValue: 0));
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Int, ifNotCondition, intValue: 5));
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Float, ifNotCondition,
                floatValue: 0.00005f));
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Float, ifNotCondition, floatValue: -1f));
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Float, ifNotCondition, floatValue: 0.5f));

            SceneAnimatorCondition greater = SceneAnimatorCondition.Compare("P",
                SceneAnimatorConditionMode.Greater, 0.5f);
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Float, greater, floatValue: 0.6f));
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Float, greater, floatValue: 0.5f));
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Int, greater, intValue: 1));
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Int, greater, intValue: 0));
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Bool, greater, boolValue: true));
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Bool, greater, boolValue: false));
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Trigger, greater, triggerValue: true));
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Trigger, greater, triggerValue: false));

            SceneAnimatorCondition less = SceneAnimatorCondition.Compare("P",
                SceneAnimatorConditionMode.Less, 0.5f);
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Float, less, floatValue: 0.4f));
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Float, less, floatValue: 0.5f));
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Int, less, intValue: 0));
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Int, less, intValue: 1));
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Bool, less, boolValue: false));
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Bool, less, boolValue: true));
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Trigger, less, triggerValue: false));
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Trigger, less, triggerValue: true));

            SceneAnimatorCondition equalsBoolTrue = new SceneAnimatorCondition
            {
                Parameter = "P",
                Mode = SceneAnimatorConditionMode.Equals,
                BoolValue = true
            };
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Bool, equalsBoolTrue, boolValue: true));
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Bool, equalsBoolTrue, boolValue: false));
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Trigger, equalsBoolTrue,
                triggerValue: true));
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Trigger, equalsBoolTrue,
                triggerValue: false));
            SceneAnimatorCondition equalsBoolFalse = new SceneAnimatorCondition
            {
                Parameter = "P",
                Mode = SceneAnimatorConditionMode.Equals,
                BoolValue = false
            };
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Bool, equalsBoolFalse, boolValue: false));
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Bool, equalsBoolFalse, boolValue: true));
            SceneAnimatorCondition equalsNumeric = new SceneAnimatorCondition
            {
                Parameter = "P",
                Mode = SceneAnimatorConditionMode.Equals,
                Threshold = 5f
            };
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Float, equalsNumeric,
                floatValue: 5.00005f));
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Float, equalsNumeric,
                floatValue: 5.001f));
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Int, equalsNumeric, intValue: 5));
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Int, equalsNumeric, intValue: 4));

            SceneAnimatorCondition notEqualsNumeric = new SceneAnimatorCondition
            {
                Parameter = "P",
                Mode = SceneAnimatorConditionMode.NotEquals,
                Threshold = 5f
            };
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Float, notEqualsNumeric, floatValue: 5f));
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Float, notEqualsNumeric, floatValue: 6f));
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Int, notEqualsNumeric, intValue: 5));
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Int, notEqualsNumeric, intValue: 4));
            SceneAnimatorCondition notEqualsBool = new SceneAnimatorCondition
            {
                Parameter = "P",
                Mode = SceneAnimatorConditionMode.NotEquals,
                BoolValue = true
            };
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Bool, notEqualsBool, boolValue: false));
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Bool, notEqualsBool, boolValue: true));
            Assert.True(AnimatorConditionHolds(SceneAnimatorParameterKind.Trigger, notEqualsBool,
                triggerValue: false));
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Trigger, notEqualsBool,
                triggerValue: true));

            SceneAnimatorCondition invalidMode = new SceneAnimatorCondition
            {
                Parameter = "P",
                Mode = (SceneAnimatorConditionMode)99
            };
            Assert.False(AnimatorConditionHolds(SceneAnimatorParameterKind.Bool, invalidMode, boolValue: true));

            SceneAnimatorStateMachine unknownRuntime = new SceneAnimatorStateMachine();
            unknownRuntime.AddParameter("Known", SceneAnimatorParameterKind.Bool);
            unknownRuntime.AddState("A", isDefault: true);
            unknownRuntime.AddState("B");
            Assert.True(unknownRuntime.Initialize(out string error), error);
            unknownRuntime.AddTransition("A", "B",
                conditions: SceneAnimatorCondition.Bool("Missing", true));
            unknownRuntime.Update(0.1f);
            Assert.Equal("A", unknownRuntime.CurrentState);

            SceneAnimatorStateMachine multiTrigger = new SceneAnimatorStateMachine();
            multiTrigger.AddParameter("T1", SceneAnimatorParameterKind.Trigger)
                .AddParameter("T2", SceneAnimatorParameterKind.Trigger)
                .AddParameter("T3", SceneAnimatorParameterKind.Trigger);
            multiTrigger.AddState("A", isDefault: true);
            multiTrigger.AddState("B");
            multiTrigger.AddTransition("A", "B", conditions: new[]
            {
                SceneAnimatorCondition.Trigger("T1"),
                SceneAnimatorCondition.Trigger("T2")
            });
            Assert.True(multiTrigger.Initialize(out error), error);
            Assert.True(multiTrigger.SetTrigger("T1"));
            Assert.True(multiTrigger.SetTrigger("T2"));
            Assert.True(multiTrigger.SetTrigger("T3"));
            multiTrigger.Update(0.1f);
            Assert.Equal("B", multiTrigger.CurrentState);
            Assert.True(multiTrigger.TryGetParameter("T1", out SceneAnimatorParameter t1));
            Assert.True(multiTrigger.TryGetParameter("T2", out SceneAnimatorParameter t2));
            Assert.True(multiTrigger.TryGetParameter("T3", out SceneAnimatorParameter t3));
            Assert.False(t1.TriggerValue);
            Assert.False(t2.TriggerValue);
            Assert.True(t3.TriggerValue);
        }

        /// <summary>
        /// Tests that animator coverage update play self exit time triggers and priorities
        /// </summary>
        [Fact]
        public void AnimatorCoverage_UpdatePlaySelfExitTimeTriggersAndPriorities()
        {
            SceneAnimatorStateMachine empty = new SceneAnimatorStateMachine();
            Assert.Equal(1f, empty.Update(0.1f));
            Assert.Equal(string.Empty, empty.CurrentState);
            Assert.Contains(empty.Diagnostics, d => d.Contains("at least one state"));

            SceneAnimatorStateMachine auto = new SceneAnimatorStateMachine();
            string error;
            auto.AddParameter("Go", SceneAnimatorParameterKind.Bool);
            auto.AddState("Idle", isDefault: true, speed: float.NaN, length: 2f);
            auto.AddState("Run", length: 1f);
            auto.AddTransition("Idle", "Run", conditions: SceneAnimatorCondition.Bool("Go", true));
            Assert.Equal(1f, auto.Update(0.5f));
            Assert.Equal("Idle", auto.CurrentState);
            Assert.Equal(0.5f, auto.StateTime, 3);
            Assert.Equal(0.25f, auto.NormalizedTime, 3);
            auto.Update(-1f);
            Assert.Equal(0.5f, auto.StateTime, 3);

            SceneAnimatorStateMachine selfSkip = new SceneAnimatorStateMachine();
            selfSkip.AddParameter("Stay", SceneAnimatorParameterKind.Bool, boolDefault: true);
            selfSkip.AddState("A", isDefault: true);
            selfSkip.AddTransition("A", "A", conditions: SceneAnimatorCondition.Bool("Stay", true));
            Assert.True(selfSkip.Initialize(out error), error);
            selfSkip.Update(0.1f);
            Assert.Equal("A", selfSkip.CurrentState);
            Assert.Equal(0, selfSkip.LastTransitionsTaken);
            Assert.Equal(0.1f, selfSkip.StateTime, 3);

            SceneAnimatorStateMachine selfAllow = new SceneAnimatorStateMachine { MaxTransitionsPerTick = 1 };
            selfAllow.AddParameter("Stay", SceneAnimatorParameterKind.Bool, boolDefault: true);
            selfAllow.AddState("A", isDefault: true);
            SceneAnimatorTransition allowTransition = selfAllow.AddTransition("A", "A", duration: 0.4f,
                conditions: SceneAnimatorCondition.Bool("Stay", true));
            allowTransition.AllowSelf = true;
            Assert.True(selfAllow.Initialize(out error), error);
            selfAllow.Update(0.25f);
            Assert.Equal("A", selfAllow.CurrentState);
            Assert.Equal("A", selfAllow.PreviousState);
            Assert.Equal(1, selfAllow.LastTransitionsTaken);
            Assert.Equal(0f, selfAllow.StateTime);
            Assert.Equal(0.4f, selfAllow.LastTransitionDuration);
            Assert.Equal(0f, selfAllow.LastBlendWeight);
            Assert.Contains(selfAllow.Diagnostics, d => d.Contains("guard"));

            SceneAnimatorStateMachine exit = new SceneAnimatorStateMachine();
            exit.AddState("A", isDefault: true, length: 1f);
            exit.AddState("B", length: 1f);
            exit.AddTransition("A", "B", exitTime: 0.5f);
            Assert.True(exit.Initialize(out error), error);
            exit.Update(0.49f);
            Assert.Equal("A", exit.CurrentState);
            exit.Update(0.01f);
            Assert.Equal("B", exit.CurrentState);
            Assert.Equal(1, exit.LastTransitionsTaken);

            SceneAnimatorStateMachine zeroLength = new SceneAnimatorStateMachine();
            zeroLength.AddState("A", isDefault: true, length: 1f);
            zeroLength.AddState("B");
            zeroLength.FindState("A").Length = 0f;
            SceneAnimatorTransition zeroExit = zeroLength.AddTransition("A", "B", exitTime: 0.5f);
            Assert.True(zeroLength.Initialize(out error), error);
            Assert.Equal(0f, zeroLength.NormalizedTime);
            zeroLength.Update(0.2f);
            Assert.Equal("A", zeroLength.CurrentState);
            zeroExit.ExitTime = 0f;
            zeroLength.Update(0.1f);
            Assert.Equal("B", zeroLength.CurrentState);

            SceneAnimatorStateMachine ghost = new SceneAnimatorStateMachine();
            ghost.AddParameter("Go", SceneAnimatorParameterKind.Bool);
            ghost.AddState("A", isDefault: true);
            ghost.AddState("B");
            ghost.AddTransition(SceneAnimatorTransition.AnyState, "B",
                conditions: SceneAnimatorCondition.Bool("Go", true));
            Assert.True(ghost.Initialize(out error), error);
            Assert.True(ghost.SetBool("Go", true));
            ghost.States.RemoveAt(0);
            Assert.Equal(1f, ghost.Update(0.1f));
            Assert.Equal("B", ghost.CurrentState);
            Assert.Equal("A", ghost.PreviousState);
            Assert.Equal(1, ghost.LastTransitionsTaken);

            SceneAnimatorStateMachine play = new SceneAnimatorStateMachine();
            play.AddState("A", isDefault: true);
            play.AddState("B");
            Assert.False(play.Play("Missing"));
            Assert.True(play.Play("A", 0.5f));
            Assert.Equal(string.Empty, play.PreviousState);
            Assert.Equal("A", play.CurrentState);
            Assert.Equal(0.5f, play.LastTransitionDuration);
            Assert.Equal(0f, play.LastBlendWeight);
            Assert.Equal(1, play.TotalTransitions);
            Assert.False(play.Play("A", 0.2f, false));
            Assert.Equal(0.5f, play.LastTransitionDuration);
            Assert.Equal(1, play.TotalTransitions);
            Assert.True(play.Play("B", -2f));
            Assert.Equal("A", play.PreviousState);
            Assert.Equal("B", play.CurrentState);
            Assert.Equal(0f, play.LastTransitionDuration);
            Assert.Equal(1f, play.LastBlendWeight);
            Assert.Equal(2, play.TotalTransitions);
            Assert.True(play.Play("B", 0.25f));
            Assert.Equal("B", play.PreviousState);
            Assert.Equal("B", play.CurrentState);
            Assert.Equal(0.25f, play.LastTransitionDuration);
            Assert.Equal(0f, play.LastBlendWeight);
            Assert.Equal(3, play.TotalTransitions);
            Assert.Equal(0.5f, play.Update(0.125f), 3);
            Assert.Equal(1f, play.Update(0.25f), 3);

            SceneAnimatorStateMachine fade = new SceneAnimatorStateMachine();
            fade.AddParameter("Go", SceneAnimatorParameterKind.Bool);
            fade.AddState("A", isDefault: true, length: 2f);
            fade.AddState("B", length: 1f);
            fade.AddTransition("A", "B", duration: 0.4f,
                conditions: SceneAnimatorCondition.Bool("Go", true));
            Assert.True(fade.Initialize(out error), error);
            Assert.True(fade.SetBool("Go", true));
            Assert.Equal(0f, fade.Update(0.1f));
            Assert.Equal("B", fade.CurrentState);
            Assert.Equal("A", fade.PreviousState);
            Assert.Equal(0.4f, fade.LastTransitionDuration);
            Assert.Equal(0f, fade.LastBlendWeight);
            Assert.Equal(0.5f, fade.Update(0.2f), 3);
            Assert.Equal(1f, fade.Update(0.3f), 3);

            SceneAnimatorStateMachine noConsume = new SceneAnimatorStateMachine { MaxTransitionsPerTick = 1 };
            noConsume.AddParameter("T", SceneAnimatorParameterKind.Trigger);
            noConsume.AddState("A", isDefault: true);
            noConsume.AddState("B");
            SceneAnimatorTransition leave = noConsume.AddTransition("A", "B",
                conditions: SceneAnimatorCondition.Trigger("T"));
            leave.ConsumeTriggers = false;
            noConsume.AddTransition("B", "A", conditions: SceneAnimatorCondition.Trigger("T"));
            Assert.True(noConsume.Initialize(out error), error);
            Assert.True(noConsume.SetTrigger("T"));
            noConsume.Update(0.1f);
            Assert.Equal("B", noConsume.CurrentState);
            Assert.Equal(1, noConsume.LastTransitionsTaken);
            Assert.True(noConsume.TryGetParameter("T", out SceneAnimatorParameter trigger));
            Assert.True(trigger.TriggerValue);
            noConsume.Update(0.1f);
            Assert.Equal("A", noConsume.CurrentState);
            Assert.Equal(1, noConsume.LastTransitionsTaken);
            Assert.False(trigger.TriggerValue);

            SceneAnimatorStateMachine tie = new SceneAnimatorStateMachine();
            tie.AddParameter("Go", SceneAnimatorParameterKind.Bool, boolDefault: true);
            tie.AddState("A", isDefault: true);
            tie.AddState("First");
            tie.AddState("Second");
            tie.AddTransition("A", "First", priority: 3,
                conditions: SceneAnimatorCondition.Bool("Go", true));
            tie.AddTransition("A", "Second", priority: 3,
                conditions: SceneAnimatorCondition.Bool("Go", true));
            Assert.True(tie.Initialize(out error), error);
            tie.Update(0.1f);
            Assert.Equal("First", tie.CurrentState);
        }

        /// <summary>
        /// Tests that animator coverage blend space edge cases
        /// </summary>
        [Fact]
        public void AnimatorCoverage_BlendSpaceEdgeCases()
        {
            SceneAnimatorBlendSample sample = new SceneAnimatorBlendSample
            {
                X = 1f,
                Y = 2f,
                TimelineId = 3
            };
            SceneAnimatorBlendSample sampleClone = sample.Clone();
            Assert.NotSame(sample, sampleClone);
            Assert.Equal(1f, sampleClone.X);
            Assert.Equal(2f, sampleClone.Y);
            Assert.Equal(3, sampleClone.TimelineId);

            SceneAnimatorBlendSpace1D single = new SceneAnimatorBlendSpace1D();
            single.Add(5f, 42);
            List<SceneAnimatorBlendWeight> singleLow = single.Evaluate(-100f);
            Assert.Single(singleLow);
            Assert.Equal(42, singleLow[0].TimelineId);
            Assert.Equal(1f, singleLow[0].Weight);
            Assert.Equal(42, single.Evaluate(100f)[0].TimelineId);
            Assert.Equal(42, single.Evaluate(5f)[0].TimelineId);

            SceneAnimatorBlendSpace1D space = new SceneAnimatorBlendSpace1D();
            space.Add(10f, 2).Add(0f, 1).Add(5f, 3);
            Assert.Equal(0f, space.Samples[0].X);
            Assert.Equal(5f, space.Samples[1].X);
            Assert.Equal(10f, space.Samples[2].X);
            List<SceneAnimatorBlendWeight> middle = space.Evaluate(7.5f);
            Assert.Equal(2, middle.Count);
            Assert.Equal(3, middle[0].TimelineId);
            Assert.Equal(0.5f, middle[0].Weight, 3);
            Assert.Equal(2, middle[1].TimelineId);
            Assert.Equal(0.5f, middle[1].Weight, 3);
            Assert.Single(space.Evaluate(-5f));
            Assert.Equal(1, space.Evaluate(-5f)[0].TimelineId);
            Assert.Single(space.Evaluate(99f));
            Assert.Equal(2, space.Evaluate(99f)[0].TimelineId);
            Assert.Single(space.Evaluate(0f));

            SceneAnimatorBlendSpace1D sameTimeline = new SceneAnimatorBlendSpace1D();
            sameTimeline.Add(0f, 7).Add(10f, 7);
            List<SceneAnimatorBlendWeight> sameWeights = sameTimeline.Evaluate(5f);
            Assert.Single(sameWeights);
            Assert.Equal(7, sameWeights[0].TimelineId);
            Assert.Equal(1f, sameWeights[0].Weight);

            SceneAnimatorBlendSpace2D space2D = new SceneAnimatorBlendSpace2D();
            Assert.Empty(space2D.Evaluate(0f, 0f));
            space2D.Add(2f, 3f, 11);
            List<SceneAnimatorBlendWeight> exact = space2D.Evaluate(2f, 3f);
            Assert.Single(exact);
            Assert.Equal(11, exact[0].TimelineId);
            Assert.Equal(1f, exact[0].Weight);
            List<SceneAnimatorBlendWeight> far = space2D.Evaluate(100f, -50f);
            Assert.Single(far);
            Assert.Equal(11, far[0].TimelineId);
            Assert.Equal(1f, far[0].Weight, 3);

            SceneAnimatorBlendSpace2D filter = new SceneAnimatorBlendSpace2D();
            filter.Add(0f, 0f, 1).Add(100000f, 0f, 2);
            List<SceneAnimatorBlendWeight> filtered = filter.Evaluate(0.01f, 0.01f);
            Assert.Single(filtered);
            Assert.Equal(1, filtered[0].TimelineId);
            Assert.Equal(1f, filtered[0].Weight, 3);

            SceneAnimatorBlendSpace2D nearExact = new SceneAnimatorBlendSpace2D();
            nearExact.Add(0f, 0f, 5).Add(10f, 0f, 6);
            List<SceneAnimatorBlendWeight> nearHit = nearExact.Evaluate(0.000005f, 0f);
            Assert.Single(nearHit);
            Assert.Equal(5, nearHit[0].TimelineId);
            Assert.Equal(1f, nearHit[0].Weight);
        }
    }
}
