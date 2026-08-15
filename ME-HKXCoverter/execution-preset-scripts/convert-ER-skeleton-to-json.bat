@echo off

REM Drop a skeleton HKX file 
REM and the compendium onto this script
REM to convert it to JSON.

if /I "%~x1"==".compendium" (
    set "compendium=%~1"
    set "inputFile=%~2"
) else (
    set "compendium=%~2"
    set "inputFile=%~1"
)

echo Converting skeleton %inputFile%
echo With compendium animation %compendium%

"%~dp0ME.HkxConverter.Cli" --skeleton "%inputFile%" --compendium "%compendium%" --tagfile --output-format json

pause
