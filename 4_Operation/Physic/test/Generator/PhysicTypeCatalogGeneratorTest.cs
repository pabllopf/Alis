// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:PhysicTypeCatalogGeneratorTest.cs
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

using System;
using Alis.Core.Physic.Generator;
using Xunit;

namespace Alis.Core.Physic.Test.Generator
{
    /// <summary>
    ///     Verifies the physics catalog generated at compile time.
    /// </summary>
    public class PhysicTypeCatalogGeneratorTest
    {
        /// <summary>
        ///     Tests that the generated catalog discovers physics type implementations.
        /// </summary>
        [Fact]
        public void PhysicTypeCatalog_ShouldDiscoverPhysicsTypes()
        {
            Assert.Contains(PhysicTypeCatalog.ShapeTypeNames, name => name.EndsWith("TestShape", StringComparison.Ordinal));
            Assert.Contains(PhysicTypeCatalog.JointTypeNames, name => name.EndsWith("TestJoint", StringComparison.Ordinal));
            Assert.Contains(PhysicTypeCatalog.ControllerTypeNames, name => name.EndsWith("TestController", StringComparison.Ordinal));
        }

        /// <summary>
        ///     Tests that the generated catalog exposes core physics enum metadata.
        /// </summary>
        [Fact]
        public void PhysicTypeCatalog_ShouldExposeEnumMetadata()
        {
            Assert.Contains("Circle", PhysicTypeCatalog.ShapeKindNames);
            Assert.Contains("Dynamic", PhysicTypeCatalog.BodyKindNames);
            Assert.NotEmpty(PhysicTypeCatalog.JointKindNames);
            Assert.Equal(PhysicTypeCatalog.ShapeKindNames.Length, PhysicTypeCatalog.ShapeKindValues.Length);
            Assert.Equal(PhysicTypeCatalog.JointKindNames.Length, PhysicTypeCatalog.JointKindValues.Length);
            Assert.Equal(PhysicTypeCatalog.BodyKindNames.Length, PhysicTypeCatalog.BodyKindValues.Length);
        }
    }
}
