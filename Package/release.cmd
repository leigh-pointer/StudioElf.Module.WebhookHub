@echo off
set TargetFramework=%1
set ProjectName=%2
if "%OQTANE_FRAMEWORK_PATH%"=="" set "OQTANE_FRAMEWORK_PATH=..\..\oqtane.framework"

del "*.nupkg"
"%OQTANE_FRAMEWORK_PATH%\oqtane.package\FixProps.exe"
"%OQTANE_FRAMEWORK_PATH%\oqtane.package\nuget.exe" pack %ProjectName%.nuspec -Properties targetframework=%TargetFramework%;projectname=%ProjectName%
XCOPY "*.nupkg" "%OQTANE_FRAMEWORK_PATH%\Oqtane.Server\Packages\" /Y
