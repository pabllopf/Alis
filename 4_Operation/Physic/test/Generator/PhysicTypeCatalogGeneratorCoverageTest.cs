// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:PhysicTypeCatalogGeneratorCoverageTest.cs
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
using System.Collections.Generic;
using System.Linq;
using Alis.Core.Physic.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Alis.Core.Physic.Test.Generator
{
    /// <summary>
    ///     Coverage tests for the generated physics catalog and generator behavior.
    /// </summary>
    public class PhysicTypeCatalogGeneratorCoverageTest
    {
        /// <summary>
        ///     Source declaring the physics base types, enums and fixtures.
        /// </summary>
        private const string Source = @"
namespace Alis.Core.Physic.Collisions.Shapes
{
    public abstract class Shape { }
    public enum ShapeType : long
    {
        Unknown = -1,
        Circle = 0,
        Aliased = 1,
        AnotherAliased = 1,
        Huge = 4294967296
    }
}
namespace Alis.Core.Physic.Dynamics.Joints
{
    public abstract class Joint { }
    public enum JointType { Unknown = 0, Revolute = 1 }
}
namespace Alis.Core.Physic.Dynamics
{
    public enum BodyType { Static = 0, Dynamic = 2 }
}
namespace Alis.Core.Physic.Controllers
{
    public abstract class Controller { }
}
namespace Other.Shapes
{
    public class Shape { }
}
namespace Sample
{
    public class ZShape : Alis.Core.Physic.Collisions.Shapes.Shape { }
    public class BaseShape : Alis.Core.Physic.Collisions.Shapes.Shape { }
    public class LeafShape : BaseShape { }
    public abstract class AbstractShape : Alis.Core.Physic.Collisions.Shapes.Shape { }
    public class FakeShape : Other.Shapes.Shape { }
    public class ZJoint : Alis.Core.Physic.Dynamics.Joints.Joint { }
    public class AJoint : Alis.Core.Physic.Dynamics.Joints.Joint { }
    public class ControllerImpl : Alis.Core.Physic.Controllers.Controller { }
    public class Unrelated { }
}
";

        /// <summary>
        ///     Verifies the compile-time physics catalog arrays are initialized and aligned.
        /// </summary>
        [Fact]
        public void PhysicTypeCatalog_ShouldExposeAlignedEnumArrays()
        {
            Assert.NotNull(PhysicTypeCatalog.ShapeTypeNames);
            Assert.NotNull(PhysicTypeCatalog.JointTypeNames);
            Assert.NotNull(PhysicTypeCatalog.ControllerTypeNames);
            Assert.NotNull(PhysicTypeCatalog.ShapeKindNames);
            Assert.NotNull(PhysicTypeCatalog.ShapeKindValues);
            Assert.NotNull(PhysicTypeCatalog.JointKindNames);
            Assert.NotNull(PhysicTypeCatalog.JointKindValues);
            Assert.NotNull(PhysicTypeCatalog.BodyKindNames);
            Assert.NotNull(PhysicTypeCatalog.BodyKindValues);
            Assert.Equal(PhysicTypeCatalog.ShapeKindNames.Length, PhysicTypeCatalog.ShapeKindValues.Length);
            Assert.Equal(PhysicTypeCatalog.JointKindNames.Length, PhysicTypeCatalog.JointKindValues.Length);
            Assert.Equal(PhysicTypeCatalog.BodyKindNames.Length, PhysicTypeCatalog.BodyKindValues.Length);
            Assert.Equal(-1, PhysicTypeCatalog.ShapeKindValues[Array.IndexOf(PhysicTypeCatalog.ShapeKindNames, "Unknown")]);
        }

        /// <summary>
        ///     Verifies discovery of direct and indirect subclasses while skipping abstract and unrelated types.
        /// </summary>
        [Fact]
        public void Generate_WithImplementations_ShouldDiscoverSubclassChains()
        {
            GeneratorDriverRunResult result = Run(Source);

            Assert.Empty(result.Diagnostics);
            string text = result.Results[0].GeneratedSources[0].SourceText.ToString();
            int shapeSection = text.IndexOf("ShapeTypeNames", StringComparison.Ordinal);
            Assert.Contains("Sample.BaseShape", text);
            Assert.Contains("Sample.LeafShape", text);
            Assert.Contains("Sample.ZShape", text);
            Assert.Contains("Sample.AJoint", text);
            Assert.Contains("Sample.ZJoint", text);
            Assert.Contains("Sample.ControllerImpl", text);
            Assert.DoesNotContain("AbstractShape", text);
            Assert.DoesNotContain("FakeShape", text);
            Assert.DoesNotContain("Unrelated", text);
            Assert.DoesNotContain("Huge", text);
            Assert.True(text.IndexOf("Sample.BaseShape", shapeSection, StringComparison.Ordinal) < text.IndexOf("Sample.LeafShape", shapeSection, StringComparison.Ordinal));
            int shapeKinds = text.IndexOf("ShapeKindNames", StringComparison.Ordinal);
            Assert.True(text.IndexOf("\"Unknown\"", shapeKinds, StringComparison.Ordinal) < text.IndexOf("\"Circle\"", shapeKinds, StringComparison.Ordinal));
            Assert.True(text.IndexOf("\"Aliased\"", shapeKinds, StringComparison.Ordinal) < text.IndexOf("\"AnotherAliased\"", shapeKinds, StringComparison.Ordinal));
        }

        /// <summary>
        ///     Verifies that missing physics enums report three ALIS0017 diagnostics.
        /// </summary>
        [Fact]
        public void Generate_WithoutEnums_ShouldReportALIS0017ForEachMissingEnum()
        {
            GeneratorDriverRunResult result = Run("namespace Sample { public class Plain { } }");

            List<Diagnostic> diagnostics = result.Diagnostics.Where(diagnostic => diagnostic.Id == "ALIS0017").ToList();
            Assert.Equal(3, diagnostics.Count);
            Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        }

        /// <summary>
        ///     Verifies that non-enum types with expected names report ALIS0017 for each expected enum.
        /// </summary>
        [Fact]
        public void Generate_WithNonEnumMetadataTypes_ShouldReportALIS0017()
        {
            const string source = @"
namespace Alis.Core.Physic.Collisions.Shapes { public class ShapeType { } }
namespace Alis.Core.Physic.Dynamics.Joints { public class JointType { } }
namespace Alis.Core.Physic.Dynamics { public class BodyType { } }";

            GeneratorDriverRunResult result = Run(source);

            Assert.Equal(3, result.Diagnostics.Count(diagnostic => diagnostic.Id == "ALIS0017"));
        }

        /// <summary>
        ///     Verifies deterministic output across repeated runs.
        /// </summary>
        [Fact]
        public void Generate_Twice_ShouldProduceIdenticalSource()
        {
            string first = Run(Source).Results[0].GeneratedSources[0].SourceText.ToString();
            string second = Run(Source).Results[0].GeneratedSources[0].SourceText.ToString();

            Assert.Equal(first, second);
        }

        /// <summary>
        ///     Runs the generator over the supplied source.
        /// </summary>
        /// <param name="source">The source code.</param>
        /// <returns>The generator run result.</returns>
        private static GeneratorDriverRunResult Run(string source)
        {
            SyntaxTree tree = CSharpSyntaxTree.ParseText(source, CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest));
            MetadataReference[] references = AppDomain.CurrentDomain.GetAssemblies()
                .Where(assembly => !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
                .Where(assembly => !assembly.GetName().Name.StartsWith("Alis", StringComparison.Ordinal))
                .Select(assembly => (MetadataReference) MetadataReference.CreateFromFile(assembly.Location))
                .ToArray();
            CSharpCompilation compilation = CSharpCompilation.Create(
                "PhysicGeneratorTestAssembly",
                new[] {tree},
                references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            GeneratorDriver driver = CSharpGeneratorDriver.Create(new PhysicTypeCatalogGenerator().AsSourceGenerator());
            driver = driver.RunGenerators(compilation);
            return driver.GetRunResult();
        }
    }
}
