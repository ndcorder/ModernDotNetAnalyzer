using Microsoft.CodeAnalysis.Testing;
using ModernDotNetAnalyzer.Analyzers;

namespace ModernDotNetAnalyzer.Tests;

public class AsyncDeadlockAnalyzerTests
{
    [Fact]
    public async Task TaskResult_InAsyncMethod_ReportsDiagnostic()
    {
        const string source = """
            using System.Threading.Tasks;

            class C
            {
                async Task M()
                {
                    var task = Task.FromResult(42);
                    var result = task.{|#0:Result|};
                }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<AsyncDeadlockAnalyzer>(
            source,
            AnalyzerTestHelper.Diagnostic<AsyncDeadlockAnalyzer>(DiagnosticIds.AsyncDeadlock)
                .WithLocation(0)
                .WithArguments("Task.Result"));

        await test.RunAsync();
    }

    [Fact]
    public async Task TaskWait_InAsyncMethod_ReportsDiagnostic()
    {
        const string source = """
            using System.Threading.Tasks;

            class C
            {
                async Task M()
                {
                    var task = Task.Delay(100);
                    task.{|#0:Wait|}();
                }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<AsyncDeadlockAnalyzer>(
            source,
            AnalyzerTestHelper.Diagnostic<AsyncDeadlockAnalyzer>(DiagnosticIds.AsyncDeadlock)
                .WithLocation(0)
                .WithArguments("Task.Wait()"));

        await test.RunAsync();
    }

    [Fact]
    public async Task GetAwaiterGetResult_InAsyncMethod_ReportsDiagnostic()
    {
        const string source = """
            using System.Threading.Tasks;

            class C
            {
                async Task M()
                {
                    var task = Task.FromResult(42);
                    var result = task.GetAwaiter().{|#0:GetResult|}();
                }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<AsyncDeadlockAnalyzer>(
            source,
            AnalyzerTestHelper.Diagnostic<AsyncDeadlockAnalyzer>(DiagnosticIds.AsyncDeadlock)
                .WithLocation(0)
                .WithArguments(".GetAwaiter().GetResult()"));

        await test.RunAsync();
    }

    [Fact]
    public async Task TaskResult_InSyncMethod_NoDiagnostic()
    {
        const string source = """
            using System.Threading.Tasks;

            class C
            {
                void M()
                {
                    var task = Task.FromResult(42);
                    var result = task.Result;
                }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<AsyncDeadlockAnalyzer>(source);
        await test.RunAsync();
    }

    [Fact]
    public async Task TaskResult_InAsyncLambda_ReportsDiagnostic()
    {
        const string source = """
            using System;
            using System.Threading.Tasks;

            class C
            {
                void M()
                {
                    Func<Task> f = async () =>
                    {
                        var task = Task.FromResult(42);
                        var result = task.{|#0:Result|};
                    };
                }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<AsyncDeadlockAnalyzer>(
            source,
            AnalyzerTestHelper.Diagnostic<AsyncDeadlockAnalyzer>(DiagnosticIds.AsyncDeadlock)
                .WithLocation(0)
                .WithArguments("Task.Result"));

        await test.RunAsync();
    }

    [Fact]
    public async Task ValueTaskResult_InAsyncMethod_ReportsDiagnostic()
    {
        const string source = """
            using System.Threading.Tasks;

            class C
            {
                async Task M()
                {
                    var task = ValueTask.FromResult(42);
                    var result = task.{|#0:Result|};
                }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<AsyncDeadlockAnalyzer>(
            source,
            AnalyzerTestHelper.Diagnostic<AsyncDeadlockAnalyzer>(DiagnosticIds.AsyncDeadlock)
                .WithLocation(0)
                .WithArguments("Task.Result"));

        await test.RunAsync();
    }
}
