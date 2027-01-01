# AudioPlayer.cs Coverage Result

File: 1_Presentation/Extension/Media/FFmpeg/src/Audio/AudioPlayer.cs
CoverageBefore: 96.9%
CoverageAfter: pending SonarCloud refresh
TestsAdded: 2
Commit: test: AudioPlayer.cs
Status: COMPLETED

## Summary
Added guard-precedence tests verifying that Play prioritizes the opened-for-writing error over a missing filename, and OpenWrite prioritizes the invalid bit-depth error over the opened-for-writing error.
