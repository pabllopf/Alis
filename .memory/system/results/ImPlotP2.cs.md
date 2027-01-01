# ImPlotP2.cs Coverage Result

File: 1_Presentation/Extension/Graphic/Ui/src/Extras/Plot/ImPlotP2.cs
CoverageBefore: 79.1%
CoverageAfter: pending SonarCloud refresh
TestsAdded: 0
Commit: test: ImPlotP2.cs
Status: BLOCKED_BY_PRODUCTION_CODE

## Summary
The uncovered PlotBarGroups loops require valid native ImPlot state and null label elements are marshaled as empty strings without a managed guard, causing native assertion failures; safe coverage requires production validation or a native context seam.
