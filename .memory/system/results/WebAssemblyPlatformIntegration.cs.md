# WebAssemblyPlatformIntegration.cs Coverage Result

File: 4_Operation/Graphic/src/Platforms/Web/WebAssemblyPlatformIntegration.cs
CoverageBefore: 97.7%
CoverageAfter: pending SonarCloud refresh
TestsAdded: 0
Commit: test: WebAssemblyPlatformIntegration.cs
Status: BLOCKED_BY_PRODUCTION_CODE

## Summary
The remaining uncovered lines are the NativeAOT registration guard, which requires RuntimeFeature.IsDynamicCodeSupported to be false and cannot execute on the JIT macOS test host without a production seam.
