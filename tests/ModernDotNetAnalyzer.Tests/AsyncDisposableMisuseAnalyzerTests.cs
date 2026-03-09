using Microsoft.CodeAnalysis.Testing;
using ModernDotNetAnalyzer.Analyzers;

namespace ModernDotNetAnalyzer.Tests;

public class AsyncDisposableMisuseAnalyzerTests
{
    [Fact]
    public async Task UsingStatement_AsyncDisposable_ReportsDiagnostic()
    {
        const string source = """
            using System;
            using System.Threading.Tasks;

            class MyResource : IAsyncDisposable, IDisposable
            {
                public ValueTask DisposeAsync() => ValueTask.CompletedTask;
                public void Dispose() { }
            }

            class C
            {
                void M()
                {
                    {|#0:using (var r = new MyResource())
                    {
                    }|}
                }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<AsyncDisposableMisuseAnalyzer>(
            source,
            AnalyzerTestHelper.Diagnostic<AsyncDisposableMisuseAnalyzer>(DiagnosticIds.AsyncDisposableMisuse)
                .WithLocation(0)
                .WithArguments("MyResource"));

        await test.RunAsync();
    }

    [Fact]
    public async Task AwaitUsingStatement_AsyncDisposable_NoDiagnostic()
    {
        const string source = """
            using System;
            using System.Threading.Tasks;

            class MyResource : IAsyncDisposable
            {
                public ValueTask DisposeAsync() => ValueTask.CompletedTask;
            }

            class C
            {
                async Task M()
                {
                    await using (var r = new MyResource())
                    {
                    }
                }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<AsyncDisposableMisuseAnalyzer>(source);
        await test.RunAsync();
    }

    [Fact]
    public async Task UsingDeclaration_AsyncDisposable_ReportsDiagnostic()
    {
        const string source = """
            using System;
            using System.Threading.Tasks;

            class MyResource : IAsyncDisposable, IDisposable
            {
                public ValueTask DisposeAsync() => ValueTask.CompletedTask;
                public void Dispose() { }
            }

            class C
            {
                void M()
                {
                    {|#0:using var r = new MyResource();|}
                }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<AsyncDisposableMisuseAnalyzer>(
            source,
            AnalyzerTestHelper.Diagnostic<AsyncDisposableMisuseAnalyzer>(DiagnosticIds.AsyncDisposableMisuse)
                .WithLocation(0)
                .WithArguments("MyResource"));

        await test.RunAsync();
    }

    [Fact]
    public async Task UsingStatement_OnlyDisposable_NoDiagnostic()
    {
        const string source = """
            using System;

            class MyResource : IDisposable
            {
                public void Dispose() { }
            }

            class C
            {
                void M()
                {
                    using (var r = new MyResource())
                    {
                    }
                }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<AsyncDisposableMisuseAnalyzer>(source);
        await test.RunAsync();
    }
}
