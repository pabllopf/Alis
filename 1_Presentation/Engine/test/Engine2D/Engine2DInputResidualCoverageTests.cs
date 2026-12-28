using System;
using System.Linq;
using System.Reflection;
using Alis.App.Engine.Engine2D;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Residual coverage for control equality, rebind shifts, overrides validation and malformed JSON.</summary>
    public class Engine2DInputResidualCoverageTests
    {
        /// <summary>
        /// Tests that control operator and settings auto creation
        /// </summary>
        [Fact]
        public void ControlOperatorAndSettingsAutoCreation()
        {
            InputControl a = InputControl.Key("Space");
            InputControl b = InputControl.Key("space");
            InputControl c = InputControl.Key("Enter");
            Assert.True(a == b);
            Assert.False(a != b);
            Assert.False(a == c);

            InputActionMap map = new InputActionMap();
            InputAxisSettings settings = map.Settings("Unregistered");
            Assert.NotNull(settings);
            Assert.Same(settings, map.Settings("Unregistered"));
        }

        /// <summary>
        /// Tests that rebind unsupported token and conflict index shift
        /// </summary>
        [Fact]
        public void Rebind_UnsupportedTokenAndConflictIndexShift()
        {
            InputActionMap map = new InputActionMap();
            map.DefineAction("Jump", InputActionKind.Digital);
            map.AddContext("Gameplay", 0, true);
            map.AddBinding("Jump", InputControl.Key("Q").ToToken(), "Gameplay");
            map.AddBinding("Jump", InputControl.Key("E").ToToken(), "Gameplay");
            Assert.False(map.Rebind("Jump", 1, "not-a-token").Succeeded);
            Assert.False(map.Rebind("Jump", 1, " ").Succeeded);
            InputRebindResult result = map.Rebind("Jump", 1, InputControl.Key("Q").ToToken(),
                InputRebindMode.ReplaceConflicts);
            Assert.True(result.Succeeded, result.Message);
            Assert.Single(map.Bindings);
            Assert.True(InputControl.TryParse(map.Bindings[0].Control, out InputControl parsed));
            Assert.Equal("Q", parsed.Code);
        }

        /// <summary>
        /// Tests that apply overrides covers null empty invalid fields bad scale and malformed json
        /// </summary>
        [Fact]
        public void ApplyOverrides_CoversNullEmptyInvalidFieldsBadScaleAndMalformedJson()
        {
            InputActionMap defaults = InputActionMap.CreateDefault();
            InputActionMap map = new InputActionMap();
            map.DefineAction("Jump", InputActionKind.Digital);
            Assert.Throws<ArgumentNullException>(() => map.ApplyOverrides(null, "{}", out _));
            Assert.True(map.ApplyOverrides(defaults, "{}", out string error), error);
            Assert.True(map.ApplyOverrides(defaults, "{ }", out error), error);
            Assert.True(map.ApplyOverrides(defaults, "  {  }  ", out error), error);

            Assert.False(map.ApplyOverrides(defaults, "{\"x\":\"{}\"}", out error));
            Assert.Contains("ordinal", error);
            string context = defaults.Contexts.ContainsKey("Gameplay") ? "Gameplay" : defaults.Contexts.Keys.First();
            string action = "Jump";
            Assert.False(map.ApplyOverrides(defaults, "{\"0\":{\"action\":\"" + action + "\",\"control\":\"bogus\",\"context\":\"" + context + "\"}}", out error));
            Assert.Contains("Invalid control token", error);
            Assert.False(map.ApplyOverrides(defaults, "{\"0\":{\"action\":\"" + action + "\",\"control\":\"" + InputControl.Key("Q").ToToken() + "\",\"context\":\"NoSuchContext\"}}", out error));
            Assert.Contains("Unknown override context", error);
            Assert.False(map.ApplyOverrides(defaults, "{\"0\":{\"action\":\"" + action + "\",\"control\":\"" + InputControl.Key("Q").ToToken() + "\",\"context\":\"" + context + "\",\"scale\":\"loud\"}}", out error));
            Assert.Contains("Invalid scale", error);

            string valid = " { \"0\" : { \"action\" : \"" + action + "\" , \"control\" : \"" + InputControl.Key("Q").ToToken() +
                           "\" , \"context\" : \"" + context + "\" , \"scale\" : 1.5 } } ";
            Assert.True(map.ApplyOverrides(defaults, valid, out error), error);
            Assert.Single(map.Bindings);

            Assert.False(map.ApplyOverrides(defaults, "not json", out error));
            Assert.False(map.ApplyOverrides(defaults, "{bad", out error));
            Assert.False(map.ApplyOverrides(defaults, "{\"a\":", out error));
            Assert.False(map.ApplyOverrides(defaults, "{\"a\":1,", out error));
            Assert.False(map.ApplyOverrides(defaults, "{\"0\":{\"action\":\"unterminated}}", out error));
            Assert.False(map.ApplyOverrides(defaults, "{\"0\":{\"action\":\"unterminated}", out error));
        }

        /// <summary>
        /// Tests that evaluate binding unknown action returns and parse trailing int fallbacks
        /// </summary>
        [Fact]
        public void EvaluateBinding_UnknownActionReturnsAndParseTrailingIntFallbacks()
        {
            InputActionMap map = new InputActionMap();
            map.Bindings.Add(new InputBinding
            {
                Action = "Ghost", Control = InputControl.Key("A").ToToken(), Context = "Gameplay", Scale = 1f
            });
            InputRawState raw = new InputRawState();
            raw.SetHeld(InputControl.Key("A").ToToken(), true);
            SceneInputActions input = new SceneInputActions(map);
            input.ApplySnapshot(raw);
            input.BeginTick();
            Assert.False(input.Current.IsHeld("Ghost"));

            MethodInfo parse = typeof(SceneInputActions).GetMethod("ParseTrailingInt", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(parse);
            Assert.Equal(-1, (int) parse.Invoke(null, new object[] { "axis" }));
            Assert.Equal(-1, (int) parse.Invoke(null, new object[] { "axis:" }));
        }
    }
}
