#!/usr/bin/env bash
# Runs on the server as root, from the folder deploy.sh unpacked there. Goes back to the previous release when the
# new one doesn't answer, and keeps the last three.
set -euo pipefail

release=${1:?"Usage: install.sh <release>"}
source=$(cd "$(dirname "$0")" && pwd)
root=/opt/emblazor-demo
socket=/run/emblazor-demo/http.sock
previous=$(readlink "$root/current" || true)

start() {
    ln -sfn "$1" "$root/current"
    systemctl restart emblazor-demo.service
    for _ in {1..30}; do
        curl -fsS -m 5 -o /dev/null --unix-socket "$socket" http://localhost/ 2>/dev/null && return
        sleep 1
    done
    return 1
}

install -d -m 0755 "$root" "$root/releases"
cp -r "$source/app" "$root/releases/$release"
chown -R root:root "$root/releases/$release"
chmod -R u=rwX,go=rX "$root/releases/$release"
chmod 0755 "$root/releases/$release/Emblazor.Sample"
install -m 0644 "$source/emblazor-demo.service" /etc/systemd/system/emblazor-demo.service
systemctl daemon-reload
systemctl enable --quiet emblazor-demo.service

if ! start "releases/$release"; then
    journalctl -u emblazor-demo.service --no-pager -n 40
    if [[ -n $previous ]]; then
        start "$previous" && echo "Went back to $previous."
    else
        systemctl disable --now emblazor-demo.service
    fi
    exit 1
fi

find "$root/releases" -mindepth 1 -maxdepth 1 -type d | sort -r | tail -n +4 | xargs -r rm -rf
echo "Live: $release"
