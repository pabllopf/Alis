# ImGuiIOPtr.cs Coverage Result

File: 1_Presentation/Extension/Graphic/Ui/src/ImGuiIOPtr.cs
CoverageBefore: 94.8%
CoverageAfter: pending SonarCloud refresh
TestsAdded: 15
Commit: test: ImGuiIOPtr.cs
Status: COMPLETED

## Summary
Added non-native-gated coverage for every ImGuiIoPtr input helper (focus, character, key, mouse, clear, accepting-events and native-data methods), exercising both boolean branches and the UTF-8 null/empty guards while falling back to missing-library assertions when cimgui is absent.
