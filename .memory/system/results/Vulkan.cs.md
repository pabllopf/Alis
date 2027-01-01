# Vulkan.cs Coverage Result

File: 1_Presentation/Extension/Graphic/Glfw/src/Vulkan.cs
CoverageBefore: 45.5%
CoverageAfter: pending SonarCloud refresh
TestsAdded: 0
Commit: test: Vulkan.cs
Status: BLOCKED_BY_PRODUCTION_CODE

## Summary
The uncovered list-decoding loop is only reachable when the native GLFW library reports available Vulkan instance extensions; no injectable seam exists to supply that native result in tests.
