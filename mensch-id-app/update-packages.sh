#!/bin/bash
set -euo pipefail

cd "$(dirname "$0")"

# Upgrade to the newest Expo SDK (uncomment when moving to a new SDK):
# npx expo install expo@latest

npx npm-check-updates -u --filter "i18next,react-i18next,react-native-qrcode-svg,oxlint,@testing-library/react-native,@types/jest,jest"
npm install

npx expo install --fix

npx expo-doctor || echo "expo-doctor reported issues, see above"

npx expo prebuild --clean --platform android

npm run typecheck
npm run lint
npm test
