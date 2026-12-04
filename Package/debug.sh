#!/bin/bash

TargetFramework=$1
ProjectName=$2
: "${OQTANE_FRAMEWORK_PATH:=../../oqtane.framework}"

cp -f "../Client/bin/Debug/$TargetFramework/${ProjectName}.Client.Oqtane.dll" "$OQTANE_FRAMEWORK_PATH/Oqtane.Server/bin/Debug/$TargetFramework/"
cp -f "../Client/bin/Debug/$TargetFramework/${ProjectName}.Client.Oqtane.pdb" "$OQTANE_FRAMEWORK_PATH/Oqtane.Server/bin/Debug/$TargetFramework/"
cp -f "../Server/bin/Debug/$TargetFramework/${ProjectName}.Server.Oqtane.dll" "$OQTANE_FRAMEWORK_PATH/Oqtane.Server/bin/Debug/$TargetFramework/"
cp -f "../Server/bin/Debug/$TargetFramework/${ProjectName}.Server.Oqtane.pdb" "$OQTANE_FRAMEWORK_PATH/Oqtane.Server/bin/Debug/$TargetFramework/"
cp -f "../Shared/bin/Debug/$TargetFramework/${ProjectName}.Shared.Oqtane.dll" "$OQTANE_FRAMEWORK_PATH/Oqtane.Server/bin/Debug/$TargetFramework/"
cp -f "../Shared/bin/Debug/$TargetFramework/${ProjectName}.Shared.Oqtane.pdb" "$OQTANE_FRAMEWORK_PATH/Oqtane.Server/bin/Debug/$TargetFramework/"
cp -f "../Abstractions/bin/Debug/$TargetFramework/StudioElf.WebhookHub.Abstractions.dll" "$OQTANE_FRAMEWORK_PATH/Oqtane.Server/bin/Debug/$TargetFramework/"
cp -f "../Abstractions/bin/Debug/$TargetFramework/StudioElf.WebhookHub.Abstractions.pdb" "$OQTANE_FRAMEWORK_PATH/Oqtane.Server/bin/Debug/$TargetFramework/"
cp -rf "../Server/wwwroot/"* "$OQTANE_FRAMEWORK_PATH/Oqtane.Server/wwwroot/_content/$ProjectName/"
