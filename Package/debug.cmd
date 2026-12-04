@echo off
set TargetFramework=%1
set ProjectName=%2
if "%OQTANE_FRAMEWORK_PATH%"=="" set "OQTANE_FRAMEWORK_PATH=..\..\oqtane.framework"

XCOPY "..\Client\bin\Debug\%TargetFramework%\%ProjectName%.Client.Oqtane.dll" "%OQTANE_FRAMEWORK_PATH%\Oqtane.Server\bin\Debug\%TargetFramework%\" /Y
XCOPY "..\Client\bin\Debug\%TargetFramework%\%ProjectName%.Client.Oqtane.pdb" "%OQTANE_FRAMEWORK_PATH%\Oqtane.Server\bin\Debug\%TargetFramework%\" /Y
XCOPY "..\Server\bin\Debug\%TargetFramework%\%ProjectName%.Server.Oqtane.dll" "%OQTANE_FRAMEWORK_PATH%\Oqtane.Server\bin\Debug\%TargetFramework%\" /Y
XCOPY "..\Server\bin\Debug\%TargetFramework%\%ProjectName%.Server.Oqtane.pdb" "%OQTANE_FRAMEWORK_PATH%\Oqtane.Server\bin\Debug\%TargetFramework%\" /Y
XCOPY "..\Shared\bin\Debug\%TargetFramework%\%ProjectName%.Shared.Oqtane.dll" "%OQTANE_FRAMEWORK_PATH%\Oqtane.Server\bin\Debug\%TargetFramework%\" /Y
XCOPY "..\Shared\bin\Debug\%TargetFramework%\%ProjectName%.Shared.Oqtane.pdb" "%OQTANE_FRAMEWORK_PATH%\Oqtane.Server\bin\Debug\%TargetFramework%\" /Y
XCOPY "..\Abstractions\bin\Debug\%TargetFramework%\StudioElf.WebhookHub.Abstractions.dll" "%OQTANE_FRAMEWORK_PATH%\Oqtane.Server\bin\Debug\%TargetFramework%\" /Y
XCOPY "..\Abstractions\bin\Debug\%TargetFramework%\StudioElf.WebhookHub.Abstractions.pdb" "%OQTANE_FRAMEWORK_PATH%\Oqtane.Server\bin\Debug\%TargetFramework%\" /Y
XCOPY "..\Server\wwwroot\*" "%OQTANE_FRAMEWORK_PATH%\Oqtane.Server\wwwroot\_content\%ProjectName%\" /Y /S /I
