#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p build/cache
testapp="$(mktemp -d "$PWD/build/ui.XXXXXX")/SilverBellCheck.app"
# Keep test preferences independent across runs.
testid="local.silverbell.check.$(uuidgen)"
trap 'defaults delete "$testid" >/dev/null 2>&1 || true' EXIT
mkdir -p "$testapp/Contents/MacOS" "$testapp/Contents/Resources"
cp Info.plist "$testapp/Contents/"
plutil -replace CFBundleIdentifier -string "$testid" "$testapp/Contents/Info.plist"
cp -R plugins/silverbell-mac/SilverBell.app/Contents/Resources/* "$testapp/Contents/Resources/"
swiftc -D SILVER_TEST -module-cache-path "$PWD/build/cache" Sources/{PetView,Companion,Session,FramePlayer}.swift Tests/UITest.swift -o "$testapp/Contents/MacOS/SilverBell"
codesign --force --sign - "$testapp"
"$testapp/Contents/MacOS/SilverBell" "$PWD/build"
