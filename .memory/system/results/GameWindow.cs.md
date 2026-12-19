File: 1_Presentation/Extension/Graphic/Glfw/src/GameWindow.cs
CoverageBefore: 40% (Sonar, 6 uncovered lines)
CoverageAfter: 40% (unchanged)
TestsAdded: 0
Commit: NONE (orchestrator commits)
Status: BLOCKED_BY_PRODUCTION_CODE - thin wrapper over NativeWindow; all constructors require a real native GLFW window/GL context on the macOS main thread; existing execution tests no-op without the startup hook
