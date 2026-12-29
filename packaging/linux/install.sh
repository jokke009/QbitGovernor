#!/usr/bin/env bash
set -euo pipefail

if [[ $(uname -s) != Linux || $(uname -m) != x86_64 || $EUID == 0 ]]; then
    echo "Run as your regular user on x86-64 Linux." >&2
    exit 1
fi
systemctl --user show-environment >/dev/null
base=https://github.com/jokke009/QbitGovernor/releases
archive=QbitGovernor-linux-x64.tar.gz
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
if [[ ${1:-} == --local ]]; then
    cp "$archive" SHA256SUMS "$tmp/"
else
    url="$base/latest/download"
    if [[ -n ${QBITGOVERNOR_VERSION:-} ]]; then
        url="$base/download/$QBITGOVERNOR_VERSION"
    fi
    for name in "$archive" SHA256SUMS; do
        curl -fsSL --retry 3 "$url/$name" -o "$tmp/$name"
    done
fi
(
    cd "$tmp"
    grep -E "^[a-f0-9]{64}  QbitGovernor-linux-x64[.]tar[.]gz$" SHA256SUMS | sha256sum --check --strict
    tar -xzf "$archive"
)

lib="$HOME/.local/lib"
units="${XDG_CONFIG_HOME:-$HOME/.config}/systemd/user"
mkdir -p "$lib" "$units"
stage=$(mktemp -d "$lib/.qbitgovernor.XXXXXX")
cp -a "$tmp/app/." "$stage/"
if systemctl --user is-active --quiet qbitgovernor.service; then
    systemctl --user stop qbitgovernor.service
fi
if [[ -d "$lib/qbitgovernor" ]]; then
    mv "$lib/qbitgovernor" "$tmp/previous"
fi
mv "$stage" "$lib/qbitgovernor"
install -m 644 "$tmp/qbitgovernor.service" "$units/"
systemctl --user daemon-reload
systemctl --user enable --now qbitgovernor.service
echo "QbitGovernor is available at http://127.0.0.1:5000"
