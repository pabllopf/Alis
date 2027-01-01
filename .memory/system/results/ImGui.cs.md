# ImGui.cs Coverage Result

File: 1_Presentation/Extension/Graphic/Ui/src/ImGui.cs
CoverageBefore: 97.5%
CoverageAfter: pending SonarCloud refresh
TestsAdded: 1
Commit: test: ImGui.cs
Status: BLOCKED_BY_PRODUCTION_CODE

## Summary
Added shim-backed coverage for the SliderFloat4 flags overload and DockBuilderSetNodeFlags. TableGetColumnName remains uncovered because its native binding returns byte[] and fails marshalling before the wrapper completes; fixing it requires a production binding change.
