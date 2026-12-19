"""Builds the Popcorn patch's download: a zip with one folder, PopcornPatch\\, holding

    popcornpatch.exe              the patcher (Windows, built here with gcc -static -Os)
    Restore original LBA2.bat     drag the game's folder onto it to undo
    README.txt                    README.md, with Windows line ends
    POPCORN\\                      Popcorn as it is on LBA2's CD (UNSUPP\\POPCORN), checked by SHA-1
    source\\                       the patcher's and the patch's source, for Linux/macOS or a rebuild

    python package.py <folder with POPCORN.EXE/.HSC/.TXT> <out.zip> [gcc]

The patch data is the one already in popcornpatch.c (gen_patch.py regenerates it from popcave.asm)."""
import hashlib
import os
import subprocess
import sys
import tempfile
import zipfile

HERE = os.path.dirname(os.path.abspath(__file__))
POPCORN = {  # the CD's \UNSUPP\POPCORN, byte for byte
    'POPCORN.EXE': '58fa043f6dbbd149f2a173a564e1203a21ebfd2b',
    'POPCORN.HSC': '5138ea8e18bc680d43055f014238aa6b2f7d79fe',
    'POPCORN.TXT': 'da14ebedee0e06282ee5658d4c9bffe20de3d102',
}
SOURCE = ['popcornpatch.c', 'popcave.asm', 'gen_patch.py', 'build.sh', 'build.bat', 'package.py']


def main():
    if len(sys.argv) < 3:
        sys.exit(__doc__)
    popdir, out = sys.argv[1], sys.argv[2]
    cc = sys.argv[3] if len(sys.argv) > 3 else 'gcc'
    files = {}
    for name, sha in POPCORN.items():
        data = open(os.path.join(popdir, name), 'rb').read()
        if hashlib.sha1(data).hexdigest() != sha:
            sys.exit('%s is not the CD\'s (SHA-1 %s)' % (name, hashlib.sha1(data).hexdigest()))
        files['POPCORN/' + name] = data
    with tempfile.TemporaryDirectory(dir=os.path.dirname(os.path.abspath(out))) as tmp:
        exe = os.path.join(tmp, 'popcornpatch.exe')
        subprocess.run([cc, '-static', '-Os', '-Wall', '-o', exe, os.path.join(HERE, 'popcornpatch.c')], check=True)
        files['popcornpatch.exe'] = open(exe, 'rb').read()
    files['Restore original LBA2.bat'] = open(os.path.join(HERE, 'Restore original LBA2.bat'), 'rb').read()
    readme = open(os.path.join(HERE, 'README.md'), encoding='utf-8').read()
    files['README.txt'] = readme.replace('\r\n', '\n').replace('\n', '\r\n').encode('utf-8-sig')
    for name in SOURCE:
        files['source/' + name] = open(os.path.join(HERE, name), 'rb').read()
    if os.path.exists(out):
        os.remove(out)
    with zipfile.ZipFile(out, 'w', zipfile.ZIP_DEFLATED) as z:
        for name in sorted(files):
            info = zipfile.ZipInfo('PopcornPatch/' + name, date_time=(2026, 12, 19, 12, 0, 0))
            info.compress_type = zipfile.ZIP_DEFLATED
            info.external_attr = 0o644 << 16
            z.writestr(info, files[name])
    for name in sorted(files):
        print('%8d  PopcornPatch/%s' % (len(files[name]), name))
    print('%s: %d bytes, SHA-1 %s' % (out, os.path.getsize(out), hashlib.sha1(open(out, 'rb').read()).hexdigest()))


if __name__ == '__main__':
    main()
