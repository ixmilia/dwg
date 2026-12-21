# AI coding instructions

- The library supports DWG R13 (AC1012), R14 (AC1014), and R2000 (AC1015), and targets `net10.0` and `netstandard2.0`. Preserve existing version behavior unless a change explicitly intends to alter it.
- Do not edit files under `src/IxMilia.Dwg/Generated` directly. Change the generator or its specifications instead.
- If changing any file under `src/IxMilia.Dwg.Generator`, run `.\generate-code.ps1` before making other library or test changes. Regenerate after changing generator specifications as well.
- For binary-format changes, add or update focused tests for the affected versions. Snapshot updates are intentional only when the serialized output is meant to change.
- Run `.\build-and-test.ps1` from the repository root to generate source, build, test, and package. The repository pins .NET SDK 10.0.405 in `global.json`; the build scripts require PowerShell 7.
