#!/usr/bin/env python3
"""Inspect the actual AAB: manifest, native ELF alignment and bundle structure.

Uses the Unity-bundled Java/bundletool by default. No Python dependencies.
This does not replace a Play Console upload or a 16 KB device test.
"""
import argparse
import hashlib
import json
from pathlib import Path
import re
import struct
import subprocess
import sys
import xml.etree.ElementTree as ET
import zipfile

ANDROID = '{http://schemas.android.com/apk/res/android}'
UNITY = Path('/Applications/Unity/Hub/Editor/6000.6.7f1/PlaybackEngines/AndroidPlayer')


def elf_alignment(data):
    if data[:6] != b'\x7fELF\x02\x01':
        raise ValueError('Expected little-endian ELF64')
    machine = struct.unpack_from('<H', data, 18)[0]
    if machine != 183:
        raise ValueError(f'Expected AArch64, found machine {machine}')
    offset = struct.unpack_from('<Q', data, 32)[0]
    stride, count = struct.unpack_from('<HH', data, 54)
    loads = []
    for i in range(count):
        kind, flags, file_offset, virtual, physical, size, memory, alignment = struct.unpack_from('<IIQQQQQQ', data, offset + i * stride)
        if kind == 1:
            loads.append({'offset': file_offset, 'virtualAddress': virtual, 'alignment': alignment})
            if alignment < 16384 or alignment & (alignment - 1) or (virtual - file_offset) % 16384:
                raise ValueError('PT_LOAD is not compatible with 16 KB pages')
    if not loads:
        raise ValueError('No PT_LOAD segments')
    return loads


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('bundle', type=Path)
    parser.add_argument('--bundletool', type=Path, default=UNITY / 'Tools/bundletool-all-1.17.2.jar')
    parser.add_argument('--java', type=Path, default=UNITY / 'OpenJDK/bin/java')
    parser.add_argument('--expect-signed', action='store_true')
    parser.add_argument('--version-code', type=int, default=17)
    parser.add_argument('--report', type=Path)
    args = parser.parse_args()
    bundle = args.bundle.resolve()
    failures = []
    digest = hashlib.sha256()
    with bundle.open('rb') as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b''):
            digest.update(chunk)
    result = {'artifact': str(bundle), 'sha256': digest.hexdigest(), 'bytes': bundle.stat().st_size,
              'checks': {}, 'nativeLibraries': {}}

    def check(name, condition):
        result['checks'][name] = bool(condition)
        if not condition:
            failures.append(name)

    def bt(*command):
        return subprocess.check_output([str(args.java), '-jar', str(args.bundletool), *command], text=True, stderr=subprocess.STDOUT)

    bt('validate', '--bundle=' + str(bundle))
    check('bundletool_validate', True)
    xml = bt('dump', 'manifest', '--bundle=' + str(bundle), '--module=base')
    manifest = ET.fromstring(xml)
    app = manifest.find('application')
    sdk = manifest.find('uses-sdk')
    check('package_id', manifest.get('package') == 'com.lvivmysteries.quest')
    check('version_code', int(manifest.get(ANDROID + 'versionCode', '0')) == args.version_code)
    check('target_api_36_or_higher', int(sdk.get(ANDROID + 'targetSdkVersion', '0')) >= 36)
    check('minimum_api_26', sdk.get(ANDROID + 'minSdkVersion') == '26')
    check('not_debuggable', app.get(ANDROID + 'debuggable', 'false') == 'false')
    check('not_test_only', app.get(ANDROID + 'testOnly', 'false') == 'false')
    check('backup_disabled', app.get(ANDROID + 'allowBackup') == 'false')
    check('cleartext_disabled', app.get(ANDROID + 'usesCleartextTraffic') == 'false')
    check('data_extraction_rules', bool(app.get(ANDROID + 'dataExtractionRules')))
    check('game_category', app.get(ANDROID + 'appCategory') in ('game', '0', '0x0'))
    check('launcher_icon_manifest', bool(app.get(ANDROID + 'icon')))
    config = bt('dump', 'config', '--bundle=' + str(bundle))
    result['extractNativeLibs'] = app.get(ANDROID + 'extractNativeLibs')
    result['requests16KBZipAlignment'] = 'PAGE_ALIGNMENT_16K' in config
    check('native_lib_packaging', result['extractNativeLibs'] == 'true' or result['requests16KBZipAlignment'])
    permissions = sorted(e.get(ANDROID + 'name') for e in manifest if e.tag.startswith('uses-permission'))
    result['permissions'] = permissions
    # AndroidX uses an app-private, signature-protected permission for receivers.
    # It cannot grant network access or access to user data. Reject every other permission.
    receiver = manifest.get('package') + '.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION'
    signature_permissions = {e.get(ANDROID + 'name') for e in manifest.findall('permission')
                             if e.get(ANDROID + 'protectionLevel') in ('signature', '2', '0x2', '0x00000002')}
    check('no_system_or_runtime_permissions', all(p == receiver and p in signature_permissions for p in permissions))
    with zipfile.ZipFile(bundle) as archive:
        names = archive.namelist()
        check('arm64_only', all('/arm64-v8a/' in n for n in names if n.endswith('.so') and '/lib/' in n))
        libraries = [n for n in names if n.startswith('base/lib/') and n.endswith('.so')]
        check('native_libraries_present', bool(libraries))
        for name in libraries:
            try:
                result['nativeLibraries'][name] = elf_alignment(archive.read(name))
            except ValueError as error:
                result['nativeLibraries'][name] = {'error': str(error)}
                failures.append(name + ': ' + str(error))
        signatures = [n for n in names if n.upper().startswith('META-INF/') and n.upper().endswith(('.RSA', '.DSA', '.EC'))]
        result['signatureEntries'] = signatures
        if args.expect_signed:
            check('signature_present', bool(signatures))
            jarsigner = args.java.parent / 'jarsigner'
            verify = subprocess.run([str(jarsigner), '-verify', str(bundle)], text=True, capture_output=True)
            check('jar_signature_valid', verify.returncode == 0 and 'jar verified' in verify.stdout.lower()
                  and 'contains unsigned entries' not in verify.stdout.lower())
            certificate = subprocess.run([str(args.java.parent / 'keytool'), '-printcert', '-jarfile', str(bundle)], text=True, capture_output=True)
            check('not_android_debug_certificate', certificate.returncode == 0 and 'android debug' not in certificate.stdout.lower())
            fingerprint = re.search(r'SHA256:\s*([0-9A-F:]{95})', certificate.stdout, re.IGNORECASE)
            check('upload_certificate_fingerprint_present', fingerprint is not None)
            result['certificateSha256'] = fingerprint.group(1) if fingerprint else None
        else:
            check('review_bundle_unsigned', not signatures)
    result['status'] = 'PASS' if not failures else 'FAIL'
    result['failures'] = failures
    result['notVerified'] = ['Play compressed download size', '16 KB device execution', 'physical-device QA',
                             'Play signing certificate ownership', 'public privacy URL availability', 'Play Console declarations']
    destination = args.report or bundle.with_suffix('.verification.json')
    destination.write_text(json.dumps(result, ensure_ascii=False, indent=2) + '\n')
    bundle.with_suffix('.manifest.xml').write_text(xml)
    print(json.dumps({'status': result['status'], 'report': str(destination), 'failures': failures}, indent=2))
    return 0 if not failures else 1


if __name__ == '__main__':
    sys.exit(main())
