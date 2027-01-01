# ImGuiP3.cs Coverage Result

File: 1_Presentation/Extension/Graphic/Ui/src/ImGuiP3.cs
CoverageBefore: 99.6%
CoverageAfter: pending SonarCloud refresh
TestsAdded: 0
Commit: test: ImGuiP3.cs
Status: BLOCKED_BY_PRODUCTION_CODE

## Summary
The remaining uncovered branches are the zero-pointer fallbacks in GetDragDropPayload and GetStateStorage, which require either an active native drag-drop session or an uninitialized ImGui context and have no injectable seam without production changes.
