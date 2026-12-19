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
