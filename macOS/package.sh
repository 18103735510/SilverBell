#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
bash test.sh
bash build.sh
bash ui-test.sh
arch=$(uname -m)
version=$(plutil -extract CFBundleShortVersionString raw Info.plist)
name="SilverBell-$version-rc.1-macOS-$arch"
out="$(mktemp -d "$PWD/build/candidate.XXXXXX")"
root="$out/$name"
mkdir -p "$root/plugins"
cp -R .agents "$root/"
cp README.md ../NOTICE.md ../LICENSE ../RC.md "$root/"
# Include only the expected plugin tree and the just-built application.
mkdir "$root/plugins/silverbell-mac"
for part in .codex-plugin skills SilverBell.app; do
  ditto "plugins/silverbell-mac/$part" "$root/plugins/silverbell-mac/$part"
done
ditto -c -k --keepParent "$root" "$out/$name.zip"
ditto -x -k "$out/$name.zip" "$out/check"
plugin="$out/check/$name/plugins/silverbell-mac"
app="$plugin/SilverBell.app"
test -s "$plugin/.codex-plugin/plugin.json"
test -s "$plugin/skills/silverbell-mac/SKILL.md"
test -s "$out/check/$name/.agents/plugins/marketplace.json"
test "$(plutil -extract CFBundleShortVersionString raw "$app/Contents/Info.plist")" = "$version"
for file in pet.png extra.png SilverBell.icns lines.json NOTICE.md ARTWORK.md LICENSE; do
  test -s "$app/Contents/Resources/$file"
done
lipo "$app/Contents/MacOS/SilverBell" -verify_arch "$arch"
codesign --verify --strict --deep "$app"
cd "$out"
shasum -a 256 "$name.zip" | tee SHA256SUMS-macOS.txt
echo "$out"
