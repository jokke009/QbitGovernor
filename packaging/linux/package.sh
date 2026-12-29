#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
out=$(realpath -m "${1:-artifacts}")
mkdir -p "$out"
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
dir="$tmp/QbitGovernor.AppDir"
mkdir -p "$dir/app"

dotnet publish QbitGovernor.Service -c Release -r linux-x64 --self-contained true \
    -p:DebugType=None -p:DebugSymbols=false -o "$dir/app"
cp LICENSE.txt "$dir/app/"
tar -czf "$out/QbitGovernor-linux-x64.tar.gz" -C "$dir" app \
    -C "$PWD/packaging/linux" qbitgovernor.service
install -m 755 packaging/linux/install.sh "$out/install.sh"
install -m 755 packaging/linux/AppRun "$dir/"
cp packaging/linux/qbitgovernor.{desktop,svg} "$dir/"
ln -s qbitgovernor.svg "$dir/.DirIcon"

download() {
    if [[ -n ${APPIMAGE_TOOLS_DIR:-} ]]; then
        cp "$APPIMAGE_TOOLS_DIR/${1##*/}" "$2"
    else
        curl -fsSL --retry 3 --max-time 90 "https://github.com/$1" -o "$2"
    fi
    echo "$3  $2" | sha256sum -c -
}
download AppImage/appimagetool/releases/download/1.9.1/appimagetool-x86_64.AppImage \
    "$tmp/appimagetool" ed4ce84f0d9caff66f50bcca6ff6f35aae54ce8135408b3fa33abfc3cb384eb0
download AppImage/type2-runtime/releases/download/20251108/runtime-x86_64 \
    "$tmp/runtime" 2fca8b443c92510f1483a883f60061ad09b46b978b2631c807cd873a47ec260d
chmod +x "$tmp/appimagetool"
ARCH=x86_64 "$tmp/appimagetool" --appimage-extract-and-run --no-appstream \
    --runtime-file "$tmp/runtime" "$dir" "$out/QbitGovernor-linux-x86_64.AppImage"
