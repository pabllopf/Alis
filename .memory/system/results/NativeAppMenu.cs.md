# NativeAppMenu.cs Coverage Result

File: 4_Operation/Graphic/src/Platforms/NativeAppMenu.cs
CoverageBefore: 43.0%
CoverageAfter: pending SonarCloud refresh
TestsAdded: 0
Commit: test: NativeAppMenu.cs
Status: BLOCKED_BY_PRODUCTION_CODE

## Summary
The uncovered lines are the native AppKit menu installation path bound to Objective-C runtime calls with no injectable native boundary; attempting to install a menu in the test host hangs. Covering this path requires production test seams.
