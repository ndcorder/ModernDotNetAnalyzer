# ModernDotNetAnalyzer - Project Conventions

## Project Structure
- `src/ModernDotNetAnalyzer/` — Roslyn analyzer library (netstandard2.0)
- `tests/ModernDotNetAnalyzer.Tests/` — xUnit test project (net9.0)

## Coding Style
- C# with nullable reference types enabled
- Use file-scoped namespaces
- Each analyzer in its own file under `Analyzers/` directory
- Diagnostic IDs: MDA001-MDA006
- Categories: Reliability, Design, Usage

## Commit Format
- `feat:` new analyzer or feature
- `fix:` bug fix
- `test:` test additions/changes
- `docs:` documentation
- `chore:` project setup, CI, tooling
- `refactor:` code cleanup

## Test Patterns
- Use `Microsoft.CodeAnalysis.CSharp.Analyzer.Testing` for analyzer tests
- Each analyzer has a corresponding `*Tests.cs` file
- Test both positive cases (should warn) and negative cases (should not warn)

## Build Commands
- `dotnet build` — build all
- `dotnet test` — run tests
- `dotnet pack src/ModernDotNetAnalyzer` — create NuGet package
