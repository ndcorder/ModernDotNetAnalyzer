using Microsoft.CodeAnalysis.Testing;
using ModernDotNetAnalyzer.Analyzers;

namespace ModernDotNetAnalyzer.Tests;

public class CancellationTokenPropagationAnalyzerTests
{
    [Fact]
    public async Task AsyncMethod_WithToken_NotPropagated_ReportsDiagnostic()
    {
        const string source = """
            using System.Threading;
            using System.Threading.Tasks;

            class C
            {
                async Task M(CancellationToken ct)
                {
                    await {|#0:Task.Delay(100)|};
                }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<CancellationTokenPropagationAnalyzer>(
            source,
            AnalyzerTestHelper.Diagnostic<CancellationTokenPropagationAnalyzer>(DiagnosticIds.CancellationTokenPropagation)
                .WithLocation(0)
                .WithArguments("Delay"));

        await test.RunAsync();
    }

    [Fact]
    public async Task AsyncMethod_WithToken_Propagated_NoDiagnostic()
    {
        const string source = """
            using System.Threading;
            using System.Threading.Tasks;

            class C
            {
                async Task M(CancellationToken ct)
                {
                    await Task.Delay(100, ct);
                }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<CancellationTokenPropagationAnalyzer>(source);
        await test.RunAsync();
    }

    [Fact]
    public async Task AsyncMethod_WithoutToken_NoDiagnostic()
    {
        const string source = """
            using System.Threading.Tasks;

            class C
            {
                async Task M()
                {
                    await Task.Delay(100);
                }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<CancellationTokenPropagationAnalyzer>(source);
        await test.RunAsync();
    }

    [Fact]
    public async Task AsyncMethod_CalledMethodHasCT_NotPassed_ReportsDiagnostic()
    {
        const string source = """
            using System.Threading;
            using System.Threading.Tasks;

            class C
            {
                async Task M(CancellationToken ct)
                {
                    await {|#0:DoWork()|};
                }

                Task DoWork(CancellationToken ct = default) => Task.CompletedTask;
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<CancellationTokenPropagationAnalyzer>(
            source,
            AnalyzerTestHelper.Diagnostic<CancellationTokenPropagationAnalyzer>(DiagnosticIds.CancellationTokenPropagation)
                .WithLocation(0)
                .WithArguments("DoWork"));

        await test.RunAsync();
    }

    [Fact]
    public async Task SyncMethod_NoDiagnostic()
    {
        const string source = """
            using System.Threading;

            class C
            {
                void M(CancellationToken ct)
                {
                }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<CancellationTokenPropagationAnalyzer>(source);
        await test.RunAsync();
    }
}
