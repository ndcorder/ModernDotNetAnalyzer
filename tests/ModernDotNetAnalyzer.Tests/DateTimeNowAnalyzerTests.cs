using Microsoft.CodeAnalysis.Testing;
using ModernDotNetAnalyzer.Analyzers;

namespace ModernDotNetAnalyzer.Tests;

public class DateTimeNowAnalyzerTests
{
    [Fact]
    public async Task DateTimeNow_ReportsDiagnostic()
    {
        const string source = """
            using System;

            class C
            {
                void M()
                {
                    var now = {|#0:DateTime.Now|};
                }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<DateTimeNowAnalyzer>(
            source,
            AnalyzerTestHelper.Diagnostic<DateTimeNowAnalyzer>(DiagnosticIds.DateTimeNow)
                .WithLocation(0)
                .WithArguments("DateTime.Now"));

        await test.RunAsync();
    }

    [Fact]
    public async Task DateTimeUtcNow_ReportsDiagnostic()
    {
        const string source = """
            using System;

            class C
            {
                void M()
                {
                    var now = {|#0:DateTime.UtcNow|};
                }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<DateTimeNowAnalyzer>(
            source,
            AnalyzerTestHelper.Diagnostic<DateTimeNowAnalyzer>(DiagnosticIds.DateTimeNow)
                .WithLocation(0)
                .WithArguments("DateTime.UtcNow"));

        await test.RunAsync();
    }

    [Fact]
    public async Task DateTimeOffset_NoDiagnostic()
    {
        const string source = """
            using System;

            class C
            {
                void M()
                {
                    var now = DateTimeOffset.Now;
                }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<DateTimeNowAnalyzer>(source);
        await test.RunAsync();
    }

    [Fact]
    public async Task OtherNowProperty_NoDiagnostic()
    {
        const string source = """
            class MyTime
            {
                public static MyTime Now => new MyTime();
            }

            class C
            {
                void M()
                {
                    var now = MyTime.Now;
                }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<DateTimeNowAnalyzer>(source);
        await test.RunAsync();
    }
}
