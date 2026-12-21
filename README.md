IxMilia.Dwg
===========

A portable .NET library for reading and writing DWG files.

## Supported DWG versions

The library supports DWG R13 (AC1012), R14 (AC1014), and R2000 (AC1015).

## Target frameworks

The library targets `net10.0` and `netstandard2.0`.

## Building and testing

The repository pins the .NET SDK to 10.0.405 in `global.json` and uses PowerShell 7 for its build scripts.

Run the following from the repository root to generate source code, restore dependencies, build, run tests, and create a NuGet package:

```powershell
.\build-and-test.ps1
```

To build and package without running tests:

```powershell
.\build-and-test.ps1 -configuration Release -noTest
```

The generated package is written under `artifacts\packages`.

When changing the DWG generator or its specifications, run `.\generate-code.ps1` before making related library or test changes. Do not edit generated source files directly; edit the generator or its input specifications and regenerate them.

## DWG format references

References for the closed DWG format are published by the [Open Design Alliance](https://www.opendesign.com/):

- [R13–R14 DWG specification](http://www.idea2ic.com/File_Formats/AutoCAD%20R13:R14%20DWG%20File%20Specification.pdf)
- [Full DWG specification (R13–R2018)](http://www.opendesign.com/files/guestdownloads/OpenDesign_Specification_for_.dwg_files.pdf)
