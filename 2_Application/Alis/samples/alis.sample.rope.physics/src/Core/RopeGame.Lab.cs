// --------------------------------------------------------------------------
//  File:RopeGame.Lab.cs
//  Alis: ROPEBOUND - Physics Adventure - PHYSICS LAB interaction and stepping
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    /// The rope game class
    /// </summary>
    public sealed partial class RopeGame
    {
        /// <summary>Handles a click in logical screen coordinates while in the Physics Lab.</summary>
        public bool LabClick(float screenX, float screenY, bool rightClick = false)
        {
            if (_screen != RopeScreen.PhysicsLab || !_isLabMode)
            {
                return false;
            }

            Vector2F world = _camera.ScreenToWorld(new Vector2F(screenX, screenY));
            return LabClickWorld(world, rightClick);
        }

        /// <summary>Handles a click in world coordinates while in the Physics Lab.</summary>
        public bool LabClickWorld(Vector2F worldPos, bool rightClick = false)
        {
            if (_screen != RopeScreen.PhysicsLab || !_isLabMode)
            {
                return false;
            }

            bool changed = _lab.Click(worldPos, rightClick);
            if (changed || _lab.HasPendingRopeStart)
            {
                QueueSound("ui_click");
            }

            return changed;
        }

        /// <summary>Selects a Physics Lab tool.</summary>
        public void SelectLabTool(LabTool tool)
        {
            if (_screen != RopeScreen.PhysicsLab || !_isLabMode)
            {
                return;
            }

            _lab.SelectTool(tool);
            QueueSound("ui_click");
        }

        /// <summary>Adjusts a Physics Lab parameter row.</summary>
        public void AdjustLabParameter(int row, float direction)
        {
            if (_screen != RopeScreen.PhysicsLab || !_isLabMode)
            {
                return;
            }

            if (row < 0 || row >= _lab.ParameterCount)
            {
                return;
            }

            _lab.AdjustParameter(row, direction);
            QueueSound("ui_click");
        }

        /// <summary>Toggles lab simulation pause.</summary>
        public void ToggleLabPause()
        {
            if (_screen != RopeScreen.PhysicsLab || !_isLabMode)
            {
                return;
            }

            _lab.Paused = !_lab.Paused;
            ShowNotice(_lab.Paused ? "SIMULATION PAUSED" : "SIMULATION RUNNING", 1.2f);
            QueueSound("ui_click");
        }

        /// <summary>Advances the lab simulation by exactly one fixed step.</summary>
        public bool LabSingleStep()
        {
            if (_screen != RopeScreen.PhysicsLab || !_isLabMode)
            {
                return false;
            }

            _world.Step(RopeConfig.FixedDeltaTime);
            _lab.PostStep(RopeConfig.FixedDeltaTime);
            _effects.Update(RopeConfig.FixedDeltaTime);
            _interpolationAlpha = _lab.Paused ? 1f : 0f;
            return true;
        }

        /// <summary>
        /// Updates the lab frame using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateLabFrame(float dt)
        {
            if (_screen != RopeScreen.PhysicsLab || !_isLabMode)
            {
                return;
            }

            if (!_lab.Paused)
            {
                _accumulator += dt;
                int steps = 0;
                while (_accumulator >= RopeConfig.FixedDeltaTime && steps < RopeConfig.MaxSubSteps)
                {
                    _world.Step(RopeConfig.FixedDeltaTime);
                    _lab.PostStep(RopeConfig.FixedDeltaTime);
                    _accumulator -= RopeConfig.FixedDeltaTime;
                    steps++;
                }

                if (steps == RopeConfig.MaxSubSteps && _accumulator > RopeConfig.FixedDeltaTime)
                {
                    _accumulator = RopeConfig.FixedDeltaTime;
                }

                _interpolationAlpha = Vec.Clamp(_accumulator / RopeConfig.FixedDeltaTime, 0f, 1f);
            }
            else
            {
                _interpolationAlpha = 1f;
            }

            _effects.Update(dt);
            Vector2F center = new Vector2F(RopeConfig.LabWidth * 0.5f, RopeConfig.LabHeight * 0.5f);
            _camera.SnapTo(center);
        }
    }
}
