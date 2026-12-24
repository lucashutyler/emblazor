#!/usr/bin/env bash
# Publishes the gallery and installs it as the live demo: tools/live-demo/deploy.sh <ssh-target>
# The target is an x64 Linux machine with systemd, where the user has passwordless sudo.
set -euo pipefail

target=${1:?"Usage: tools/live-demo/deploy.sh <ssh-target>"}
cd "$(dirname "$0")/../.."
release="$(date -u +%Y%m%d%H%M%S)-$(git rev-parse --short HEAD)"
staging=$(mktemp -d)
trap 'rm -rf "$staging"' EXIT

dotnet publish samples/Emblazor.Sample -c Release -f net10.0 -r linux-x64 --self-contained -o "$staging/app"
cp tools/live-demo/emblazor-demo.service tools/live-demo/install.sh "$staging/"
COPYFILE_DISABLE=1 tar --no-xattrs -C "$staging" -czf - app emblazor-demo.service install.sh |
    ssh "$target" "set -e; dir=\$(mktemp -d); trap 'rm -rf \"\$dir\"' EXIT; tar -C \"\$dir\" -xzf -; sudo bash \"\$dir/install.sh\" '$release'"
