using System;
using System.Collections.Immutable;
using GameTemplate.RootNamespace.Analyzer.Utils;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace GameTemplate.RootNamespace.Analyzer;

/// <summary>
/// Reports System.Linq usage that should use ZLinq instead.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ZLinqAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor s_rule = new(
        "ZLINQ001", "Use ZLinq instead of System.Linq",
        "'{0}' from System.Linq is not allowed. Use ZLinq instead.",
        "Performance", DiagnosticSeverity.Error, isEnabledByDefault: false);

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [s_rule];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.RegisterSyntaxNodeAction(AnalyzeUsing, SyntaxKind.UsingDirective);
        context.RegisterOperationAction(AnalyzeMethodUsage, OperationKind.Invocation, OperationKind.MethodReference);
    }

    private static void AnalyzeUsing(SyntaxNodeAnalysisContext context)
    {
        var directive = (UsingDirectiveSyntax)context.Node;
        if (directive.Name is not { } name)
        {
            return;
        }
        var symbol = context.SemanticModel.GetSymbolInfo(name, context.CancellationToken).Symbol;
        var space = symbol as INamespaceSymbol ?? symbol?.ContainingNamespace;
        if (space?.MatchesNamespace("System.Linq".AsSpan()) == true)
        {
            context.ReportDiagnostic(Diagnostic.Create(s_rule, name.GetLocation(), name.ToString()));
        }
    }

    private static void AnalyzeMethodUsage(OperationAnalysisContext context)
    {
        var method = context.Operation switch
        {
            IInvocationOperation invocation => invocation.TargetMethod,
            IMethodReferenceOperation reference => reference.Method,
            _ => null
        };
        if (method is null)
        {
            return;
        }
        method = method.ReducedFrom ?? method;
        if (method.ContainingNamespace.MatchesNamespace("System.Linq".AsSpan()))
        {
            context.ReportDiagnostic(Diagnostic.Create(s_rule, context.Operation.Syntax.GetLocation(), method.Name));
        }
    }
}