using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace ModernDotNetAnalyzer.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AsyncDeadlockAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticIds.AsyncDeadlock,
        title: "Synchronous block on async code",
        messageFormat: "{0} used in async method — use 'await' instead to avoid deadlocks",
        category: DiagnosticCategories.Reliability,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Calling Task.Result, Task.Wait(), or .GetAwaiter().GetResult() in an async method can cause deadlocks. Use 'await' instead.");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeMemberAccess, SyntaxKind.SimpleMemberAccessExpression);
        context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
    }

    private static void AnalyzeMemberAccess(SyntaxNodeAnalysisContext context)
    {
        var memberAccess = (MemberAccessExpressionSyntax)context.Node;

        if (memberAccess.Name.Identifier.Text != "Result")
            return;

        if (!IsInAsyncMethod(memberAccess))
            return;

        var symbol = context.SemanticModel.GetSymbolInfo(memberAccess).Symbol;
        if (symbol is IPropertySymbol propertySymbol &&
            IsTaskType(propertySymbol.ContainingType))
        {
            context.ReportDiagnostic(Diagnostic.Create(Rule, memberAccess.Name.GetLocation(), "Task.Result"));
        }
    }

    private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;

        if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess)
            return;

        var methodName = memberAccess.Name.Identifier.Text;

        if (methodName == "Wait")
        {
            if (!IsInAsyncMethod(invocation))
                return;

            var symbol = context.SemanticModel.GetSymbolInfo(invocation).Symbol;
            if (symbol is IMethodSymbol methodSymbol &&
                IsTaskType(methodSymbol.ContainingType))
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, memberAccess.Name.GetLocation(), "Task.Wait()"));
            }
        }
        else if (methodName == "GetResult")
        {
            if (memberAccess.Expression is not InvocationExpressionSyntax getAwaiterInvocation)
                return;

            if (getAwaiterInvocation.Expression is not MemberAccessExpressionSyntax getAwaiterAccess)
                return;

            if (getAwaiterAccess.Name.Identifier.Text != "GetAwaiter")
                return;

            if (!IsInAsyncMethod(invocation))
                return;

            var symbol = context.SemanticModel.GetSymbolInfo(getAwaiterInvocation).Symbol;
            if (symbol is IMethodSymbol methodSymbol &&
                IsTaskType(methodSymbol.ContainingType))
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, memberAccess.Name.GetLocation(), ".GetAwaiter().GetResult()"));
            }
        }
    }

    private static bool IsTaskType(INamedTypeSymbol? type)
    {
        if (type == null)
            return false;

        return type.ContainingNamespace?.ToDisplayString() == "System.Threading.Tasks" &&
               (type.Name == "Task" || type.Name == "ValueTask");
    }

    private static bool IsInAsyncMethod(SyntaxNode node)
    {
        foreach (var ancestor in node.Ancestors())
        {
            switch (ancestor)
            {
                case MethodDeclarationSyntax method:
                    return method.Modifiers.Any(SyntaxKind.AsyncKeyword);
                case LocalFunctionStatementSyntax localFunc:
                    return localFunc.Modifiers.Any(SyntaxKind.AsyncKeyword);
                case AnonymousFunctionExpressionSyntax anonymousFunc:
                    return anonymousFunc.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword);
            }
        }

        return false;
    }
}
