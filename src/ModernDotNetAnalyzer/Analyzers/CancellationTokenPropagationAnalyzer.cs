using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace ModernDotNetAnalyzer.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class CancellationTokenPropagationAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticIds.CancellationTokenPropagation,
        title: "CancellationToken not propagated",
        messageFormat: "CancellationToken not propagated to '{0}' — pass the token to support cancellation",
        category: DiagnosticCategories.Reliability,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "When a method accepts a CancellationToken parameter, it should pass it to all async calls that accept one.");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeMethod, SyntaxKind.MethodDeclaration);
    }

    private static void AnalyzeMethod(SyntaxNodeAnalysisContext context)
    {
        var method = (MethodDeclarationSyntax)context.Node;

        if (!method.Modifiers.Any(SyntaxKind.AsyncKeyword))
            return;

        // Check if the method has a CancellationToken parameter
        var hasCancellationToken = method.ParameterList.Parameters.Any(p =>
        {
            var typeInfo = context.SemanticModel.GetTypeInfo(p.Type!);
            return IsCancellationTokenType(typeInfo.Type);
        });

        if (!hasCancellationToken)
            return;

        // Find all invocation expressions within the method body
        var invocations = method.DescendantNodes().OfType<InvocationExpressionSyntax>();

        foreach (var invocation in invocations)
        {
            var symbolInfo = context.SemanticModel.GetSymbolInfo(invocation);
            if (symbolInfo.Symbol is not IMethodSymbol calledMethod)
                continue;

            bool calledMethodHasCT = HasCancellationTokenParameter(calledMethod);
            bool overloadHasCT = !calledMethodHasCT &&
                HasOverloadWithCancellationToken(calledMethod, context.SemanticModel, invocation);

            // Skip if neither the called method nor any overload accepts CancellationToken
            if (!calledMethodHasCT && !overloadHasCT)
                continue;

            // Skip if the called method has CT and it's already being passed
            if (calledMethodHasCT && IsCancellationTokenPassed(invocation, context.SemanticModel))
                continue;

            // Report: either called method has CT but wasn't passed, or an overload with CT exists
            var methodName = GetMethodDisplayName(invocation);
            context.ReportDiagnostic(Diagnostic.Create(Rule, invocation.GetLocation(), methodName));
        }
    }

    private static bool HasOverloadWithCancellationToken(IMethodSymbol method, SemanticModel semanticModel, InvocationExpressionSyntax invocation)
    {
        var containingType = method.ContainingType;
        if (containingType == null)
            return false;

        var overloads = containingType.GetMembers(method.Name)
            .OfType<IMethodSymbol>()
            .Where(m => m.Parameters.Length == method.Parameters.Length + 1);

        return overloads.Any(overload =>
            overload.Parameters.Any(p => IsCancellationTokenType(p.Type)));
    }

    private static bool HasCancellationTokenParameter(IMethodSymbol method)
    {
        return method.Parameters.Any(p => IsCancellationTokenType(p.Type));
    }

    private static bool IsCancellationTokenPassed(InvocationExpressionSyntax invocation, SemanticModel semanticModel)
    {
        foreach (var argument in invocation.ArgumentList.Arguments)
        {
            var typeInfo = semanticModel.GetTypeInfo(argument.Expression);
            if (IsCancellationTokenType(typeInfo.Type))
                return true;
        }

        return false;
    }

    private static bool IsCancellationTokenType(ITypeSymbol? type)
    {
        if (type == null)
            return false;

        return type.Name == "CancellationToken" &&
               type.ContainingNamespace?.ToDisplayString() == "System.Threading";
    }

    private static string GetMethodDisplayName(InvocationExpressionSyntax invocation)
    {
        return invocation.Expression switch
        {
            MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.Text,
            IdentifierNameSyntax identifier => identifier.Identifier.Text,
            _ => invocation.Expression.ToString()
        };
    }
}
