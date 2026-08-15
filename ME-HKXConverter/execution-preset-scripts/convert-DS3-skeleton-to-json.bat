@echo off

REM Drop a skeleton HKX file onto
REM this script to convert it to json

%~dp0ME.HkxConverter.Cli --skeleton %1 --variant HKXDS3 --output-format json 
pause