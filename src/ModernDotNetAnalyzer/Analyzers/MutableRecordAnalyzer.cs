using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace ModernDotNetAnalyzer.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MutableRecordAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticIds.MutableRecord,
        title: "Record has mutable property",
        messageFormat: "Record '{0}' has mutable property '{1}' — use 'init' instead of 'set' to preserve structural equality guarantees",
        category: DiagnosticCategories.Design,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Record types should use 'init' accessors instead of 'set' to maintain structural equality and immutability guarantees.");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeRecordDeclaration, SyntaxKind.RecordDeclaration, SyntaxKind.RecordStructDeclaration);
    }

    private static void AnalyzeRecordDeclaration(SyntaxNodeAnalysisContext context)
    {
        var recordDeclaration = (RecordDeclarationSyntax)context.Node;
        var recordName = recordDeclaration.Identifier.Text;

        foreach (var member in recordDeclaration.Members)
        {
            if (member is not PropertyDeclarationSyntax property)
                continue;

            if (property.AccessorList == null)
                continue;

            foreach (var accessor in property.AccessorList.Accessors)
            {
                if (accessor.IsKind(SyntaxKind.SetAccessorDeclaration))
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        Rule,
                        accessor.Keyword.GetLocation(),
                        recordName,
                        property.Identifier.Text));
                }
            }
        }
    }
}
