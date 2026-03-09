using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace ModernDotNetAnalyzer.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AsyncDisposableMisuseAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticIds.AsyncDisposableMisuse,
        title: "IAsyncDisposable disposed synchronously",
        messageFormat: "IAsyncDisposable '{0}' disposed synchronously — use 'await using' instead of 'using'",
        category: DiagnosticCategories.Usage,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Types implementing IAsyncDisposable should be disposed with 'await using' to ensure proper async cleanup.");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeUsingStatement, SyntaxKind.UsingStatement);
        context.RegisterSyntaxNodeAction(AnalyzeLocalDeclaration, SyntaxKind.LocalDeclarationStatement);
    }

    private static void AnalyzeUsingStatement(SyntaxNodeAnalysisContext context)
    {
        var usingStatement = (UsingStatementSyntax)context.Node;

        // Skip 'await using' statements
        if (usingStatement.AwaitKeyword.IsKind(SyntaxKind.AwaitKeyword))
            return;

        if (usingStatement.Declaration != null)
        {
            CheckDeclaration(context, usingStatement.Declaration, usingStatement.GetLocation());
        }
        else if (usingStatement.Expression != null)
        {
            CheckExpression(context, usingStatement.Expression, usingStatement.GetLocation());
        }
    }

    private static void AnalyzeLocalDeclaration(SyntaxNodeAnalysisContext context)
    {
        var localDeclaration = (LocalDeclarationStatementSyntax)context.Node;

        // Only check 'using var x = ...' declarations
        if (!localDeclaration.UsingKeyword.IsKind(SyntaxKind.UsingKeyword))
            return;

        // Skip 'await using var x = ...'
        if (localDeclaration.AwaitKeyword.IsKind(SyntaxKind.AwaitKeyword))
            return;

        foreach (var variable in localDeclaration.Declaration.Variables)
        {
            if (variable.Initializer?.Value == null)
                continue;

            var typeInfo = context.SemanticModel.GetTypeInfo(variable.Initializer.Value);
            if (ImplementsIAsyncDisposable(typeInfo.Type))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    Rule,
                    localDeclaration.GetLocation(),
                    typeInfo.Type?.Name ?? variable.Identifier.Text));
            }
        }
    }

    private static void CheckDeclaration(SyntaxNodeAnalysisContext context, VariableDeclarationSyntax declaration, Location location)
    {
        foreach (var variable in declaration.Variables)
        {
            if (variable.Initializer?.Value == null)
                continue;

            var typeInfo = context.SemanticModel.GetTypeInfo(variable.Initializer.Value);
            if (ImplementsIAsyncDisposable(typeInfo.Type))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    Rule,
                    location,
                    typeInfo.Type?.Name ?? variable.Identifier.Text));
            }
        }
    }

    private static void CheckExpression(SyntaxNodeAnalysisContext context, ExpressionSyntax expression, Location location)
    {
        var typeInfo = context.SemanticModel.GetTypeInfo(expression);
        if (ImplementsIAsyncDisposable(typeInfo.Type))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Rule,
                location,
                typeInfo.Type?.Name ?? expression.ToString()));
        }
    }

    private static bool ImplementsIAsyncDisposable(ITypeSymbol? type)
    {
        if (type == null)
            return false;

        return type.AllInterfaces.Any(i =>
            i.Name == "IAsyncDisposable" &&
            i.ContainingNamespace?.ToDisplayString() == "System");
    }
}
