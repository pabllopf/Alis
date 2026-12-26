cd ../../../


set "version=6.0.0"
set "publishDir=.\.publish\%version%"

rem Create output folder
if not exist "%publishDir%" mkdir "%publishDir%"

rem Iterate all .csproj files and pack them except excluded ones
for /r %%f in (*.csproj) do (
    set "project=%%f"
    call :ProcessProject "%%f"
)

goto :eof

:ProcessProject
set "proj=%~1"

echo %proj% | findstr /i /r "\.Template\. \.App\. \.Test\. \.Benchmark \.Sample\." >nul
if %errorlevel%==0 (
    rem Matches exclusions -> skip
    goto :eof
)

echo Packing %proj%
dotnet pack "%proj%" -c Release -o "%publishDir%" /p:AssemblyVersion=%version%
goto :eof


cd ./docs/scripts/windows
