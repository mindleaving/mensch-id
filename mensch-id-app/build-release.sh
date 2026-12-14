#!/bin/bash
set -euo pipefail

export ANDROID_HOME=/mnt/data/build/Android/Sdk
export EXPO_PUBLIC_API_URL=https://mensch.id
export EXPO_PUBLIC_OIDC_REDIRECT_MODE=customScheme

cd "$(dirname "$0")"
npx expo prebuild --platform android
cd android
./gradlew assembleRelease

echo "APK: $(pwd)/app/build/outputs/apk/release/app-release.apk"

# Install the APK on a connected device (USB debugging enabled):
#   adb install -r android/app/build/outputs/apk/release/app-release.apk
# -r replaces an installed version. If the signing key differs from the installed app's,
# uninstall it first: adb uninstall id.mensch.app
#
# bundletool is only needed for an Android App Bundle (.aab) instead of an APK:
#   (cd android && ./gradlew bundleRelease)
#   bundletool build-apks --bundle=android/app/build/outputs/bundle/release/app-release.aab --output=app-release.apks --connected-device
#   bundletool install-apks --apks=app-release.apks
# Without --ks, build-apks signs with the debug keystore in ~/.android/debug.keystore.
