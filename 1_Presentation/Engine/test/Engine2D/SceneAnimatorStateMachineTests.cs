using System.Collections.Generic;
using Alis.App.Engine.Engine2D;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for animator state machines, priorities, triggers, blend weights and blend spaces.</summary>
    public class SceneAnimatorStateMachineTests
    {
        /// <summary>
        /// Tests that state machine transitions by parameters trigger and exit time
        /// </summary>
        [Fact]
        public void StateMachine_TransitionsByParametersTriggerAndExitTime()
        {
            SceneAnimatorStateMachine machine = new SceneAnimatorStateMachine();
            machine.AddParameter("Speed", SceneAnimatorParameterKind.Float)
                .AddParameter("Jump", SceneAnimatorParameterKind.Trigger)
                .AddParameter("Grounded", SceneAnimatorParameterKind.Bool, boolDefault: true);
            machine.AddState("Idle", 1, isDefault: true, length: 1f);
            machine.AddState("Run", 2, length: 1f);
            machine.AddState("Jump", 3, length: 0.5f, speed: 2f);
            machine.AddTransition("Idle", "Run", conditions: SceneAnimatorCondition.Compare("Speed", SceneAnimatorConditionMode.Greater, 0.1f));
            machine.AddTransition("Run", "Idle", conditions: SceneAnimatorCondition.Compare("Speed", SceneAnimatorConditionMode.Less, 0.1f));
            machine.AddTransition(SceneAnimatorTransition.AnyState, "Jump", 10, 0.1f, -1f, SceneAnimatorCondition.Trigger("Jump"));
            machine.AddTransition("Jump", "Idle", 5, 0f, 0.9f);
            Assert.True(machine.Initialize(out string error), error);
            Assert.Equal("Idle", machine.CurrentState);

            machine.SetFloat("Speed", 2f);
            machine.Update(0.016f);
            Assert.Equal("Run", machine.CurrentState);
            Assert.Equal(1, machine.LastTransitionsTaken);

            machine.SetTrigger("Jump");
            float blend = machine.Update(0.016f);
            Assert.Equal("Jump", machine.CurrentState);
            Assert.Equal(0.1f, machine.LastTransitionDuration);
            Assert.Equal(0f, blend, 3);
            Assert.True(machine.TryGetParameter("Jump", out SceneAnimatorParameter trigger));
            Assert.False(trigger.TriggerValue); // consumed once

            // Exit time not reached yet: stays in Jump.
            machine.Update(0.1f);
            Assert.Equal("Jump", machine.CurrentState);
            // State time advances 0.1 * speed 2 = 0.2; needs 0.45; two more ticks cross exit time.
            machine.Update(0.1f);
            machine.SetFloat("Speed", 0f);
            machine.Update(0.1f);
            Assert.Equal("Idle", machine.CurrentState);
            Assert.False(machine.TryGetParameter("Missing", out _));
            Assert.False(machine.SetBool("Speed", true));
            Assert.False(machine.SetFloat("Missing", 1f));
            Assert.False(machine.SetTrigger("Grounded"));
        }

        /// <summary>
        /// Tests that state machine priority any state guard and self transition
        /// </summary>
        [Fact]
        public void StateMachine_PriorityAnyStateGuardAndSelfTransition()
        {
            SceneAnimatorStateMachine machine = new SceneAnimatorStateMachine();
            machine.AddParameter("Go", SceneAnimatorParameterKind.Bool);
            machine.AddParameter("High", SceneAnimatorParameterKind.Bool);
            machine.AddState("A", 1, isDefault: true);
            machine.AddState("B", 2);
            machine.AddState("C", 3);
            machine.AddTransition("A", "B", 1, conditions: SceneAnimatorCondition.Bool("Go", true));
            machine.AddTransition("A", "C", 5, conditions: SceneAnimatorCondition.Bool("Go", true));
            machine.AddTransition("A", "A", 99, exitTime: 0f, conditions: SceneAnimatorCondition.Bool("Go", true));
            // The A->A transition does not allow self so it must be skipped; priority 5 C wins.
            Assert.True(machine.Initialize(out string error), error);
            machine.SetBool("Go", true);
            machine.Update(0.016f);
            Assert.Equal("C", machine.CurrentState);

            // Any-state loop: A -> B and B -> A with same trigger condition would churn; guard must cap and diagnose.
            SceneAnimatorStateMachine looping = new SceneAnimatorStateMachine { MaxTransitionsPerTick = 3 };
            looping.AddParameter("Loop", SceneAnimatorParameterKind.Bool, boolDefault: true);
            looping.AddState("One", isDefault: true);
            looping.AddState("Two");
            looping.AddTransition("One", "Two", conditions: SceneAnimatorCondition.Bool("Loop", true));
            looping.AddTransition("Two", "One", conditions: SceneAnimatorCondition.Bool("Loop", true));
            Assert.True(looping.Initialize(out error), error);
            looping.Update(0.016f);
            Assert.Equal(3, looping.LastTransitionsTaken);
            Assert.Contains(looping.Diagnostics, d => d.Contains("guard"));

            Assert.False(machine.Play("Missing"));
            Assert.True(machine.Play("B", 0.25f));
            Assert.Equal("B", machine.CurrentState);
            Assert.Equal(0f, machine.LastBlendWeight);
            machine.Update(0.1f);
            Assert.InRange(machine.LastBlendWeight, 0.39f, 0.41f);
            machine.Update(0.2f);
            Assert.Equal(1f, machine.LastBlendWeight);
        }

        /// <summary>
        /// Tests that blend spaces normalize weights and clamp endpoints
        /// </summary>
        [Fact]
        public void BlendSpaces_NormalizeWeightsAndClampEndpoints()
        {
            SceneAnimatorBlendSpace1D space = new SceneAnimatorBlendSpace1D();
            space.Add(0f, 10).Add(10f, 20);
            List<SceneAnimatorBlendWeight> weights = space.Evaluate(2.5f);
            Assert.Equal(2, weights.Count);
            Assert.Equal(10, weights[0].TimelineId);
            Assert.Equal(0.75f, weights[0].Weight, 3);
            Assert.Equal(20, weights[1].TimelineId);
            Assert.Equal(0.25f, weights[1].Weight, 3);
            Assert.Equal(0.75f + 0.25f, weights[0].Weight + weights[1].Weight, 3);
            Assert.Single(space.Evaluate(-5f));
            Assert.Equal(10, space.Evaluate(-5f)[0].TimelineId);
            Assert.Single(space.Evaluate(99f));
            Assert.Equal(20, space.Evaluate(99f)[0].TimelineId);
            Assert.Empty(new SceneAnimatorBlendSpace1D().Evaluate(0f));

            SceneAnimatorBlendSpace2D space2D = new SceneAnimatorBlendSpace2D();
            space2D.Add(0f, 0f, 1).Add(10f, 0f, 2).Add(0f, 10f, 3);
            List<SceneAnimatorBlendWeight> result = space2D.Evaluate(1f, 1f);
            Assert.NotEmpty(result);
            float total = 0f;
            foreach (SceneAnimatorBlendWeight weight in result)
            {
                total += weight.Weight;
            }

            Assert.Equal(1f, total, 3);
            Assert.True(result[0].Weight > result[1].Weight); // closer to (0,0)
            List<SceneAnimatorBlendWeight> exact = space2D.Evaluate(10f, 0f);
            Assert.Single(exact);
            Assert.Equal(2, exact[0].TimelineId);
            Assert.Equal(1f, exact[0].Weight);
            Assert.Empty(new SceneAnimatorBlendSpace2D().Evaluate(0f, 0f));
        }
    }
}
