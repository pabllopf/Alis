File: 1_Presentation/Extension/Updater/src/UpdateManager.cs
CoverageBefore: 91.4% (Sonar report; 29 uncovered lines / 22 uncovered conditions)
CoverageAfter: unknown (not measured; no cobertura generated)
TestsAdded: UpdateManagerZipGuardCoverageTest.ExtractZip_WithPathTraversalEntry_Throws (passed, net8.0 filtered run)
Commit: NONE (orchestrator commits)
Status: BLOCKED_BY_PRODUCTION_CODE — remaining uncovered paths include ExecuteShellCommand (real /bin/bash process execution, no seam) and other zip defensive guards/workflow branches requiring crafted archives or real HTTP/download/install side effects not safely/reliably reachable under strict no-src/no-side-effect rules; added a focused test for the reachable path-traversal guard.
