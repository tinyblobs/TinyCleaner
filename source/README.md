# TinyCleaner

One click throws out everything that can go. C# for the .NET that comes with Windows.

- `TinyCleaner.cs`: everything. The comment at the top explains how it works.
- `TinyCleaner.ico` and `TinyCleaner.manifest`: the icon, and the request for administrator rights.
  `tools/icon.ps1` makes the icon, with a test build that draws him.

## Build

Run `build.cmd`. It uses the compiler that comes with Windows.
The version is near the top of `TinyCleaner.cs`. Close TinyCleaner first.

## Test

Never test with the real one: it empties Downloads for good. `build.cmd some\test.exe /define:TEST` makes a
version that only touches things planted in C:\TinyCleanerTest. Set TINYCLEANER_SITE to a site of your own
to test "Get HiBit" without bothering hibitsoft.ir.
