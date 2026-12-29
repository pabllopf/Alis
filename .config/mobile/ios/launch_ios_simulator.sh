#!/bin/bash
# Installs and launches an Alis iOS simulator .app bundle through xcrun simctl.
# Usage: launch_ios_simulator.sh <app-bundle> [device] [bundle-id] [-- app arguments...]
set -euo pipefail

if [ "$#" -lt 1 ]; then
  echo "Usage: $0 <app-bundle> [device] [bundle-id] [-- app arguments...]" >&2
  exit 2
fi

APP_BUNDLE="${1%/}"
DEVICE_SELECTOR="${2:-}"
BUNDLE_ID="${3:-}"
if [ "$#" -ge 3 ]; then
  shift 3
else
  shift "$#"
fi
if [ "${1:-}" = "--" ]; then
  shift
fi

if [ ! -d "$APP_BUNDLE" ]; then
  echo "iOS simulator app bundle was not found: $APP_BUNDLE" >&2
  exit 1
fi

if ! command -v xcrun >/dev/null 2>&1; then
  echo "xcrun was not found. Install Xcode command line tools to run iOS simulators." >&2
  exit 1
fi

resolve_device_udid() {
  local selector="$1"
  local candidate="$selector"
  candidate="$(printf '%s' "$candidate" | sed -E 's/.*udid=//; s/^:v2://; s/^:v2:udid=//')"
  if printf '%s' "$candidate" | grep -Eq '^[0-9A-Fa-f]{8}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{12}$'; then
    printf '%s\n' "$candidate"
    return 0
  fi

  local line
  line="$(xcrun simctl list devices available | grep -F "$selector" | head -n 1 || true)"
  if [ -z "$line" ]; then
    return 1
  fi
  printf '%s\n' "$line" | sed -nE 's/.*\(([0-9A-Fa-f-]{36})\).*/\1/p' | head -n 1
}

UDID=""
if [ -n "$DEVICE_SELECTOR" ]; then
  UDID="$(resolve_device_udid "$DEVICE_SELECTOR" || true)"
  if [ -z "$UDID" ]; then
    echo "The selected iOS simulator device was not found: $DEVICE_SELECTOR" >&2
    exit 1
  fi
else
  UDID="$(xcrun simctl list devices booted | sed -nE 's/.*\(([0-9A-Fa-f-]{36})\) \(Booted\).*/\1/p' | head -n 1 || true)"
  if [ -z "$UDID" ]; then
    UDID="$(xcrun simctl list devices available | grep -E 'iPhone|iPad' | sed -nE 's/.*\(([0-9A-Fa-f-]{36})\) \((Shutdown|Booted)\).*/\1/p' | head -n 1 || true)"
  fi
fi

if [ -z "$UDID" ]; then
  echo "No available iOS simulator device was found. Install an iOS runtime in Xcode." >&2
  exit 1
fi

DEVICE_STATE="$(xcrun simctl list devices | grep -F "($UDID)" | head -n 1 | sed -nE 's/.*\((Booted|Shutdown|Creating|Booting)\).*/\1/p' || true)"
if [ "$DEVICE_STATE" != "Booted" ]; then
  echo "Booting iOS simulator $UDID..."
  xcrun simctl boot "$UDID" >/dev/null 2>&1 || true
  xcrun simctl bootstatus "$UDID" -b >/dev/null 2>&1 || true
fi

# Open the Simulator UI only when it is installed. Headless Xcode/minimal CI
# installations may not include Simulator.app; simctl still launches the app.
DEV_DIR="${DEVELOPER_DIR:-$(xcode-select -p 2>/dev/null || true)}"
if [ "${ALIS_IOS_NO_SIMULATOR_UI:-0}" != "1" ]; then
  for simulator_app in \
    "${ALIS_SIMULATOR_APP:-}" \
    "${DEV_DIR:+$DEV_DIR/Applications/Simulator.app}" \
    "/Applications/Xcode.app/Contents/Developer/Applications/Simulator.app" \
    "/Applications/Simulator.app"; do
    if [ -n "$simulator_app" ] && [ -d "$simulator_app" ]; then
      open "$simulator_app" >/dev/null 2>&1 || true
      break
    fi
  done
fi

if [ -z "$BUNDLE_ID" ] && [ -f "$APP_BUNDLE/Info.plist" ]; then
  BUNDLE_ID="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleIdentifier' "$APP_BUNDLE/Info.plist" 2>/dev/null || true)"
fi
if [ -z "$BUNDLE_ID" ]; then
  echo "Could not determine the app bundle identifier from $APP_BUNDLE/Info.plist" >&2
  exit 1
fi

xcrun simctl terminate "$UDID" "$BUNDLE_ID" >/dev/null 2>&1 || true
xcrun simctl install "$UDID" "$APP_BUNDLE"
if [ "$#" -gt 0 ]; then
  xcrun simctl launch "$UDID" "$BUNDLE_ID" "$@"
else
  xcrun simctl launch "$UDID" "$BUNDLE_ID"
fi
