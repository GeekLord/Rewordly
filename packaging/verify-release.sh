#!/usr/bin/env bash
# Build a complete release locally. This script has no publication or Git write steps.
set -euo pipefail
cd "$(dirname "$0")/.."
version=${1:?usage: bash packaging/verify-release.sh X.Y.Z[-suffix]}
[[ "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+(-[0-9A-Za-z.-]+)?$ ]] || exit 1
export REWORDLY_OUTPUT_ROOT
mkdir -p build
REWORDLY_OUTPUT_ROOT=$(mktemp -d "$PWD/build/release.XXXXXXXX")
dist="$REWORDLY_OUTPUT_ROOT/dist"
mkdir -p "$dist/nupkg"
echo "Release verification directory: $REWORDLY_OUTPUT_ROOT"

awk '/^## \[Unreleased\]/{show=1;next} /^## \[/{exit} show' CHANGELOG.md > "$dist/RELEASE_NOTES.md"
grep -q '^- ' "$dist/RELEASE_NOTES.md" || { echo "Missing Unreleased notes" >&2; exit 1; }

VERSION="$version" bash packaging/publish.sh
bash packaging/package.sh "$version"
(cd "$dist" && sha256sum -c SHA256SUMS.txt)
[[ $(wc -l < "$dist/SHA256SUMS.txt") -eq 6 ]]

for rid in linux-x64 linux-arm64 win-x64 win-arm64 osx-x64 osx-arm64; do
  name="Rewordly-$version-$rid"
  dest="$REWORDLY_OUTPUT_ROOT/check/$rid"
  mkdir -p "$dest"
  case "$rid" in
    linux-*)
      archive="$name.tar.gz"
      tar -xzf "$dist/$archive" -C "$dest"
      bin="$dest/$name/Rewordly"
      test -x "$bin"
      test -x "$dest/$name/install-linux.sh"
      format=ELF
      ;;
    win-*)
      archive="$name.zip"
      unzip -q "$dist/$archive" -d "$dest"
      bin="$dest/Rewordly/Rewordly.exe"
      format=PE32
      ;;
    osx-*)
      archive="$name.zip"
      unzip -q "$dist/$archive" -d "$dest"
      bundle="$dest/Rewordly.app/Contents"
      bin="$bundle/MacOS/Rewordly"
      test -x "$bin"
      test -s "$bundle/Resources/Rewordly.icns"
      # rcodesign verify expects a CMS signature. Ad hoc signatures have no CMS.
      rcodesign print-signature-info "$bin" > "$dest/signature.txt"
      grep -Fq 'CodeSignatureFlags(ADHOC)' "$dest/signature.txt"
      grep -Fq 'identifier: com.rewordly.app' "$dest/signature.txt"
      for entry in 'Info (1):Info.plist' 'Resources (3):_CodeSignature/CodeResources'; do
        digest=$(sha256sum "$bundle/${entry#*:}" | cut -d' ' -f1)
        grep -Fq "${entry%%:*}: $digest" "$dest/signature.txt"
      done
      python3 - "$bundle/Info.plist" "${version%%-*}" <<'PY'
import plistlib, sys
with open(sys.argv[1], "rb") as stream:
    info = plistlib.load(stream)
expected = {"CFBundleIdentifier": "com.rewordly.app", "CFBundleExecutable": "Rewordly",
            "CFBundleVersion": sys.argv[2], "CFBundleShortVersionString": sys.argv[2],
            "LSMinimumSystemVersion": "15.0", "LSUIElement": True}
for key, value in expected.items():
    if info.get(key) != value:
        sys.exit(f"Unexpected {key} in {sys.argv[1]}")
PY
      format=Mach-O
      ;;
  esac
  grep -Fxq "$(cd "$dist" && sha256sum "$archive")" "$dist/SHA256SUMS.txt"
  description=$(file -b "$bin")
  [[ "$description" == "$format"* ]]
  case "$rid" in
    *-arm64) grep -Eiq 'aarch64|arm64' <<< "$description" ;;
    *-x64)   grep -Eq 'x86[-_]64' <<< "$description" ;;
  esac
  echo "Verified $archive"
done

# Core is versioned independently. An app prerelease must never publish a stable package.
core=src/Rewordly.Core/Rewordly.Core.csproj
package_version=$(dotnet msbuild "$core" -getProperty:Version)
if [[ "$version" == *-* ]]; then package_version+="-${version#*-}"; fi
dotnet pack "$core" -c Release -p:Version="$package_version" -o "$dist/nupkg"
unzip -tq "$dist/nupkg/Rewordly.Core.$package_version.nupkg" lib/net10.0/Rewordly.Core.dll README.md

# Isolate the package cache so a previously installed copy cannot satisfy this test.
export NUGET_PACKAGES="$REWORDLY_OUTPUT_ROOT/packages"
dotnet new console -o "$REWORDLY_OUTPUT_ROOT/consumer" -f net10.0 --no-restore --no-update-check
(
  cd "$REWORDLY_OUTPUT_ROOT/consumer"
  dotnet add package Rewordly.Core --version "$package_version" --source "$dist/nupkg"
  echo 'return Rewordly.Core.Prompts.AgentTemplates.Count > 0 ? 0 : 1;' > Program.cs
  dotnet run -c Release --no-restore
)
echo "Verified Desktop $version and Core $package_version"
if [[ -n "${GITHUB_OUTPUT:-}" ]]; then echo "dist=$dist" >> "$GITHUB_OUTPUT"; fi
