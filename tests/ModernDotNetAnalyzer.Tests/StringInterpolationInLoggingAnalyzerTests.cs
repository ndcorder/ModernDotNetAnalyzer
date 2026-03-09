using Microsoft.CodeAnalysis.Testing;
using ModernDotNetAnalyzer.Analyzers;

namespace ModernDotNetAnalyzer.Tests;

public class StringInterpolationInLoggingAnalyzerTests
{
    private const string LoggerDefinition = """
        namespace Microsoft.Extensions.Logging
        {
            public enum LogLevel { Trace, Debug, Information, Warning, Error, Critical }
            public interface ILogger
            {
                void LogInformation(string message, params object[] args);
                void LogWarning(string message, params object[] args);
                void LogError(string message, params object[] args);
                void LogDebug(string message, params object[] args);
                void LogTrace(string message, params object[] args);
                void LogCritical(string message, params object[] args);
            }
        }
        """;

    [Fact]
    public async Task LogInformation_WithInterpolation_ReportsDiagnostic()
    {
        var source = LoggerDefinition + """

            class C
            {
                void M(Microsoft.Extensions.Logging.ILogger logger, string name)
                {
                    logger.LogInformation({|#0:$"Hello {name}"|});
                }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<StringInterpolationInLoggingAnalyzer>(
            source,
            AnalyzerTestHelper.Diagnostic<StringInterpolationInLoggingAnalyzer>(DiagnosticIds.StringInterpolationInLogging)
                .WithLocation(0)
                .WithArguments("LogInformation"));

        await test.RunAsync();
    }

    [Fact]
    public async Task LogError_WithInterpolation_ReportsDiagnostic()
    {
        var source = LoggerDefinition + """

            class C
            {
                void M(Microsoft.Extensions.Logging.ILogger logger, string name)
                {
                    logger.LogError({|#0:$"Error for {name}"|});
                }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<StringInterpolationInLoggingAnalyzer>(
            source,
            AnalyzerTestHelper.Diagnostic<StringInterpolationInLoggingAnalyzer>(DiagnosticIds.StringInterpolationInLogging)
                .WithLocation(0)
                .WithArguments("LogError"));

        await test.RunAsync();
    }

    [Fact]
    public async Task LogInformation_WithTemplate_NoDiagnostic()
    {
        var source = LoggerDefinition + """

            class C
            {
                void M(Microsoft.Extensions.Logging.ILogger logger, string name)
                {
                    logger.LogInformation("Hello {Name}", name);
                }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<StringInterpolationInLoggingAnalyzer>(source);
        await test.RunAsync();
    }

    [Fact]
    public async Task LogWarning_WithInterpolation_ReportsDiagnostic()
    {
        var source = LoggerDefinition + """

            class C
            {
                void M(Microsoft.Extensions.Logging.ILogger logger, string msg)
                {
                    logger.LogWarning({|#0:$"Warning: {msg}"|});
                }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<StringInterpolationInLoggingAnalyzer>(
            source,
            AnalyzerTestHelper.Diagnostic<StringInterpolationInLoggingAnalyzer>(DiagnosticIds.StringInterpolationInLogging)
                .WithLocation(0)
                .WithArguments("LogWarning"));

        await test.RunAsync();
    }

    [Fact]
    public async Task ExtensionMethod_WithInterpolation_ReportsDiagnostic()
    {
        const string source = """
            using Microsoft.Extensions.Logging;

            namespace Microsoft.Extensions.Logging
            {
                public interface ILogger { }

                public static class LoggerExtensions
                {
                    public static void LogInformation(this ILogger logger, string message, params object[] args) { }
                }
            }

            class C
            {
                void M(ILogger logger, string name)
                {
                    logger.LogInformation({|#0:$"Hello {name}"|});
                }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<StringInterpolationInLoggingAnalyzer>(
            source,
            AnalyzerTestHelper.Diagnostic<StringInterpolationInLoggingAnalyzer>(DiagnosticIds.StringInterpolationInLogging)
                .WithLocation(0)
                .WithArguments("LogInformation"));

        await test.RunAsync();
    }

    [Fact]
    public async Task NonLoggerMethod_WithInterpolation_NoDiagnostic()
    {
        const string source = """
            class MyLogger
            {
                public void LogInformation(string message) { }
            }

            class C
            {
                void M()
                {
                    var logger = new MyLogger();
                    logger.LogInformation($"Hello {"world"}");
                }
            }
            """;

        var test = AnalyzerTestHelper.CreateTest<StringInterpolationInLoggingAnalyzer>(source);
        await test.RunAsync();
    }
}
