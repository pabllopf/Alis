# ImFontAtlasPtr.cs Coverage Result

File: 1_Presentation/Extension/Graphic/Ui/src/ImFontAtlasPtr.cs
CoverageBefore: 99.5%
CoverageAfter: pending SonarCloud refresh
TestsAdded: 0
Commit: test: ImFontAtlasPtr.cs
Status: BLOCKED_BY_PRODUCTION_CODE

## Summary
The remaining uncovered branch is the zero-pointer fallback in GetCustomRectByIndex, unreachable because the native ImGui API asserts on invalid indices and always returns a non-null rectangle address for valid calls.
