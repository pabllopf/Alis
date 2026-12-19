File: 1_Presentation/Extension/Graphic/Ui/src/ImGuiIOPtr.cs
CoverageBefore: 87.9% (Sonar, 75 uncovered lines / 22 conditions)
CoverageAfter: improved locally; new test exercises 16 input event helpers (AddFocusEvent, AddInputCharacter*, AddKey*, AddMouse*, ClearInput*, SetAppAcceptingEvents, SetKeyEventNativeData); native list-backed getters remain unreachable due missing managed ImGuiIo fields
TestsAdded: 1 (InputEventHelpers_ExecuteAgainstNativeIo)
Commit: test: ImGuiIOPtr.cs
Status: PARTIAL (list getters require production layout fix; 3 native list-backed getters remain blocked)

