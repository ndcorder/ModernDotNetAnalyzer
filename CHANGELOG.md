# Changelog

## v1.0.0 — Initial Release

### New Features

- **Async Deadlock Detection (MDA001)**: Flags `Task.Result`, `Task.Wait()`, and `.GetAwaiter().GetResult()` inside async methods. These patterns cause deadlocks — use `await` instead.

- **Mutable Record Warning (MDA002)**: Warns when record types use `set` instead of `init` on properties. Mutable properties on records defeat structural equality guarantees.

- **DateTime.Now Detection (MDA003)**: Flags `DateTime.Now` and `DateTime.UtcNow` usage and suggests `TimeProvider` (introduced in .NET 8) for better testability.

- **CancellationToken Propagation (MDA004)**: Detects async methods that accept a `CancellationToken` but don't pass it to inner async calls that support cancellation.

- **IAsyncDisposable Misuse (MDA005)**: Warns when types implementing `IAsyncDisposable` are disposed with `using` instead of `await using`.

- **String Interpolation in Logging (MDA006)**: Catches `logger.LogInformation($"...")` calls where structured logging templates should be used. Works with both direct `ILogger` methods and `LoggerExtensions` extension methods.

### Bug Fixes

- Fixed MDA006 to correctly detect logging calls made through `LoggerExtensions` extension methods, matching real-world Microsoft.Extensions.Logging usage patterns.

### Project

- Ships as a NuGet analyzer package — install with `dotnet add package ModernDotNetAnalyzer` and it works automatically at build time with zero configuration.
- All severity levels are configurable via `.editorconfig`.
- GitHub Actions CI workflow included.
- MIT licensed.
