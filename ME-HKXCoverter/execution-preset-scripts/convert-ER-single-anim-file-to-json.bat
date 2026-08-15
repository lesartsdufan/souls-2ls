@echo off

REM Drop a single animation HKX file 
REM and the compendium onto this script
REM to convert it to JSON.

if /I "%~x1"==".compendium" (
    set "compendium=%~1"
    set "inputFile=%~2"
) else (
    set "compendium=%~2"
    set "inputFile=%~1"
)

echo Converting animation %inputFile%
echo With compendium animation %compendium%

"%~dp0\ME.HkxConverter.Cli" --animation "%inputFile%" --compendium "%compendium%" --tagfile --output-format json

pause
