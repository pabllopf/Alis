File: 4_Operation/Graphic/src/Platforms/Osx/Native/MacOpenGLContext.cs
CoverageBefore: 0.0%
CoverageAfter: 100% (36/36 lines)
TestsAdded: 1 (bootstrap guard; 6 existing macOS facts now execute real assertions)
Commit: test: MacOpenGLContext.cs
Status: COMPLETED

File: 1_Presentation/Extension/Graphic/Sdl2/src/Mapping/KeyCodes.cs
CoverageBefore: 0% (169 lines reported uncovered; enum declarations only)
CoverageAfter: 0% (no executable statements to cover)
TestsAdded: 0
Commit: NONE (no testable runtime logic)
Status: BLOCKED_BY_PRODUCTION_CODE

File: 1_Presentation/Extension/Graphic/Glfw/src/Vulkan.cs
CoverageBefore: N/A
CoverageAfter: N/A
TestsAdded: 0
Commit: NONE
Status: BLOCKED_BY_PRODUCTION_CODE (native P/Invoke; remaining branches need real Vulkan runtime)

File: 1_Presentation/Extension/Math/HighSpeedPriorityQueue/src/SimplePriorityQueue.cs
CoverageBefore: 99.4% (2 uncovered conditions)
CoverageAfter: 99.4% (unchanged)
TestsAdded: 0
Commit: NONE
Status: BLOCKED_BY_PRODUCTION_CODE (compiler-emitted unreachable continuation after throw inside lock)

File: 1_Presentation/Extension/Graphic/Sfml/src/Render/CircleShape.cs
CoverageBefore: 0.0% (Sonar)
CoverageAfter: not measured locally; 39 existing filtered tests pass
TestsAdded: 0
Commit: NONE
Status: COMPLETED (existing tests already cover managed paths)

File: 1_Presentation/Extension/Graphic/Ui/src/Extras/Plot/ImPlotP18.cs
CoverageBefore: not measured locally
CoverageAfter: not measured locally; 52 new guard tests pass
TestsAdded: 1 (ImPlotP18NullLabelCoverageTests.cs)
Commit: test: ImPlotP18.cs
Status: COMPLETED

File: 1_Presentation/Extension/Media/FFmpeg/src/Video/AudioVideoWriter.cs
CoverageBefore: not measured locally
CoverageAfter: not measured locally
TestsAdded: 0
Commit: NONE
Status: BLOCKED_BY_PRODUCTION_CODE (remaining paths need live ffmpeg process/seam)

File: 2_Application/Alis/src/Core/Ecs/Systems/Manager/Graphic/GraphicManager.cs
CoverageBefore: not measured locally
CoverageAfter: not measured locally; filtered tests pass
TestsAdded: 1 (GraphicManagerOnDrawPreviewTest.cs)
Commit: test: GraphicManager.cs
Status: PARTIAL (native platform/GL paths blocked)

File: 1_Presentation/Extension/Graphic/Sdl2/src/Sdl2Image/SdlImage.cs
CoverageBefore: 0% (Sonar, native-gated)
CoverageAfter: 0% in environments without SDL2_image; 22 filtered tests pass with native lib
TestsAdded: 0
Commit: NONE
Status: BLOCKED_BY_PRODUCTION_CODE (all methods delegate to native P/Invoke; tests gated)

File: 1_Presentation/Extension/Updater/src/UpdateManager.cs
CoverageBefore: 91.4% (Sonar, 29 lines / 22 conditions uncovered)
CoverageAfter: not measured locally; 1 new path-traversal test passes
TestsAdded: 1 (UpdateManagerZipGuardCoverageTest)
Commit: test: UpdateManager.cs
Status: BLOCKED_BY_PRODUCTION_CODE (shell execution, real HTTP, workflow seams)

File: 1_Presentation/Extension/Network/src/WebSocketClientFactory.cs
CoverageBefore: 98.4% (Sonar, 3 uncovered lines)
CoverageAfter: not measured locally; 79 filtered tests pass
TestsAdded: 1 (secure GetStream branch via no-op TLS factory)
Commit: test: WebSocketClientFactory.cs
Status: IMPROVED_BUT_NOT_100 (real TLS handshake needs native integration/seam)

File: 1_Presentation/Extension/Graphic/Glfw/src/GameWindow.cs
CoverageBefore: 40% (Sonar, 6 uncovered lines)
CoverageAfter: 40% (unchanged); 5 passed, 3 skipped filtered
TestsAdded: 0
Commit: NONE
Status: BLOCKED_BY_PRODUCTION_CODE (native GLFW window/context on main thread)

File: 1_Presentation/Extension/Graphic/Sdl2/src/Mapping/SdlInputConst.cs
CoverageBefore: 0% (1 line reported uncovered; const declarations only)
CoverageAfter: 0% (no executable statements)
TestsAdded: 0
Commit: NONE
Status: BLOCKED_BY_PRODUCTION_CODE (declaration-only)

File: 1_Presentation/Extension/Graphic/Sfml/src/Render/RenderStates.cs
CoverageBefore: 0.0% (Sonar; 37 uncovered lines, 4 uncovered conditions)
CoverageAfter: not measured in Sonar; new focused test passes locally
TestsAdded: 1 (RenderStatesPointerMarshalCoverageTests.cs)
Commit: test: RenderStates.cs
Status: COMPLETED

File: 1_Presentation/Extension/Graphic/Sfml/src/Render/SfmlText.cs
CoverageBefore: 0.0% (Sonar; 84 uncovered lines, 10 uncovered conditions)
CoverageAfter: not measured in Sonar; new focused test passes locally
TestsAdded: 1 (SfmlTextFontBindingCoverageTests.cs)
Commit: test: SfmlText.cs
Status: PARTIAL (native Draw dispatch requires main-thread/native hook)

File: 1_Presentation/Extension/Graphic/Sfml/src/Render/Shape.cs
CoverageBefore: 0.0% (Sonar; 60 uncovered lines, 6 uncovered conditions)
CoverageAfter: not measured in Sonar; new focused test passes locally
TestsAdded: 1 (ShapeTextureBindingCoverageTests.cs)
Commit: test: Shape.cs
Status: PARTIAL (native Draw dispatch requires main-thread/native hook)
