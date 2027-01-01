# ImGui.cs Coverage Result

File: 1_Presentation/Extension/Graphic/Ui/src/ImGui.cs
CoverageBefore: 99.0%
CoverageAfter: pending SonarCloud refresh
TestsAdded: 0
Commit: test: ImGui.cs
Status: BLOCKED_BY_PRODUCTION_CODE

## Summary
The remaining uncovered line and branch are the null-pointer fallback in TableGetSortSpecs, unreachable because the native ImGui implementation asserts when queried outside an active table and aborts the process instead of returning a null pointer.
