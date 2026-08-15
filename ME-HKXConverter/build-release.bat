@echo off

setlocal
rem This command creates the release withoth packing everything into a single exe file.
rem dotnet publish src\ME.HkxConverter.Cli\ME.HkxConverter.Cli.csproj --configuration Release --runtime win-x64 --self-contained false --disable-build-servers --output src\ME.HkxConverter.Cli\publish\win-x64 -p:PlatformTarget=x64

rem This command creates the release packing everything into a single exe file.
dotnet publish src\ME.HkxConverter.Cli\ME.HkxConverter.Cli.csproj -c Release -r win-x64 --self-contained true --output src\ME.HkxConverter.Cli\publish\win-x64 /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true /p:IncludeAllContentForSelfExtract=true /p:DebugType=embedded /p:PlatformTarget=x64 --disable-build-servers

if errorlevel 1 exit /b %errorlevel%
echo.
echo Release output in: src\ME.HkxConverter.Cli\publish\win-x64

pause