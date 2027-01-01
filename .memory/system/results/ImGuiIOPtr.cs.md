# ImGuiIOPtr.cs Coverage Result

File: 1_Presentation/Extension/Graphic/Ui/src/ImGuiIOPtr.cs
CoverageBefore: 95.6%
CoverageAfter: pending SonarCloud refresh
TestsAdded: 0
Commit: test: ImGuiIOPtr.cs
Status: BLOCKED_BY_PRODUCTION_CODE

## Summary
The remaining uncovered lines are the successful KeysData, MouseClickedPos and MouseDragMaxDistanceAbs getters, which cannot run because ImGuiIo exposes properties rather than marshallable fields and Marshal.OffsetOf always throws.
