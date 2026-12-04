#!/bin/bash

TargetFramework=$1
ProjectName=$2
: "${OQTANE_FRAMEWORK_PATH:=../../oqtane.framework}"

find . -name "*.nupkg" -delete
"$OQTANE_FRAMEWORK_PATH/oqtane.package/FixProps.exe"
"$OQTANE_FRAMEWORK_PATH/oqtane.package/nuget.exe" pack "$ProjectName.nuspec" -Properties "targetframework=$TargetFramework;projectname=$ProjectName"
cp -f "*.nupkg" "$OQTANE_FRAMEWORK_PATH/Oqtane.Server/Packages/"
