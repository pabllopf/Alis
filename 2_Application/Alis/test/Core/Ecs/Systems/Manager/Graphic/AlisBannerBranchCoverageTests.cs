// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AlisBannerBranchCoverageTests.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Test.Core.Ecs.Systems.Manager.Graphic
{
    /// <summary>
    ///     Covers the alpha-threshold branches of <see cref="AlisBanner" />.
    /// </summary>
    public class AlisBannerBranchCoverageTests
    {
        /// <summary>
        ///     Verifies a fully transparent background skips the background rectangle while still drawing marks.
        /// </summary>
        [Fact]
        public void Render_WithTransparentBackground_QueuesOnlyImages()
        {
            UiBatch ui = new UiBatch();
            Color background = new Color(10, 20, 30, 0);

            AlisBanner.Render(ui, 1280, 720, 1f, 3f, background, Color.White);

            Assert.Empty(ui.Rects);
            Assert.Equal(2, ui.Images.Count);
        }

        /// <summary>
        ///     Verifies an opacity that rounds both alphas to zero queues no commands.
        /// </summary>
        [Fact]
        public void Render_WhenOpacityRoundsAlphasToZero_QueuesNothing()
        {
            UiBatch ui = new UiBatch();
            float nearEnd = AlisBanner.DefaultDuration - 0.00001f;

            AlisBanner.Render(ui, 1280, 720, nearEnd, 3f, Color.Black, Color.White);

            Assert.Equal(0, ui.Count);
            float opacity = AlisBanner.ResolveOpacity(nearEnd, 3f);
            Assert.InRange(opacity, 0.000001f, 0.001f);
        }
    }
}
