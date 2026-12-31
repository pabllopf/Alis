# ImPlotP18.cs Coverage Result

File: 1_Presentation/Extension/Graphic/Ui/src/Extras/Plot/ImPlotP18.cs
CoverageBefore: 80.0%
CoverageAfter: pending SonarCloud refresh
TestsAdded: 1
Commit: test: ImPlotP18.cs
Status: COMPLETED

## Summary
Added a native-unavailable fallback test that invokes every PlotHistogram2D, PlotImage and PlotInfLines overload so managed call sites remain covered when cimgui cannot be loaded.
