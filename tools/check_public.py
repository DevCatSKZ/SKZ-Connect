"""Reject unlisted documents, private files and common credential/device leaks before publication.

This is a targeted check, not a replacement for reviewing a release diff.
Only paths and line numbers are reported; matching values are never printed.
"""
import pathlib
import re
import subprocess
import sys

ROOT = pathlib.Path(__file__).resolve().parents[1]
FORBIDDEN = {'signing.props'}
ROOT_DOCS = {'README.md', 'README.en.md', 'THIRD-PARTY-NOTICES.md'}
SUFFIXES = {'.jks', '.keystore', '.pfx', '.p12', '.skzpair', '.apk', '.aab'}
RULES = {
    'credential': re.compile(rb'(?:gh[pousr]_[A-Za-z0-9]{30,}|github_pat_[A-Za-z0-9_]{30,}|AKIA[0-9A-Z]{16}|-----BEGIN (?:RSA |EC |OPENSSH )?PRIVATE KEY-----)'),
    'workspace path': re.compile(rb'[A-Z]:[\\/](?:Users|Coding)[\\/]', re.I),
    'wireless adb device': re.compile(rb'adb-[A-Za-z0-9]{8,}-[A-Za-z0-9]+\._adb-tls-connect\._tcp'),
}


def unlisted_document(name):
    """Documents belong in the root list above or in the index docs/README.md."""
    path = pathlib.PurePosixPath(name)
    if path.suffix.lower() != '.md':
        return False
    if len(path.parts) == 1:
        return name not in ROOT_DOCS
    if len(path.parts) == 2 and path.parts[0] == 'docs' and path.name != 'README.md':
        index = (ROOT / 'docs' / 'README.md').read_text(encoding='utf-8')
        return f']({path.name})' not in index
    return False


def main():
    names = subprocess.check_output(['git', 'ls-files', '--cached', '--others', '--exclude-standard', '-z'], cwd=ROOT).decode().split('\0')
    errors = []
    for name in filter(None, names):
        path = ROOT / name
        if not path.is_file():
            continue
        if path.name.lower() in FORBIDDEN or path.suffix.lower() in SUFFIXES:
            errors.append(name + ': private file type')
            continue
        if unlisted_document(name):
            errors.append(name + ': unlisted document')
            continue
        data = path.read_bytes()
        if b'\0' in data[:8192]:
            continue
        for label, pattern in RULES.items():
            for match in pattern.finditer(data):
                line = data[:match.start()].count(b'\n') + 1
                errors.append(f'{name}:{line}: {label}')
    if errors:
        print('\n'.join(errors))
        return 1
    print('Public source check passed: no private workspace files or matching credentials/device identifiers.')
    return 0


if __name__ == '__main__':
    sys.exit(main())
