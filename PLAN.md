# Implementation Plan

## Architecture

Each analyzer is a standalone `DiagnosticAnalyzer` class that:
1. Declares a `DiagnosticDescriptor` with ID, title, message, category, severity
2. Registers a syntax/semantic action in `Initialize()`
3. Reports diagnostics when antipatterns are detected

All analyzers live in `src/ModernDotNetAnalyzer/Analyzers/`.
Shared constants (categories, help link base) in `DiagnosticIds.cs`.

## Critical Path

1. Shared infrastructure (DiagnosticIds, categories) — everything depends on this
2. Individual analyzers (independent, can be built in any order)
3. Tests for each analyzer

## Implementation Tasks

### Task 1: Shared Infrastructure
- `DiagnosticIds.cs` — constants for MDA001-MDA006
- `Categories.cs` — Reliability, Design, Usage constants

### Task 2: MDA001 — Async Deadlock Detection
- Detect `Task.Result`, `Task.Wait()`, `.GetAwaiter().GetResult()` in async methods
- Uses semantic analysis to verify the target is `Task`/`Task<T>`
- Category: Reliability, Severity: Warning

### Task 3: MDA002 — Mutable Record Warning
- Detect record types with properties that have `set` accessors (not `init`)
- Category: Design, Severity: Warning

### Task 4: MDA003 — DateTime.Now Detection
- Detect `DateTime.Now` and `DateTime.UtcNow` member access
- Suggest `TimeProvider` instead
- Category: Design, Severity: Info

### Task 5: MDA004 — CancellationToken Propagation
- Detect async methods with a `CancellationToken` parameter
- Check if async calls within the body have overloads accepting `CancellationToken`
  but the token is not passed
- Simplified: detect calls that accept `CancellationToken` where it's available but not passed
- Category: Reliability, Severity: Warning

### Task 6: MDA005 — IAsyncDisposable Misuse
- Detect `using` statements (non-await) where the type implements `IAsyncDisposable`
- Suggest `await using` instead
- Category: Usage, Severity: Warning

### Task 7: MDA006 — String Interpolation in Logging
- Detect `ILogger.Log*($"...")` calls using string interpolation
- Suggest structured logging templates instead
- Category: Usage, Severity: Warning

### Task 8: Tests
- One test class per analyzer
- Positive tests (should report diagnostic)
- Negative tests (should not report diagnostic)
- Edge case tests

### Task 9: Polish
- Ensure all builds clean
- Format code
- Verify NuGet packaging works

### Task 10: Documentation & CI
- README.md
- GitHub Actions CI workflow
- LICENSE file
