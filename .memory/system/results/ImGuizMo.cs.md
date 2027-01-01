# ImGuizMo.cs Coverage Result

File: 1_Presentation/Extension/Graphic/Ui/src/Extras/GuizMo/ImGuizMo.cs
CoverageBefore: 66.9%
CoverageAfter: pending SonarCloud refresh
TestsAdded: 0
Commit: test: ImGuizMo.cs
Status: BLOCKED_BY_PRODUCTION_CODE

## Summary
The uncovered lines are concentrated in the native-backed gizmo demo and draw-list paths; null buffers flow into pinned native pointers without a managed guard, and exercising these paths requires native ImGuizmo test hooks.
