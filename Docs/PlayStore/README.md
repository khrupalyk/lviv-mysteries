# Google Play release preparation

First release for **Львівські таємниці / Lviv Mysteries**, package `com.lvivmysteries.quest`. Public developer: **Andrii Khrupalyk**. Support: **khrupalik@gmail.com**. Prepared release version: **1.0.0**, version code **17**. The project keeps its development version 0.9.1/code 16 after a release build.

## Build and signing

Use Unity **6000.6.7f1**, Android Build Support, API 36, the bundled NDK and OpenJDK. Close any other Unity instance using this project. Do not edit Assets during a build or run Unity during native QA.

```sh
bash Tools/build_play_store.sh --candidate
```

The review bundle is a non-development ARM64 IL2CPP AAB containing all 27 production scenes. It is explicitly **unsigned and cannot be uploaded to Google Play**. The build removes Unity's fallback debug signature. It writes SHA-256, a build report, a dumped Android manifest and a verification report under `Builds/PlayStore/`. Existing outputs are never overwritten.

The signed path requires an owner-controlled upload keystore and the public policy URL. For this first release, enroll in Google Play App Signing and let Google manage the app signing key; the local key is the separate **upload key**. Create it locally, using interactive password prompts:

```sh
mkdir -p Builds/Signing
chmod 700 Builds/Signing
/Applications/Unity/Hub/Editor/6000.6.7f1/PlaybackEngines/AndroidPlayer/OpenJDK/bin/keytool \
  -genkeypair -v -keystore Builds/Signing/lviv-upload.jks -alias lviv-upload \
  -keyalg RSA -keysize 3072 -validity 10000
chmod 600 Builds/Signing/lviv-upload.jks
```

Back up the keystore, alias and passwords in a password manager and encrypted off-device storage. Build products and keys are ignored by Git. Never commit a private key, put passwords on a command line, or send passwords in chat. Set these environment variables in your local terminal, with password values entered using a hidden prompt:

```sh
export LVIV_UPLOAD_KEYSTORE="$PWD/Builds/Signing/lviv-upload.jks"
export LVIV_UPLOAD_KEY_ALIAS=lviv-upload
export LVIV_PRIVACY_POLICY_URL='https://YOUR-DOMAIN/privacy-policy.html'
read -r -s -p 'Keystore password: ' LVIV_UPLOAD_STORE_PASSWORD
echo
export LVIV_UPLOAD_STORE_PASSWORD
read -r -s -p 'Key password: ' LVIV_UPLOAD_KEY_PASSWORD
echo
export LVIV_UPLOAD_KEY_PASSWORD
bash Tools/build_play_store.sh --release
unset LVIV_UPLOAD_STORE_PASSWORD LVIV_UPLOAD_KEY_PASSWORD
```

These prompt commands use Bash (`bash` first if your shell is Zsh). The wrapper verifies that the HTTPS policy page is accessible and contains this app's name and contact. Inspect the actual page in a browser too. Unity builds an unsigned payload with the public URL embedded in the privacy screen. The wrapper then signs it with the bundled JDK, keeping upload credentials out of Unity, Gradle and command arguments. Only the verified `LvivMysteries-1.0.0-17.aab` is an upload candidate; the `-unsigned-upload` intermediate is not.

Set `LVIV_RELEASE_VERSION` and `LVIV_RELEASE_CODE` for later releases. Every uploaded version code must be greater than all prior uploads, including internal tests. Do not change the package ID after creating the app in Play Console. Keep the native debug symbols produced by Unity with the exact matching release; upload the matching symbols in Play Console for crash symbolication.

## Store materials

`Store/listing/uk-UA/` and `Store/listing/en-US/` contain title, short description, full description and release notes. Default language should be Ukrainian; English copy explicitly states that gameplay is Ukrainian. All text meets the 30/80/4000/500 character limits.

`Store/graphics/icon-512.png` is the store icon. Localized feature graphics are 1024 × 500. Launcher adaptive icon layers live in `Assets/_LvivMysteries/Store/`; the release builder assigns them to every Android adaptive icon slot. The feature graphic uses the existing title illustration. It is promotional artwork, not a gameplay screenshot.

`Store/graphics/phone/` contains three 1920 × 1080 RGB PNG captures of the actual non-development review build: Rynok Square, the first clue and the city map. Reconfirm they represent the final signed build and add other gameplay or tablet views as needed. Do not submit development telemetry, staged Editor images, invented UI or art-only images as gameplay screenshots.

## Privacy and app content

Publish `Store/privacy-policy.html` at a public, worldwide-accessible HTTPS URL without login, then set `LVIV_PRIVACY_POLICY_URL` before building the signed release. Both the listing and in-app policy link need to reach that page. The offline policy text is accessible from **Титри та джерела → Конфіденційність**, including before starting a game.

The release disables Unity cloud services, analytics startup and engine diagnostics. The generated Android manifest removes Internet, network state and advertising ID permissions, disables backups and cleartext traffic, and excludes app data from Android cloud backup/device transfer rules. The verifier accepts only AndroidX's app-private signature permission for broadcast receivers; it rejects Android system and runtime permissions. Progress and settings remain local. Opening the online policy uses the external browser. Android/OEM behavior still needs device verification.

Proposed Play Console declarations, to confirm against the final artifact and actual support practices:

| Field | Prepared answer |
| --- | --- |
| Category | Game → Adventure; Puzzle is also relevant |
| Ads | No |
| App access | All functionality available without an account; puzzles unlock through normal play |
| Data safety collection/sharing | No user data collected or shared by the game; verify all bundled SDKs and final permissions |
| Account creation/deletion | No accounts; no in-app account deletion flow needed |
| In-app purchases | None |
| Location / health / finance / government | No such features |
| Target audience | Owner must select intended age groups after reviewing all story content; do not select children solely because there are no ads |
| Content rating | Complete the actual IARC questionnaire; no rating is assigned by this preparation |
| Pricing and countries | Owner must choose; do not assume free or worldwide availability |

Reviewer instructions: **The interface and puzzles are in Ukrainian. No login, payment, location or network connection is needed. Start with «НОВА ГРА»; use the notebook, map and hints to progress. Privacy information is available from «ТИТРИ ТА ДЖЕРЕЛА» → «КОНФІДЕНЦІЙНІСТЬ».**

## Final release gates

- Publish the policy and supply the upload signing key, then build and verify the signed AAB.
- Confirm compressed size in Play Console. Bundletool estimates 282.29–282.31 MB for the review bundle, within the 500 MB base-module limit. Downloads above 200 MB may show a mobile-data size prompt.
- Run the final bundle through internal testing and Play's pre-launch report. Test the exact delivered build on an API 36 phone, a 16 KB page-size environment, and a representative older/low-memory ARM64 device. Check offline cold start, all scene travel, save recovery, pause/resume, Android back, cutouts, tablets and privacy controls.
- Confirm Ukrainian language/content quality and asset rights, including current art/font and OpenStreetMap attribution in `ATTRIBUTION.md` and in-game credits.
- Upload final-release phone/tablet screenshots. Complete support details, country/pricing, target audience, IARC rating, ads, app access and Data safety declarations.
- Complete developer identity/contact/device verification in Play Console. New personal accounts created after November 13, 2023 generally need at least 12 continuously opted-in closed-test users for 14 days before applying for production access. Check your account dashboard.
- Review the upload certificate fingerprint against the registered upload key, enroll in Play App Signing, upload the matching symbols, and resolve Play Console warnings before requesting production review.

No Play Console upload or public publication is performed by these local tools. Historical v0.9.1 development QA does not establish acceptance of the release build.

## Review bundle evidence

- `Builds/PlayStore/LvivMysteries-1.0.0-17-unsigned-review.aab` — SHA-256 `1f36d850ceffd0faf213fad2940dffac26445457e49715039810c7ac4aa10078`. Unity built 27 production scenes with no build errors. `bundletool validate`, manifest checks and all seven ARM64 libraries' 16 KB ELF alignment checks passed. The bundle requests 16 KB APK alignment as well.
- APK splits generated from that AAB and signed only for local testing installed on a fresh Android API 37 emulator with 4 KB pages. With airplane mode enabled, the game launched, opened credits and privacy, started a new game, accepted movement and map input, and continued the same local save after a cold restart. No fatal exception was observed. An existing Unity log about the absent Play AssetPackManager class still appears at startup; this offline build has no Play asset packs and the tested flows continued.
- JDK signing and signature verification also passed with a disposable test key. Owner upload signing, the hosted policy link, production-track installation, physical device checks and actual 16 KB runtime testing remain open.

## Policy references

Verified November 6, 2026:

- [Target API requirements](https://support.google.com/googleplay/android-developer/answer/11926878?hl=en): new submissions target API 36 or higher.
- [Android 16 KB pages](https://developer.android.com/guide/practices/page-sizes): check all native libraries and execute on a 16 KB device/emulator.
- [Review and privacy requirements](https://support.google.com/googleplay/android-developer/answer/9859455?hl=en) and [Data safety](https://support.google.com/googleplay/android-developer/answer/10787469?hl=en).
- [Size limits](https://support.google.com/googleplay/android-developer/answer/9859372?hl=en) and [Android App Bundle FAQ](https://developer.android.com/guide/app-bundle/faq).
- [Graphics and screenshot requirements](https://support.google.com/googleplay/android-developer/answer/9866151?hl=en).
- [New personal-account testing](https://support.google.com/googleplay/android-developer/answer/14151465?hl=en).
