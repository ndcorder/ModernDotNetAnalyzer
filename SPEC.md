# ModernDotNetAnalyzer — Project Specification

**16. ModernDotNetAnalyzer**

*A Roslyn analyzer catching async deadlocks, mutable records, and other
modern C# pitfalls.*

  --------------------- -------------------------------------------------
  **Language**          C# / .NET 8+

  **Distribution**      NuGet (dotnet add package ModernDotNetAnalyzer)

  **Build Time**        5--7 days

  **License**           MIT

  **Category**          Code Quality / Roslyn Analyzer / C#
  --------------------- -------------------------------------------------

**Problem**

Built-in CA rules and Roslynator cover style and basic correctness, but
miss nuanced modern C# antipatterns. Task.Result in async contexts
causes deadlocks. Records with mutable properties defeat their purpose.
DateTime.Now instead of TimeProvider breaks testability. Missing
CancellationToken propagation causes unresponsive apps. These patterns
cause real production issues and aren't caught by existing analyzers.

**Solution**

An opinionated Roslyn analyzer pack targeting modern C# (8+)
antipatterns. Each diagnostic rule is self-contained with clear
explanations and fix suggestions. Ships as a NuGet analyzer package that
integrates into the build process with zero configuration.

**Core Features**

- **Async deadlock detection:** Flags Task.Result, Task.Wait(), and
  .GetAwaiter().GetResult() in async contexts. Suggests await.

- **Mutable record warning:** Warns when record types have mutable
  (non-init, non-readonly) properties, defeating structural equality
  guarantees.

- **DateTime.Now detection:** Flags DateTime.Now/UtcNow in favor of
  TimeProvider (introduced in .NET 8) for testability.

- **CancellationToken propagation:** Detects async methods accepting
  CancellationToken that don't pass it to async calls within the method
  body.

- **IAsyncDisposable misuse:** Warns when IAsyncDisposable
  implementations are disposed synchronously (using instead of await
  using).

- **String interpolation in logging:** Detects
  logger.LogInformation($\"...\") where structured logging templates
  should be used instead.

**Technical Architecture**

Standard Roslyn DiagnosticAnalyzer package. Each rule is a separate
analyzer class registered via [DiagnosticAnalyzer]. Uses semantic
analysis (not just syntax) to understand types and inheritance. Rules
are categorized: Reliability, Performance, Design, Usage. Severity
levels are configurable via .editorconfig. Ships with XML documentation
for each diagnostic code.

**CLI / API Surface**

> // Install and it just works in build
>
> dotnet add package ModernDotNetAnalyzer
>
> // Example diagnostics:
>
> // MDA001: Task.Result used in async method - use 'await' instead
>
> // MDA002: Record 'Order' has mutable property 'Status'
>
> // MDA003: Use TimeProvider instead of DateTime.Now
>
> // MDA004: CancellationToken not propagated to HttpClient.GetAsync()
>
> // MDA005: IAsyncDisposable 'DbContext' disposed synchronously
>
> // MDA006: String interpolation in ILogger call - use template

**Key Dependencies**

- Microsoft.CodeAnalysis.CSharp (Roslyn SDK)

**Scope Boundaries**

**In scope:** 8--12 diagnostic rules targeting modern C# antipatterns.
Configurable severity. Clear documentation per rule.

**Out of scope:** Code fixes (analyzers only, no auto-fix in v1). Style
rules (covered by Roslynator). Framework-specific rules (EF Core,
ASP.NET).

**Success Criteria**

- Catches at least 3 real bugs when run against popular open-source .NET
  projects

- Zero false positives on the .NET runtime's own codebase

- Each diagnostic includes a clear explanation and suggested fix in the
  warning message