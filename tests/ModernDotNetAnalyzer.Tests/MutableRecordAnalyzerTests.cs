using Microsoft.CodeAnalysis.Testing;
using ModernDotNetAnalyzer.Analyzers;

namespace ModernDotNetAnalyzer.Tests;

public class MutableRecordAnalyzerTests
{
    [Fact]
    public async Task Record_WithSetProperty_ReportsDiagnostic()
    {
        const string source = """
            record Order
            {
                public string Status { get; {|#0:set|}; }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<MutableRecordAnalyzer>(
            source,
            AnalyzerTestHelper.Diagnostic<MutableRecordAnalyzer>(DiagnosticIds.MutableRecord)
                .WithLocation(0)
                .WithArguments("Order", "Status"));

        await test.RunAsync();
    }

    [Fact]
    public async Task Record_WithInitProperty_NoDiagnostic()
    {
        const string source = """
            record Order
            {
                public string Status { get; init; }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<MutableRecordAnalyzer>(source);
        await test.RunAsync();
    }

    [Fact]
    public async Task Record_WithPrimaryConstructor_NoDiagnostic()
    {
        const string source = """
            record Order(string Status);
            """;

        var test = AnalyzerTestHelper.CreateTest<MutableRecordAnalyzer>(source);
        await test.RunAsync();
    }

    [Fact]
    public async Task Record_WithMultipleMutableProperties_ReportsMultipleDiagnostics()
    {
        const string source = """
            record Order
            {
                public string Name { get; {|#0:set|}; }
                public int Quantity { get; {|#1:set|}; }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<MutableRecordAnalyzer>(
            source,
            AnalyzerTestHelper.Diagnostic<MutableRecordAnalyzer>(DiagnosticIds.MutableRecord)
                .WithLocation(0)
                .WithArguments("Order", "Name"),
            AnalyzerTestHelper.Diagnostic<MutableRecordAnalyzer>(DiagnosticIds.MutableRecord)
                .WithLocation(1)
                .WithArguments("Order", "Quantity"));

        await test.RunAsync();
    }

    [Fact]
    public async Task RegularClass_WithSetProperty_NoDiagnostic()
    {
        const string source = """
            class Order
            {
                public string Status { get; set; }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<MutableRecordAnalyzer>(source);
        await test.RunAsync();
    }

    [Fact]
    public async Task RecordStruct_WithSetProperty_ReportsDiagnostic()
    {
        const string source = """
            record struct Point
            {
                public int X { get; {|#0:set|}; }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<MutableRecordAnalyzer>(
            source,
            AnalyzerTestHelper.Diagnostic<MutableRecordAnalyzer>(DiagnosticIds.MutableRecord)
                .WithLocation(0)
                .WithArguments("Point", "X"));

        await test.RunAsync();
    }
}
