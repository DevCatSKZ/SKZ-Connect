# -*- coding: utf-8 -*-
"""build-kodi-addon.ps1 -Repo -NoBuild: ein ZIP ohne alle Prozessoren kommt nicht ins kodi-repo."""
import os
import shutil
import subprocess
import sys
import tempfile
import unittest
import xml.etree.ElementTree as ET
import zipfile

import kodi_stubs

SCRIPT = os.path.join(kodi_stubs.KODI_DIR, '..', 'build-kodi-addon.ps1')
DEVICES = {'linux-arm64': 'RPi4-RPi5-arm64', 'linux-arm': 'RPi2-RPi3-arm', 'linux-x64': 'PC-x86_64'}


@unittest.skipUnless(os.name == 'nt' and shutil.which('powershell'), 'braucht Windows PowerShell')
class RepoGuardTest(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.mkdtemp(prefix='skzconnect-build-')
        self.addCleanup(shutil.rmtree, self.temp, True)
        self.out, self.repo = os.path.join(self.temp, 'out'), os.path.join(self.temp, 'repo')
        os.makedirs(self.out)
        os.makedirs(self.repo)

    def publish(self, rids):
        for addon_id in ('service.skzconnect', 'plugin.skzconnect.status', 'script.skzconnect.bundle',
                         'repository.devcatskz'):
            source = os.path.join(kodi_stubs.KODI_DIR, addon_id, 'addon.xml')
            version = ET.parse(source).getroot().get('version')
            names = ['{0}-{1}.zip'.format(addon_id, version)]
            if addon_id == 'service.skzconnect':
                names = ['SKZ-Connect-Kodi-LibreELEC-{0}-{1}.zip'.format(version, n)
                         for n in ['alle-Geraete'] + [DEVICES[r] for r in rids]]
            for name in names:
                with zipfile.ZipFile(os.path.join(self.out, name), 'w') as z:
                    z.write(source, addon_id + '/addon.xml')
                    if addon_id == 'service.skzconnect':
                        for rid in rids:
                            z.writestr('service.skzconnect/bin/{0}/skzconnect'.format(rid), b'ELF')
        # Das Skript ruft „python“ auf: dieselbe Installation wie die Tests nehmen
        path = os.path.dirname(sys.executable) + os.pathsep + os.environ.get('PATH', '')
        return subprocess.run(['powershell', '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', SCRIPT, '-Repo',
                               '-NoBuild', '-Out', self.out, '-RepoDir', self.repo],
                              stdout=subprocess.PIPE, stderr=subprocess.STDOUT, timeout=120,
                              env=dict(os.environ, PATH=path))

    def test_unvollstaendig_bricht_ab_bevor_etwas_kopiert_wird(self):
        result = self.publish(['linux-x64'])
        self.assertNotEqual(result.returncode, 0)
        self.assertEqual(os.listdir(self.repo), [])

    def test_alle_prozessoren(self):
        result = self.publish(list(DEVICES))
        self.assertEqual(result.returncode, 0, result.stdout)
        self.assertEqual(len(os.listdir(os.path.join(self.repo, 'downloads'))), 4)
        self.assertTrue(os.path.isfile(os.path.join(self.repo, 'addons.xml')))


if __name__ == '__main__':
    unittest.main()
