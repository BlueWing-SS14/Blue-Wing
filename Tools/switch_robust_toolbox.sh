#!/bin/sh
set -eu
ENGINE_TAG=${1:-$(git -C RobustToolbox describe --tags --abbrev=0)}
rm -rf RobustToolbox
git clone --recursive https://github.com/space-wizards/RobustToolbox -b "$ENGINE_TAG"
sed -i Content.*/*.csproj -e s/TraumaStation.ImageSharp/SixLabors.ImageSharp/g
