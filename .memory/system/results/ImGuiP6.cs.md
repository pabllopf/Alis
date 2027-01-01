# ImGuiP6.cs Coverage Result

File: 1_Presentation/Extension/Graphic/Ui/src/ImGuiP6.cs
CoverageBefore: 96.7%
CoverageAfter: pending SonarCloud refresh
TestsAdded: 0
Commit: test: ImGuiP6.cs
Status: BLOCKED_BY_PRODUCTION_CODE

## Summary
The remaining uncovered lines are return statements after native calls that throw before returning: the InputInt3 binding uses an unresolved entry point and the ListBox bindings fail jagged-array marshalling. Reaching those return lines requires production native binding changes.
