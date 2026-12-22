"""
Builds infra/keycloak/providers/evently-keycloak-extension.jar from infra/keycloak/extension.

    python infra/keycloak/scripts/build_extension.py [--javac PATH] [--libs DIR]

Needs a JDK 21 or newer (JAVA_HOME, PATH or --javac) and Docker. It downloads nothing: the code is compiled against the jars
of the Keycloak image the stack already runs, copied out of it once (or taken from --libs). Entries have a fixed order and
time, so the same compiler gives the same file.
"""
import argparse
import os
import pathlib
import shutil
import subprocess
import tempfile
import zipfile

ROOT = pathlib.Path(__file__).resolve().parents[1]
SOURCE = ROOT / 'extension'
JAR = ROOT / 'providers' / 'evently-keycloak-extension.jar'
IMAGE = 'quay.io/keycloak/keycloak:26.4.0'


def find_javac(explicit):
    candidates = [explicit, shutil.which('javac')]
    if os.environ.get('JAVA_HOME'):
        candidates.insert(1, str(pathlib.Path(os.environ['JAVA_HOME']) / 'bin' / 'javac'))
    for candidate in candidates:
        if candidate and shutil.which(candidate):
            return candidate
    raise SystemExit('No javac found: set JAVA_HOME or pass --javac.')


def copy_libs(target):
    container = subprocess.run(['docker', 'create', IMAGE], check=True, capture_output=True, text=True).stdout.strip()
    try:
        subprocess.run(['docker', 'cp', f'{container}:/opt/keycloak/lib/lib', str(target)], check=True, capture_output=True)
    finally:
        subprocess.run(['docker', 'rm', container], check=True, capture_output=True)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--javac')
    parser.add_argument('--libs')
    args = parser.parse_args()
    javac = find_javac(args.javac)

    with tempfile.TemporaryDirectory() as temp:
        libs = pathlib.Path(args.libs) if args.libs else pathlib.Path(temp) / 'libs'
        if not args.libs:
            copy_libs(libs)
        classes = pathlib.Path(temp) / 'classes'
        sources = sorted(str(p) for p in (SOURCE / 'src').rglob('*.java'))
        subprocess.run([javac, '--release', '21', '-Xlint:all,-classfile,-processing,-path', '-Werror', '-proc:none',
                        '-cp', os.pathsep.join(str(libs / part / '*') for part in ('main', 'boot')), '-d', str(classes), *sources], check=True)

        files = {p.relative_to(base).as_posix(): p
                 for base in (classes, SOURCE / 'resources') for p in base.rglob('*') if p.is_file()}
        with zipfile.ZipFile(JAR, 'w', zipfile.ZIP_DEFLATED) as jar:
            for name in sorted(files):
                data = files[name].read_bytes()
                if not name.endswith('.class'):
                    data = data.replace(b'\r\n', b'\n')
                jar.writestr(zipfile.ZipInfo(name, (1980, 1, 1, 0, 0, 0)), data, zipfile.ZIP_DEFLATED)
    print(f'{JAR.name}: {len(files)} files, {JAR.stat().st_size} bytes')


if __name__ == '__main__':
    main()
