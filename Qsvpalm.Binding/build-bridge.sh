#!/bin/bash
# Builds QsvpalmMauiBridge.framework (the Swift bridge) against the Palm SDK slice for the target.
set -euo pipefail
sdk_xcframework=$1
output=$2
runtime=$3   # ios-arm64 or iossimulator-arm64
here="$(cd "$(dirname "$0")" && pwd)"
if [[ "$runtime" == iossimulator-* ]]; then
    slice="$sdk_xcframework/ios-arm64_x86_64-simulator"; xcsdk=iphonesimulator; platform=iPhoneSimulator
    target="${runtime#iossimulator-}-apple-ios16.0-simulator"
else
    slice="$sdk_xcframework/ios-arm64"; xcsdk=iphoneos; platform=iPhoneOS
    target=arm64-apple-ios16.0
fi
target="${target/x64/x86_64}"
mkdir -p "$output"
xcrun --sdk $xcsdk swiftc -sdk "$(xcrun --sdk $xcsdk --show-sdk-path)" -target "$target" \
    -module-cache-path "$output/../swift-module-cache" \
    -O -emit-library -module-name QsvpalmMauiBridge \
    -F "$slice" -framework QSVPalm \
    -Xlinker -install_name -Xlinker @rpath/QsvpalmMauiBridge.framework/QsvpalmMauiBridge \
    "$here/Bridge.swift" "$here/QsvpalmBackend.swift" "$here/QsvpalmCameraController.swift" \
    -o "$output/QsvpalmMauiBridge"
cat > "$output/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>CFBundleExecutable</key><string>QsvpalmMauiBridge</string>
<key>CFBundleIdentifier</key><string>ai.qazsmartvision.palm.maui.bridge</string>
<key>CFBundleName</key><string>QsvpalmMauiBridge</string>
<key>CFBundlePackageType</key><string>FMWK</string>
<key>CFBundleShortVersionString</key><string>1.0</string>
<key>CFBundleVersion</key><string>1</string>
<key>CFBundleSupportedPlatforms</key><array><string>$platform</string></array>
<key>MinimumOSVersion</key><string>16.0</string>
</dict></plist>
PLIST
