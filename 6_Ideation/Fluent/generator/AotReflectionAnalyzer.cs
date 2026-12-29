// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AotReflectionAnalyzer.cs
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
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

[assembly: InternalsVisibleTo("Alis.Core.Aspect.Fluent.Test")]

namespace Alis.Core.Aspect.Fluent.Generator
{
    /// <summary>
    ///     The aot reflection analyzer class
    /// </summary>
    /// <seealso cref="DiagnosticAnalyzer" />
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public class AotReflectionAnalyzer : DiagnosticAnalyzer
    {
        /// <summary>
        ///     The id reflection api
        /// </summary>
        public const string IdReflectionApi = "ALIS001";

        /// <summary>
        ///     The id emit api
        /// </summary>
        public const string IdEmitApi = "ALIS002";

        /// <summary>
        ///     The id invoke api
        /// </summary>
        public const string IdInvokeApi = "ALIS003";

        /// <summary>
        ///     The id activator api
        /// </summary>
        public const string IdActivatorApi = "ALIS004";

        /// <summary>
        ///     The id type get type
        /// </summary>
        public const string IdTypeGetType = "ALIS005";

        /// <summary>
        ///     The id dynamic
        /// </summary>
        public const string IdDynamic = "ALIS006";

        /// <summary>
        ///     The id serialization
        /// </summary>
        public const string IdSerialization = "ALIS007";

        /// <summary>
        ///     The id expression compile
        /// </summary>
        public const string IdExpressionCompile = "ALIS008";

        /// <summary>
        ///     The id runtime helpers
        /// </summary>
        public const string IdRuntimeHelpers = "ALIS009";

        /// <summary>
        ///     The id unknown reflection
        /// </summary>
        public const string IdUnknownReflection = "ALIS010";

        /// <summary>
        ///     The AOT reflection category
        /// </summary>
        private const string CategoryAotReflection = "AOT/Reflection";

        /// <summary>
        ///     The description
        /// </summary>
        private static readonly DiagnosticDescriptor ReflectionApiRule = new DiagnosticDescriptor(
            IdReflectionApi,
            "Use of System.Reflection (possible AOT issue)",
            "Use of reflection API '{0}' may require additional runtime metadata and can break Publish AOT when reflection is disabled",
            CategoryAotReflection,
            DiagnosticSeverity.Error,
            true,
            "Detects direct uses of System.Reflection that usually require access to metadata that AOT may remove if not preserved.");

        /// <summary>
        ///     The description
        /// </summary>
        private static readonly DiagnosticDescriptor EmitApiRule = new DiagnosticDescriptor(
            IdEmitApi,
            "Use of Reflection.Emit or dynamic IL generation",
            "Dynamic code generation (Reflection.Emit/DynamicMethod/AssemblyBuilder) is not supported under AOT, usage detected: '{0}'",
            "AOT/CodeGen",
            DiagnosticSeverity.Error,
            true,
            "Detects dynamic code generation APIs that do not work in pure AOT environments.");

        /// <summary>
        ///     The is enabled by default
        /// </summary>
        private static readonly DiagnosticDescriptor InvokeApiRule = new DiagnosticDescriptor(
            IdInvokeApi,
            "Invocation via MethodInfo.Invoke / PropertyInfo.GetValue",
            "Dynamic invocation '{0}' depends on runtime metadata and is not compatible with reflection disabled",
            CategoryAotReflection,
            DiagnosticSeverity.Error,
            true);

        /// <summary>
        ///     The is enabled by default
        /// </summary>
        private static readonly DiagnosticDescriptor ActivatorRule = new DiagnosticDescriptor(
            IdActivatorApi,
            "Use of Activator.CreateInstance / CreateInstanceFrom",
            "Activator.CreateInstance and variants '{0}' require creating types by name and are not compatible if reflection is disabled or required types are not preserved",
            CategoryAotReflection,
            DiagnosticSeverity.Error,
            true);

        /// <summary>
        ///     The is enabled by default
        /// </summary>
        private static readonly DiagnosticDescriptor TypeGetTypeRule = new DiagnosticDescriptor(
            IdTypeGetType,
            "Type.GetType / Assembly.Load",
            "Call to Type.GetType/Assembly.Load '{0}' requires loading types by string which needs metadata not available in AOT if not preserved",
            CategoryAotReflection,
            DiagnosticSeverity.Error,
            true);

        /// <summary>
        ///     The is enabled by default
        /// </summary>
        private static readonly DiagnosticDescriptor DynamicRule = new DiagnosticDescriptor(
            IdDynamic,
            "Use of 'dynamic' or IDynamicMetaObjectProvider",
            "Use of 'dynamic' or IDynamicMetaObjectProvider '{0}' requires runtime binders that AOT may remove",
            "AOT/Dynamic",
            DiagnosticSeverity.Error,
            true);

        /// <summary>
        ///     The is enabled by default
        /// </summary>
        private static readonly DiagnosticDescriptor SerializationRule = new DiagnosticDescriptor(
            IdSerialization,
            "Reflection-based serializer detected",
            "Serializer using reflection by default '{0}' often fails under AOT if required types are not preserved",
            "AOT/Serialization",
            DiagnosticSeverity.Error,
            true);

        /// <summary>
        ///     The is enabled by default
        /// </summary>
        private static readonly DiagnosticDescriptor ExpressionCompileRule = new DiagnosticDescriptor(
            IdExpressionCompile,
            "Expression.Compile() or expression-based code generation",
            "Expression.Compile() generates dynamic IL at runtime and is not supported under AOT, usage detected: '{0}'",
            "AOT/Expression",
            DiagnosticSeverity.Error,
            true);

        /// <summary>
        ///     The is enabled by default
        /// </summary>
        private static readonly DiagnosticDescriptor RuntimeHelpersRule = new DiagnosticDescriptor(
            IdRuntimeHelpers,
            "Use of RuntimeHelpers.PrepareMethod or similar",
            "Use of RuntimeHelpers or eager compilation '{0}' may depend on JIT behavior not available in AOT",
            "AOT/Runtime",
            DiagnosticSeverity.Error,
            true);

        /// <summary>
        ///     The is enabled by default
        /// </summary>
        private static readonly DiagnosticDescriptor UnknownReflectionRule = new DiagnosticDescriptor(
            IdUnknownReflection,
            "Pattern possibly problematic for AOT",
            "Pattern detected that may require runtime reflection: '{0}' review manually for AOT",
            "AOT/ManualReview",
            DiagnosticSeverity.Error,
            true);

        /// <summary> /// Gets the value of the supported diagnostics /// </summary>

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(ReflectionApiRule, EmitApiRule, InvokeApiRule, ActivatorRule, TypeGetTypeRule, DynamicRule, SerializationRule, ExpressionCompileRule, RuntimeHelpersRule, UnknownReflectionRule);

        /// <summary>
        ///     Initializes the context
        /// </summary>
        /// <param name="context">The context</param>
        public override void Initialize(AnalysisContext context)
        {
            // Source generators emit framework integration code (for example System.Text.Json
            // metadata accessors) that is trusted compiler output and is not authored reflection.
            // Analyzing it would flag the generator internals rather than user code.
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();

            context.RegisterOperationAction(AnalyzeInvocation, OperationKind.Invocation);
            context.RegisterOperationAction(AnalyzeObjectCreation, OperationKind.ObjectCreation);
            context.RegisterOperationAction(AnalyzeFieldReference, OperationKind.FieldReference);
            context.RegisterOperationAction(AnalyzePropertyReference, OperationKind.PropertyReference);
            context.RegisterOperationAction(AnalyzeMethodReference, OperationKind.MethodReference);
            context.RegisterOperationAction(AnalyzeConversion, OperationKind.Conversion);

            context.RegisterSyntaxNodeAction(AnalyzeDynamicUsage, SyntaxKind.IdentifierName);
        }

        /// <summary>
        ///     Analyzes the invocation using the specified context
        /// </summary>
        /// <param name="context">The context</param>
        private static void AnalyzeInvocation(OperationAnalysisContext context)
        {
            IInvocationOperation invocation = (IInvocationOperation) context.Operation;
            IMethodSymbol method = invocation.TargetMethod;

            string fullName = method.ContainingType?.ToDisplayString() + "." + method.Name;

            if (IsReflectionType(method.ContainingType))
            {
                if (IsEmitApi(method))
                {
                    Report(context, invocation.Syntax.GetLocation(), EmitApiRule, fullName);
                    return;
                }

                if (IsInvokeApi(method))
                {
                    Report(context, invocation.Syntax.GetLocation(), InvokeApiRule, fullName);
                    return;
                }

                if (IsActivatorApi(method))
                {
                    Report(context, invocation.Syntax.GetLocation(), ActivatorRule, fullName);
                    return;
                }

                if (IsTypeGetTypeApi(method))
                {
                    Report(context, invocation.Syntax.GetLocation(), TypeGetTypeRule, fullName);
                    return;
                }

                Report(context, invocation.Syntax.GetLocation(), ReflectionApiRule, fullName);
                return;
            }

            if ((method.ContainingType?.ToDisplayString() == "System.Linq.Expressions.Expression") && (method.Name == "Compile"))
            {
                Report(context, invocation.Syntax.GetLocation(), ExpressionCompileRule, fullName);
                return;
            }

            if (IsKnownSerializer(method) && !IsSourceGeneratedSerializerInvocation(invocation))
            {
                Report(context, invocation.Syntax.GetLocation(), SerializationRule, fullName);
                return;
            }

            if (method.ContainingType?.ToDisplayString() == "System.Runtime.CompilerServices.RuntimeHelpers")
            {
                Report(context, invocation.Syntax.GetLocation(), RuntimeHelpersRule, fullName);
            }
        }

        /// <summary>
        ///     Analyzes the object creation using the specified context
        /// </summary>
        /// <param name="context">The context</param>
        private static void AnalyzeObjectCreation(OperationAnalysisContext context)
        {
            IObjectCreationOperation creation = (IObjectCreationOperation) context.Operation;
            ITypeSymbol type = creation.Type;
            string fullName = type?.ToDisplayString();
            if (fullName == null)
            {
                return;
            }

            if (fullName.StartsWith("System.Reflection.Emit") || fullName.Contains("DynamicMethod") || fullName.Contains("AssemblyBuilder"))
            {
                Report(context, creation.Syntax.GetLocation(), EmitApiRule, fullName);
                return;
            }

            if (fullName == "System.Runtime.Serialization.Formatters.Binary.BinaryFormatter")
            {
                Report(context, creation.Syntax.GetLocation(), SerializationRule, fullName);
            }
        }

        /// <summary>
        ///     Analyzes the field reference using the specified context
        /// </summary>
        /// <param name="context">The context</param>
        private static void AnalyzeFieldReference(OperationAnalysisContext context)
        {
            IFieldReferenceOperation op = (IFieldReferenceOperation) context.Operation;
            string containing = op.Field.ContainingType?.ToDisplayString();
            string name = containing + "." + op.Field.Name;

            if (IsReflectionType(op.Field.ContainingType))
            {
                Report(context, op.Syntax.GetLocation(), ReflectionApiRule, name);
            }
        }

        /// <summary>
        ///     Analyzes the property reference using the specified context
        /// </summary>
        /// <param name="context">The context</param>
        private static void AnalyzePropertyReference(OperationAnalysisContext context)
        {
            IPropertyReferenceOperation op = (IPropertyReferenceOperation) context.Operation;
            string containing = op.Property.ContainingType?.ToDisplayString();
            string name = containing + "." + op.Property.Name;

            if (IsReflectionType(op.Property.ContainingType) && !IsSafeTypeProperty(op.Property))
            {
                Report(context, op.Syntax.GetLocation(), ReflectionApiRule, name);
            }
        }

        /// <summary>
        ///     Analyzes the method reference using the specified context
        /// </summary>
        /// <param name="context">The context</param>
        private static void AnalyzeMethodReference(OperationAnalysisContext context)
        {
            IMethodReferenceOperation op = (IMethodReferenceOperation) context.Operation;
            string containing = op.Method.ContainingType?.ToDisplayString();
            string name = containing + "." + op.Method.Name;
            if (IsReflectionType(op.Method.ContainingType))
            {
                Report(context, op.Syntax.GetLocation(), ReflectionApiRule, name);
            }
        }

        /// <summary>
        ///     Analyzes the conversion using the specified context
        /// </summary>
        /// <param name="context">The context</param>
        private static void AnalyzeConversion(OperationAnalysisContext context)
        {
            IConversionOperation conv = (IConversionOperation) context.Operation;
            ITypeSymbol target = conv.Type;
            if (target == null)
            {
                return;
            }

            string targetName = target.ToDisplayString();
            if (targetName.Contains("IDynamicMetaObjectProvider") || targetName == "dynamic")
            {
                Report(context, conv.Syntax.GetLocation(), DynamicRule, targetName);
            }
        }

        /// <summary>
        ///     Analyzes the dynamic usage using the specified context
        /// </summary>
        /// <param name="context">The context</param>
        private static void AnalyzeDynamicUsage(SyntaxNodeAnalysisContext context)
        {
            IdentifierNameSyntax id = (IdentifierNameSyntax) context.Node;

            if (string.Equals(id.Identifier.ValueText, "dynamic", StringComparison.Ordinal))
            {
                Report(context, id.GetLocation(), DynamicRule, "dynamic keyword");
                return;
            }
        }

        /// <summary>
        ///     Returns whether a property read on <see cref="System.Type" /> is metadata-safe under
        ///     NativeAOT and does not require reflection metadata lookup.
        /// </summary>
        /// <param name="property">The property symbol.</param>
        /// <returns>True when the property is considered AOT-safe.</returns>
        internal static bool IsSafeTypeProperty(IPropertySymbol property)
        {
            if (property == null)
            {
                return false;
            }

            string containing = property.ContainingType?.ToDisplayString() ?? string.Empty;
            if (!string.Equals(containing, "System.Type", StringComparison.Ordinal))
            {
                return false;
            }

            switch (property.Name)
            {
                case "IsEnum":
                case "IsValueType":
                case "IsInterface":
                case "IsArray":
                case "IsGenericType":
                case "IsGenericTypeDefinition":
                case "IsGenericParameter":
                case "IsClass":
                case "IsAbstract":
                case "IsSealed":
                case "IsPrimitive":
                case "IsByRef":
                case "IsPointer":
                    return true;
                default:
                    return false;
            }
        }


        /// <summary>
        ///     Reports the context
        /// </summary>
        /// <param name="context">The context</param>
        /// <param name="location">The location</param>
        /// <param name="rule">The rule</param>
        /// <param name="args">The args</param>
        private static void Report(OperationAnalysisContext context, Location location, DiagnosticDescriptor rule, params object[] args)
        {
            Diagnostic diag = Diagnostic.Create(rule, location, args);
            context.ReportDiagnostic(diag);
        }

        /// <summary>
        ///     Reports the context
        /// </summary>
        /// <param name="context">The context</param>
        /// <param name="location">The location</param>
        /// <param name="rule">The rule</param>
        /// <param name="args">The args</param>
        private static void Report(SyntaxNodeAnalysisContext context, Location location, DiagnosticDescriptor rule, params object[] args)
        {
            Diagnostic diag = Diagnostic.Create(rule, location, args);
            context.ReportDiagnostic(diag);
        }

        /// <summary>
        ///     Ises the reflection type using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The bool</returns>
        internal static bool IsReflectionType(ITypeSymbol type)
        {
            if (type == null)
            {
                return false;
            }

            string name = type.ToDisplayString();
            if (name.StartsWith("System.Reflection", StringComparison.Ordinal))
            {
                return true;
            }

            return string.Equals(name, "System.Type", StringComparison.Ordinal);
        }

        /// <summary>
        ///     Ises the emit api using the specified method
        /// </summary>
        /// <param name="method">The method</param>
        /// <returns>The bool</returns>
        internal static bool IsEmitApi(IMethodSymbol method)
        {
            string t = method.ContainingType?.ToDisplayString() ?? string.Empty;
            string n = method.Name;
            if (t.StartsWith("System.Reflection.Emit", StringComparison.Ordinal))
            {
                return true;
            }

            if (t.Contains("DynamicMethod") || t.Contains("AssemblyBuilder") || t.Contains("ModuleBuilder"))
            {
                return true;
            }

            if (n.Contains("DefineMethod") || n.Contains("GetILGenerator") || n.Contains("Emit"))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        ///     Ises the invoke api using the specified method
        /// </summary>
        /// <param name="method">The method</param>
        /// <returns>The bool</returns>
        internal static bool IsInvokeApi(IMethodSymbol method)
        {
            string t = method.ContainingType?.ToDisplayString() ?? string.Empty;
            string n = method.Name;
            if (t.StartsWith("System.Reflection.MethodInfo", StringComparison.Ordinal) || t.StartsWith("System.Reflection.MemberInfo"))
            {
                return n == "Invoke" || n == "GetValue" || n == "SetValue" || n == "InvokeMember" || n == "GetRuntimeMethod";
            }

            if (t.StartsWith("System.Reflection.PropertyInfo"))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        ///     Ises the activator api using the specified method
        /// </summary>
        /// <param name="method">The method</param>
        /// <returns>The bool</returns>
        internal static bool IsActivatorApi(IMethodSymbol method)
        {
            string t = method.ContainingType?.ToDisplayString() ?? string.Empty;
            return (t == "System.Activator") && (method.Name.StartsWith("CreateInstance", StringComparison.Ordinal) || method.Name.StartsWith("Create"));
        }

        /// <summary>
        ///     Ises the type get type api using the specified method
        /// </summary>
        /// <param name="method">The method</param>
        /// <returns>The bool</returns>
        internal static bool IsTypeGetTypeApi(IMethodSymbol method)
        {
            string t = method.ContainingType?.ToDisplayString() ?? string.Empty;
            return ((t == "System.Type") && (method.Name == "GetType")) || ((t == "System.Reflection.Assembly") && (method.Name == "Load" || method.Name == "LoadFrom"));
        }

        /// <summary>
        ///     Ises the known serializer using the specified method
        /// </summary>
        /// <param name="method">The method</param>
        /// <returns>The bool</returns>
        internal static bool IsKnownSerializer(IMethodSymbol method)
        {
            string t = method.ContainingType?.ToDisplayString() ?? string.Empty;
            if (t.StartsWith("System.Runtime.Serialization.Formatters.Binary.BinaryFormatter", StringComparison.Ordinal))
            {
                return true;
            }

            if (t.StartsWith("Newtonsoft.Json.JsonConvert", StringComparison.Ordinal))
            {
                return true; // although Newtonsoft can be configured, the default configuration uses reflection
            }

            if (string.Equals(t, "System.Text.Json.JsonSerializer", StringComparison.Ordinal))
            {
                return true; // reflection-based System.Text.Json overloads require metadata for AOT
            }

            if (t.Contains("XmlSerializer"))
            {
                return true; // XmlSerializer generates assemblies dynamically or uses reflection
            }

            return false;
        }

        /// <summary>
        ///     Determines whether a System.Text.Json call uses source-generated metadata instead of
        ///     reflection. Overloads accepting a <c>JsonTypeInfo</c> or a <c>JsonSerializerContext</c>
        ///     are AOT-safe because all metadata is compiled statically by the JSON source generator.
        /// </summary>
        /// <param name="invocation">The invocation operation.</param>
        /// <returns>True when the call receives source-generated JSON metadata.</returns>
        internal static bool IsSourceGeneratedSerializerInvocation(IInvocationOperation invocation)
        {
            if (invocation == null)
            {
                return false;
            }

            for (int i = 0; i < invocation.Arguments.Length; i++)
            {
                IArgumentOperation argument = invocation.Arguments[i];
                ITypeSymbol argumentType = argument.Value?.Type;
                if (IsSourceGeneratedJsonMetadataType(argumentType))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        ///     Returns whether the supplied type is a source-generated JSON metadata contract.
        /// </summary>
        /// <param name="type">The type to inspect.</param>
        /// <returns>True for <c>JsonTypeInfo</c>, <c>JsonTypeInfo&lt;T&gt;</c> and <c>JsonSerializerContext</c>.</returns>
        internal static bool IsSourceGeneratedJsonMetadataType(ITypeSymbol type)
        {
            if (type == null)
            {
                return false;
            }

            string name = type.ToDisplayString();
            if (name.StartsWith("System.Text.Json.Serialization.Metadata.JsonTypeInfo", StringComparison.Ordinal))
            {
                return true;
            }

            for (ITypeSymbol current = type; current != null; current = current.BaseType)
            {
                if (string.Equals(current.ToDisplayString(), "System.Text.Json.Serialization.JsonSerializerContext",
                        StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}