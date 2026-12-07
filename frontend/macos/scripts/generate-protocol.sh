#!/usr/bin/env bash
# Writes the Swift client's generated files (the protocol from the C# types, the texts from the MAUI client's
# resources), then runs the contract tests, which also write Tests/Fixtures again when the samples changed. Run it
# after a change of a protocol model or method, or of a text, and commit what it changed. Needs the .NET 10 SDK.
set -euo pipefail

package="$(cd "$(dirname "$0")/.." && pwd)"
repo="$(cd "$package/../.." && pwd)"
dotnet run --project "$package/codegen/AgentsTray.SwiftGen" -- "$repo"
dotnet test "$package/codegen/AgentsTray.SwiftGen.Tests" --nologo
