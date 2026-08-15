@echo off

REM Drop a single animation HKX file onto
REM this script to convert it to json
REM The skeleton.hkx file must be in 
REM the same directory as the animation.

%~dp0ME.HkxConverter.Cli --animation %1 --variant HKXDS3 --output-format json 
pause