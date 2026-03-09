using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace ModernDotNetAnalyzer.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class StringInterpolationInLoggingAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticIds.StringInterpolationInLogging,
        title: "String interpolation in ILogger call",
        messageFormat: "String interpolation used in {0} — use structured logging template instead",
        category: DiagnosticCategories.Usage,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Using string interpolation in ILogger calls defeats structured logging. Use message templates with named placeholders instead.");

    private static readonly ImmutableHashSet<string> LogMethodNames = ImmutableHashSet.Create(
        "Log",
        "LogTrace",
        "LogDebug",
        "LogInformation",
        "LogWarning",
        "LogError",
        "LogCritical");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
    }

    private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;

        // Get the method name
        string? methodName = invocation.Expression switch
        {
            MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.Text,
            _ => null
        };

        if (methodName == null || !LogMethodNames.Contains(methodName))
            return;

        // Check if this is an ILogger method call
        var symbolInfo = context.SemanticModel.GetSymbolInfo(invocation);
        if (symbolInfo.Symbol is not IMethodSymbol methodSymbol)
            return;

        if (!IsLoggerType(methodSymbol.ContainingType))
            return;

        // Check if any argument is a string interpolation
        foreach (var argument in invocation.ArgumentList.Arguments)
        {
            if (argument.Expression is InterpolatedStringExpressionSyntax)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    Rule,
                    argument.Expression.GetLocation(),
                    methodName));
                return;
            }
        }
    }

    private static bool IsLoggerType(INamedTypeSymbol? type)
    {
        if (type == null)
            return false;

        // Direct ILogger interface or implementation
        if (IsILoggerInterface(type))
            return true;

        if (type.AllInterfaces.Any(IsILoggerInterface))
            return true;

        // Extension methods class (LoggerExtensions in Microsoft.Extensions.Logging)
        if (type.Name == "LoggerExtensions" &&
            type.ContainingNamespace?.ToDisplayString() == "Microsoft.Extensions.Logging")
            return true;

        return false;
    }

    private static bool IsILoggerInterface(INamedTypeSymbol type)
    {
        if (type.ContainingNamespace?.ToDisplayString() != "Microsoft.Extensions.Logging")
            return false;

        return type.Name == "ILogger";
    }
}
