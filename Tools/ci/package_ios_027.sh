#!/usr/bin/env bash
# License-free Xcode-only job: Unity was already run on the owner's licensed PC.
set -euo pipefail
PROJECT="${1:?Xcode export directory}"
OUT="${2:?Output directory}"
mkdir -p "$OUT"
DERIVED="$RUNNER_TEMP/tbc-derived"
LOG="$RUNNER_TEMP/tbc-xcode-build.log"
BUNDLE=com.christopherhoffmanfilms.unleashed.unitypreview
xcodebuild -version
xcrun --sdk iphoneos --show-sdk-version
# No Apple credentials or signing are used on GitHub. Sideloadly signs the app on the owner's PC.
if ! xcodebuild -project "$PROJECT/Unity-iPhone.xcodeproj" -scheme Unity-iPhone \
    -configuration Release -sdk iphoneos -destination 'generic/platform=iOS' \
    -derivedDataPath "$DERIVED" -jobs 2 CODE_SIGNING_ALLOWED=NO CODE_SIGNING_REQUIRED=NO \
    CODE_SIGN_IDENTITY= DEVELOPMENT_TEAM= COMPILER_INDEX_STORE_ENABLE=NO \
    ONLY_ACTIVE_ARCH=NO build > "$LOG" 2>&1; then
    echo "::error::Xcode build failed. Selected error messages follow (full log not uploaded)."
    grep -iE '(^|[[:space:]])(error:|fatal error:|BUILD FAILED|ld:)' "$LOG" | tail -50 | cut -c1-700 || true
    exit 1
fi
PRODUCTS="$DERIVED/Build/Products/Release-iphoneos"
APP="$(python3 - "$PRODUCTS" <<'PY'
import pathlib,sys
apps=list(pathlib.Path(sys.argv[1]).glob("*.app"))
if len(apps)!=1: raise SystemExit("Expected exactly one iPhone application")
print(apps[0])
PY
)"
test -f "$APP/Info.plist"
ACTUAL=$(/usr/libexec/PlistBuddy -c 'Print CFBundleIdentifier' "$APP/Info.plist")
[[ "$ACTUAL" == "$BUNDLE" ]] || { echo "::error::Unexpected iOS bundle identifier: $ACTUAL"; exit 1; }
EXEC=$(/usr/libexec/PlistBuddy -c 'Print CFBundleExecutable' "$APP/Info.plist")
test -f "$APP/$EXEC"
xcrun lipo -archs "$APP/$EXEC" | grep -qw arm64
test -f "$APP/Frameworks/UnityFramework.framework/UnityFramework"
xcrun lipo -archs "$APP/Frameworks/UnityFramework.framework/UnityFramework" | grep -qw arm64
# Copy the real device .app, preserving framework permissions and symlinks.
STAGE="$RUNNER_TEMP/tbc-ipa-stage"
mkdir -p "$STAGE/Payload"
ditto "$APP" "$STAGE/Payload/$(basename "$APP")"
IPA="$OUT/Build027-iOS-unsigned.ipa"
ditto -c -k --keepParent "$STAGE/Payload" "$IPA"
python3 - "$IPA" <<'PY'
import sys, zipfile
with zipfile.ZipFile(sys.argv[1]) as z:
    names=z.namelist()
    if not any(x.startswith("Payload/") and x.endswith(".app/Info.plist") for x in names):
        raise SystemExit("Invalid IPA: missing Payload app")
    if z.testzip(): raise SystemExit("Invalid IPA ZIP checksum")
print("Verified IPA structure. Device signing/install still required.")
PY
(cd "$OUT" && shasum -a 256 Build027-iOS-unsigned.ipa > Build027-iOS-unsigned.ipa.sha256)
