using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace ModernDotNetAnalyzer.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DateTimeNowAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticIds.DateTimeNow,
        title: "Use TimeProvider instead of DateTime.Now/UtcNow",
        messageFormat: "Use TimeProvider instead of {0} for testability",
        category: DiagnosticCategories.Design,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: "DateTime.Now and DateTime.UtcNow are not testable. Use TimeProvider (introduced in .NET 8) for better testability.");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeMemberAccess, SyntaxKind.SimpleMemberAccessExpression);
    }

    private static void AnalyzeMemberAccess(SyntaxNodeAnalysisContext context)
    {
        var memberAccess = (MemberAccessExpressionSyntax)context.Node;
        var memberName = memberAccess.Name.Identifier.Text;

        if (memberName != "Now" && memberName != "UtcNow")
            return;

        var symbol = context.SemanticModel.GetSymbolInfo(memberAccess).Symbol;

        if (symbol is not IPropertySymbol propertySymbol)
            return;

        var containingType = propertySymbol.ContainingType;
        if (containingType?.ContainingNamespace?.ToDisplayString() == "System" &&
            containingType.Name == "DateTime")
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Rule,
                memberAccess.GetLocation(),
                $"DateTime.{memberName}"));
        }
    }
}
