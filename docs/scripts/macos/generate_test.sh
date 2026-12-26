#!/bin/bash

# Runs the tests and collects coverage data for each test project
#dotnet test ./alis.sln -f net6.0 /p:CollectCoverage=true /p:CoverletOutputFormat=opencover

# Find all coverage XML files in the solution
coverage_files=$(find . -path '*test*' -name 'coverage.net6.0.xml' | tr '\n' ';')

# Check whether coverage files were found
if [ -z "$coverage_files" ]; then
    echo "No coverage files found."
    exit 1
fi

# Combine all coverage files into one
reportgenerator "-reports:${coverage_files}" "-targetdir:./coverage" -reporttypes:Cobertura

# Rename the generated coverage file to coverage.xml
mv ./coverage/Cobertura.xml ./coverage/coverage.xml
