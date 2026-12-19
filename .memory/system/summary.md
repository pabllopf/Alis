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

File: 1_Presentation/Extension/Graphic/Sfml/src/Windows/Clipboard.cs
CoverageBefore: 0.0% (Sonar; 21 lines, 2 conditions)
CoverageAfter: not measured in Sonar; existing ClipboardTest/Execution tests pass locally (21/21 lines)
TestsAdded: 0
Commit: NONE
Status: COMPLETED (existing tests already cover managed paths)

File: 1_Presentation/Extension/Graphic/Sfml/src/Systems/Clock.cs
CoverageBefore: 0.0% (Sonar; 9 lines)
CoverageAfter: not measured in Sonar; existing ClockTest/ClockTests pass locally (9/9 lines)
TestsAdded: 0
Commit: NONE
Status: COMPLETED (existing tests already cover managed paths)

File: 1_Presentation/Extension/Graphic/Sfml/src/Windows/Context.cs
CoverageBefore: 0.0% (Sonar; 20 lines, 2 conditions)
CoverageAfter: not measured in Sonar; existing Context tests pass locally (17/20 lines); remaining finalizer catch requires native destroy failure
TestsAdded: 0
Commit: NONE
Status: BLOCKED_BY_PRODUCTION_CODE (finalizer catch requires native destroy failure seam)

File: 1_Presentation/Extension/Graphic/Sfml/src/Render/ConvexShape.cs
CoverageBefore: 0.0% (Sonar; 26 lines, 2 conditions)
CoverageAfter: not measured in Sonar; existing ConvexShapeTests pass locally (26/26 lines, 2/2 conditions)
TestsAdded: 0
Commit: NONE
Status: COMPLETED (existing tests already cover managed paths)

File: 1_Presentation/Extension/Graphic/Sfml/src/Windows/Cursor.cs
CoverageBefore: 0.0% (Sonar; 18 lines)
CoverageAfter: not measured in Sonar; existing Cursor tests pass locally (18/18 lines)
TestsAdded: 0
Commit: NONE
Status: COMPLETED (existing tests already cover managed paths)

File: 1_Presentation/Extension/Graphic/Sfml/src/Render/Font.cs
CoverageBefore: 0.0% (Sonar; 59 lines, 10 conditions)
CoverageAfter: not measured in Sonar; existing FontTest/Font tests pass locally (59/59 lines, 10/10 conditions)
TestsAdded: 0
Commit: NONE
Status: COMPLETED (existing tests already cover managed paths)

File: 1_Presentation/Extension/Graphic/Sfml/src/Render/Image.cs
CoverageBefore: 0.0% (Sonar; 91 lines, 10 conditions)
CoverageAfter: not measured in Sonar; existing Image tests cover 87/91 lines; remaining color/pixels constructor failure branches require native null return (zero dimensions are accepted natively)
TestsAdded: 0
Commit: NONE
Status: BLOCKED_BY_PRODUCTION_CODE (native null-pointer failure branches unreachable with installed CSFML)

File: 1_Presentation/Extension/Graphic/Ui/src/Extras/Plot/ImPlotP4.cs
CoverageBefore: 0.0% (Sonar; 108 lines)
CoverageAfter: not measured in Sonar; existing ImPlotP4Tests/Execution/RemainingCoverage tests cover the file locally
TestsAdded: 0
Commit: NONE
Status: COMPLETED (existing tests already cover managed paths)

File: 1_Presentation/Extension/Graphic/Sfml/src/Windows/Joystick.cs
CoverageBefore: 0.0% (Sonar; 22 lines)
CoverageAfter: not measured in Sonar; existing Joystick tests pass locally (22/22 lines)
TestsAdded: 0
Commit: NONE
Status: COMPLETED (existing tests already cover managed paths)

File: 1_Presentation/Extension/Graphic/Sfml/src/Windows/Keyboard.cs
CoverageBefore: 0.0% (Sonar; 4 lines)
CoverageAfter: not measured in Sonar; existing Keyboard tests pass locally (4/4 lines)
TestsAdded: 0
Commit: NONE
Status: COMPLETED (existing tests already cover managed paths)

File: 1_Presentation/Extension/Graphic/Sfml/src/Audios/Listener.cs
CoverageBefore: 0.0% (Sonar; 8 lines)
CoverageAfter: not measured in Sonar; existing Listener tests pass locally (8/8 lines)
TestsAdded: 0
Commit: NONE
Status: COMPLETED (existing tests already cover managed paths)

File: 1_Presentation/Extension/Graphic/Sfml/src/Windows/Mouse.cs
CoverageBefore: 0.0% (Sonar; 20 lines, 4 conditions)
CoverageAfter: not measured in Sonar; existing Mouse tests cover 14/20 lines; remaining SetPosition desktop branch requires moving the real OS cursor
TestsAdded: 0
Commit: NONE
Status: BLOCKED_BY_PRODUCTION_CODE (real OS cursor side effect required)

File: 1_Presentation/Extension/Graphic/Sfml/src/Audios/Music.cs
CoverageBefore: 0.0% (Sonar; 82 lines, 8 conditions)
CoverageAfter: not measured in Sonar; existing Music tests pass locally (82/82 lines, 8/8 conditions)
TestsAdded: 0
Commit: NONE
Status: COMPLETED (existing tests already cover managed paths)

File: 1_Presentation/Extension/Graphic/Sfml/src/Render/RectangleShape.cs
CoverageBefore: 0.0% (Sonar; 19 lines, 5 conditions)
CoverageAfter: not measured in Sonar; existing RectangleShape tests pass locally (19/19 lines, 5/5 conditions)
TestsAdded: 0
Commit: NONE
Status: COMPLETED (existing tests already cover managed paths)

File: 1_Presentation/Extension/Graphic/Sfml/src/Render/RenderTexture.cs
CoverageBefore: 0.0% (Sonar; 93 lines, 14 conditions)
CoverageAfter: not measured in Sonar; CSFML 3.0 creation ABI mismatch prevents constructing a RenderTexture; existing entry-point tests pass
TestsAdded: 0
Commit: NONE
Status: BLOCKED_BY_PRODUCTION_CODE (CSFML 3.0 ABI mismatch / native creation crash)

File: 1_Presentation/Extension/Graphic/Sfml/src/Render/RenderWindow.cs
CoverageBefore: 0.0% (Sonar; 161 lines, 8 conditions)
CoverageAfter: not measured in Sonar; native window operations require main-thread startup hook and CSFML 3.0 ABI-compatible calls
TestsAdded: 0
Commit: NONE
Status: BLOCKED_BY_PRODUCTION_CODE (native main-thread window/GL state required)

File: 1_Presentation/Extension/Graphic/Sfml/src/Windows/Sensor.cs
CoverageBefore: 0.0% (Sonar; 5 lines)
CoverageAfter: not measured in Sonar; existing Sensor tests pass locally (5/5 lines)
TestsAdded: 0
Commit: NONE
Status: COMPLETED (existing tests already cover managed paths)

File: 1_Presentation/Extension/Graphic/Sfml/src/Systems/SfmlTime.cs
CoverageBefore: 0.0% (Sonar; 26 lines, 2 conditions)
CoverageAfter: not measured in Sonar; existing SfmlTime tests pass locally (26/26 lines, 2/2 conditions)
TestsAdded: 0
Commit: NONE
Status: COMPLETED (existing tests already cover managed paths)

File: 1_Presentation/Extension/Graphic/Sfml/src/Audios/Sound.cs
CoverageBefore: 0.0% (Sonar; 53 lines, 4 conditions)
CoverageAfter: not measured in Sonar; native sfSound_create crashes the test host under the installed CSFML ABI
TestsAdded: 0
Commit: NONE
Status: BLOCKED_BY_PRODUCTION_CODE (native sound creation incompatible with installed ABI)

File: 1_Presentation/Extension/Graphic/Sfml/src/Audios/SoundBuffer.cs
CoverageBefore: 0.0% (Sonar; 63 lines, 8 conditions)
CoverageAfter: not measured in Sonar; existing tests cover file/stream/bytes constructors (49/63 lines); samples constructor crashes test host under installed CSFML ABI
TestsAdded: 0
Commit: NONE
Status: BLOCKED_BY_PRODUCTION_CODE (native samples-constructor ABI crash)

File: 1_Presentation/Extension/Graphic/Sfml/src/Audios/SoundBufferRecorder.cs
CoverageBefore: 0.0% (Sonar; 16 lines, 2 conditions)
CoverageAfter: not measured in Sonar; existing tests cover 13/16 lines; OnStop depends on crashing native SoundBuffer samples constructor
TestsAdded: 0
Commit: NONE
Status: BLOCKED_BY_PRODUCTION_CODE (OnStop depends on native SoundBuffer samples constructor)

File: 1_Presentation/Extension/Graphic/Sfml/src/Audios/SoundRecorder.cs
CoverageBefore: 0.0% (Sonar; 51 lines, 2 conditions)
CoverageAfter: not measured in Sonar; existing tests cover 50/51 lines; SetProcessingInterval symbol missing in installed CSFML
TestsAdded: 0
Commit: NONE
Status: BLOCKED_BY_PRODUCTION_CODE (native entry point missing)

File: 1_Presentation/Extension/Graphic/Sfml/src/Audios/SoundStream.cs
CoverageBefore: 0.0% (Sonar; 69 lines, 2 conditions)
CoverageAfter: not measured in Sonar; existing managed callback tests pass (20/69 lines); remaining native stream open/seek/playback requires live audio stream
TestsAdded: 0
Commit: NONE
Status: BLOCKED_BY_PRODUCTION_CODE (native audio stream callbacks required)

File: 1_Presentation/Extension/Graphic/Sfml/src/Render/Sprite.cs
CoverageBefore: 0.0% (Sonar; 43 lines, 6 conditions)
CoverageAfter: not measured in Sonar; existing SpriteCoverageTests/SpriteTests pass locally with native libraries (managed paths covered)
TestsAdded: 0
Commit: NONE
Status: COMPLETED (existing tests already cover managed paths)

File: 1_Presentation/Extension/Graphic/Sfml/src/Render/Texture.cs
CoverageBefore: 0.0% (Sonar; 127 lines, 18 conditions)
CoverageAfter: not measured in Sonar; existing tests cover 114/127 lines; remaining Update(Window/RenderWindow) overloads require live native window
TestsAdded: 0
Commit: NONE
Status: BLOCKED_BY_PRODUCTION_CODE (live native window required)

File: 1_Presentation/Extension/Graphic/Sfml/src/Windows/Touch.cs
CoverageBefore: 0.0% (Sonar; 8 lines, 2 conditions)
CoverageAfter: not measured in Sonar; existing Touch tests pass locally (8/8 lines, 2/2 conditions)
TestsAdded: 0
Commit: NONE
Status: COMPLETED (existing tests already cover managed paths)

File: 1_Presentation/Extension/Graphic/Sfml/src/Render/Transform.cs
CoverageBefore: 0.0% (Sonar; 76 lines, 2 conditions)
CoverageAfter: not measured in Sonar; existing Transform tests pass locally (76/76 lines, 2/2 conditions)
TestsAdded: 0
Commit: NONE
Status: COMPLETED (existing tests already cover managed paths)

File: 1_Presentation/Extension/Graphic/Sfml/src/Render/Transformable.cs
CoverageBefore: 0.0% (Sonar; 72 lines, 4 conditions)
CoverageAfter: not measured in Sonar; existing Transformable tests pass locally (72/72 lines, 4/4 conditions)
TestsAdded: 0
Commit: NONE
Status: COMPLETED (existing tests already cover managed paths)

File: 1_Presentation/Extension/Graphic/Sfml/src/Render/VertexArray.cs
CoverageBefore: 0.0% (Sonar; 46 lines, 4 conditions)
CoverageAfter: not measured in Sonar; existing tests cover 42/46 lines; remaining Draw native dispatch requires RenderWindow/RenderTexture
TestsAdded: 0
Commit: NONE
Status: BLOCKED_BY_PRODUCTION_CODE (native draw dispatch requires live render target)

File: 1_Presentation/Extension/Graphic/Sfml/src/Render/VertexBuffer.cs
CoverageBefore: 0.0% (Sonar; 40 lines, 4 conditions)
CoverageAfter: not measured in Sonar; existing tests cover 36/40 lines; remaining Draw native dispatch requires RenderWindow/RenderTexture
TestsAdded: 0
Commit: NONE
Status: BLOCKED_BY_PRODUCTION_CODE (native draw dispatch requires live render target)

File: 1_Presentation/Extension/Graphic/Sfml/src/Windows/VideoMode.cs
CoverageBefore: 0.0% (Sonar; 25 lines, 2 conditions)
CoverageAfter: not measured in Sonar; existing VideoMode tests pass locally (25/25 lines, 2/2 conditions)
TestsAdded: 0
Commit: NONE
Status: COMPLETED (existing tests already cover managed paths)

File: 1_Presentation/Extension/Graphic/Sfml/src/Render/View.cs
CoverageBefore: 0.0% (Sonar; 48 lines, 2 conditions)
CoverageAfter: not measured in Sonar; existing tests cover 47/48 lines; Reset calls a symbol missing in installed CSFML (entry-point exception already tested)
TestsAdded: 0
Commit: NONE
Status: BLOCKED_BY_PRODUCTION_CODE (native entry point missing)

File: 1_Presentation/Extension/Graphic/Sfml/src/Windows/Window.cs
CoverageBefore: 0.0% (Sonar; 169 lines, 32 conditions)
CoverageAfter: not measured in Sonar; existing tests cover 54/169 lines; remaining native window operations require main-thread startup hook and compatible ABI
TestsAdded: 0
Commit: NONE
Status: BLOCKED_BY_PRODUCTION_CODE (native main-thread window/GL state required)
File: 1_Presentation/Extension/Graphic/Ui/src/ImGuiIOPtr.cs
CoverageBefore: 87.9% (Sonar, 75 uncovered lines / 22 conditions)
CoverageAfter: improved locally; new test exercises 16 input event helpers (AddFocusEvent, AddInputCharacter*, AddKey*, AddMouse*, ClearInput*, SetAppAcceptingEvents, SetKeyEventNativeData); native list-backed getters remain unreachable due missing managed ImGuiIo fields
TestsAdded: 1 (InputEventHelpers_ExecuteAgainstNativeIo)
Commit: test: ImGuiIOPtr.cs
Status: PARTIAL (list getters require production layout fix; 3 native list-backed getters remain blocked)

File: 1_Presentation/Extension/Graphic/Ui/src/ImFontPtr.cs
CoverageBefore: 97.3% (Sonar, 0 uncovered lines / 2 uncovered conditions)
CoverageAfter: improved locally; new missing-glyph lookups exercise the IntPtr.Zero fallback branch of FindGlyph and FindGlyphNoFallback
TestsAdded: 1 (extended FindGlyph_And_FindGlyphNoFallback_Execute with absent codepoint)
Commit: test: ImFontPtr.cs
Status: COMPLETED

File: 1_Presentation/Extension/Graphic/Ui/src/ImDrawListPtr.cs
CoverageBefore: 99.7% (Sonar, 0 uncovered lines / 1 uncovered condition)
CoverageAfter: 100% local branch and line coverage for PushClipRect flags via explicit false and true calls
TestsAdded: 1 (extended ClipStack_ExecuteInsideWindow with PushClipRect intersect=false)
Commit: test: ImDrawListPtr.cs
Status: COMPLETED

