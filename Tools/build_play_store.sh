#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
mode="${1:---candidate}"
if [[ "$mode" != "--candidate" && "$mode" != "--release" ]]; then
  echo 'Usage: bash Tools/build_play_store.sh [--candidate|--release]' >&2
  exit 2
fi
unity_editor="${LVIV_UNITY_EDITOR:-/Applications/Unity/Hub/Editor/6000.6.7f1/Unity.app/Contents/MacOS/Unity}"
android_tools="${LVIV_ANDROID_PLAYER:-/Applications/Unity/Hub/Editor/6000.6.7f1/PlaybackEngines/AndroidPlayer}"
export LVIV_RELEASE_VERSION="${LVIV_RELEASE_VERSION:-1.0.0}"
export LVIV_RELEASE_CODE="${LVIV_RELEASE_CODE:-17}"
method=Candidate
output="Builds/PlayStore/LvivMysteries-$LVIV_RELEASE_VERSION-$LVIV_RELEASE_CODE"
suffix=-unsigned-review
if [[ "$mode" == "--release" ]]; then
  : "${LVIV_UPLOAD_KEYSTORE:?Set the path to your private upload keystore}"
  : "${LVIV_UPLOAD_KEY_ALIAS:?Set the upload key alias}"
  : "${LVIV_UPLOAD_STORE_PASSWORD:?Export the keystore password locally}"
  : "${LVIV_UPLOAD_KEY_PASSWORD:?Export the key password locally}"
  : "${LVIV_PRIVACY_POLICY_URL:?Publish Store/privacy-policy.html and set its HTTPS URL}"
  [[ -f "$LVIV_UPLOAD_KEYSTORE" ]] || { echo 'Upload keystore file is missing.' >&2; exit 2; }
  [[ ! -e "$output.aab" ]] || { echo "Output exists: $output.aab" >&2; exit 2; }
  python3 - <<'PY'
import os, urllib.request, urllib.parse
url=os.environ['LVIV_PRIVACY_POLICY_URL']
assert urllib.parse.urlparse(url).scheme == 'https', 'Policy URL must use HTTPS'
with urllib.request.urlopen(url, timeout=20) as response:
    assert response.status == 200, 'Policy must be publicly accessible'
    assert urllib.parse.urlparse(response.url).scheme == 'https', 'Redirect must remain HTTPS'
    assert 'text/html' in response.headers.get('Content-Type',''), 'Policy must be an HTML page'
    page=response.read(2_000_000).decode('utf-8')
    assert 'khrupalik@gmail.com' in page and 'Lviv Mysteries' in page, 'Wrong policy page or login page'
PY
  method=Release
  suffix=-unsigned-upload
fi
mkdir -p Builds/PlayStore
env -u LVIV_UPLOAD_STORE_PASSWORD -u LVIV_UPLOAD_KEY_PASSWORD -u LVIV_UPLOAD_KEYSTORE -u LVIV_UPLOAD_KEY_ALIAS \
  "$unity_editor" -batchmode -quit -projectPath "$PWD" \
  -executeMethod "LvivMysteries.Editor.PlayStoreBuild.$method" \
  -logFile "$PWD/Builds/PlayStore/build-$method.log"
verify() {
  python3 Tools/verify_play_bundle.py "$@" --version-code "$LVIV_RELEASE_CODE" \
    --java "$android_tools/OpenJDK/bin/java" --bundletool "$android_tools/Tools/bundletool-all-1.17.2.jar"
}
verify "$output$suffix.aab"
if [[ "$mode" == "--release" ]]; then
  staged="$(mktemp "$output.signing.XXXXXX")"
  trap 'rm -f "$staged"' EXIT
  "$android_tools/OpenJDK/bin/jarsigner" -keystore "$LVIV_UPLOAD_KEYSTORE" \
    -storepass:env LVIV_UPLOAD_STORE_PASSWORD -keypass:env LVIV_UPLOAD_KEY_PASSWORD \
    -signedjar "$staged" "$output$suffix.aab" "$LVIV_UPLOAD_KEY_ALIAS"
  mv "$staged" "$output.aab"
  verify "$output.aab" --expect-signed
  (cd "$(dirname "$output")" && shasum -a 256 "$(basename "$output.aab")") > "$output.aab.sha256"
fi
