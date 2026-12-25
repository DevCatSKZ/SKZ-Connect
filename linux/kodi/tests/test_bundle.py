# -*- coding: utf-8 -*-
"""script.skzconnect.bundle: neueste mitgelieferte ZIP, Installation, Dialoge und Skin-Einträge in Kodis Sprache."""
import json
import os
import shutil
import sys
import unittest
import xml.etree.ElementTree as ET
import zipfile
from unittest import mock

import kodi_stubs
from kodi_stubs import STATE

kodi_stubs.reset('script.skzconnect.bundle')
installer = kodi_stubs.load('script.skzconnect.bundle', 'installer.py', 'installer')  # service.py importiert „installer“


def text(string_id, *args):
    return installer.text(string_id, *args)


class BundleTest(unittest.TestCase):
    def setUp(self):
        kodi_stubs.reset('script.skzconnect.bundle')
        self.data = os.path.join(kodi_stubs.ROOT, 'bundle-data')
        self.addons = os.path.join(kodi_stubs.ROOT, 'bundle-addons')
        for folder in (self.data, self.addons):
            shutil.rmtree(folder, ignore_errors=True)
            os.makedirs(folder)
        for name in ('service.skzconnect-0.4.3.zip', 'service.skzconnect-0.4.10.zip', 'plugin.skzconnect.status-1.1.1.zip'):
            addon_id, version = name[:-len('.zip')].rsplit('-', 1)
            with zipfile.ZipFile(os.path.join(self.data, name), 'w') as z:
                z.writestr(addon_id + '/addon.xml', '<addon id="{0}" version="{1}"/>'.format(addon_id, version))
                z.writestr(addon_id + '/resources/lib.py', version)
        for name, value in (('DATA_DIR', self.data), ('ADDONS_DIR', self.addons)):
            patcher = mock.patch.object(installer, name, value)
            patcher.start()
            self.addCleanup(patcher.stop)

    def test_neueste_zip_nach_versionsnummer(self):
        self.assertEqual(os.path.basename(installer.bundled_zip('service.skzconnect')), 'service.skzconnect-0.4.10.zip')
        self.assertEqual(os.path.basename(installer.bundled_zip('plugin.skzconnect.status')),
                         'plugin.skzconnect.status-1.1.1.zip')
        self.assertIsNone(installer.bundled_zip('script.unbekannt'))
        with mock.patch.object(installer, 'DATA_DIR', os.path.join(self.data, 'fehlt')):
            self.assertIsNone(installer.bundled_zip('service.skzconnect'))

    def test_installiert_nur_fehlende(self):
        both = ['service.skzconnect', 'plugin.skzconnect.status']
        self.assertEqual(installer.install_addons(), (both, [], both))
        with open(os.path.join(self.addons, 'service.skzconnect', 'addon.xml')) as f:
            self.assertIn('0.4.10', f.read())
        self.assertEqual(installer.install_addons(), ([], [], []))
        self.assertEqual(sorted(os.listdir(self.addons)), sorted(both))  # kein Zwischenordner übrig

    def write_old(self, version, extra=True):
        target = os.path.join(self.addons, 'service.skzconnect')
        os.makedirs(os.path.join(target, 'resources'))
        if version:
            with open(os.path.join(target, 'addon.xml'), 'w') as f:
                f.write('<addon id="service.skzconnect" version="{0}"/>'.format(version))
        if extra:
            with open(os.path.join(target, 'resources', 'lib.py'), 'w') as f:
                f.write('alt')
        return target

    def content(self):
        with open(os.path.join(self.addons, 'service.skzconnect', 'resources', 'lib.py')) as f:
            return f.read()

    def test_aeltere_version_wird_aktualisiert(self):
        self.write_old('0.4.3')
        STATE.known_addons = {'service.skzconnect': True}
        installer.run(interactive=False)
        self.assertEqual(self.content(), '0.4.10')
        # laufenden Dienst vor dem Austausch anhalten, danach wieder einschalten
        self.assertEqual([r for r in STATE.rpc if r[0] == 'service.skzconnect'],
                         [('service.skzconnect', False), ('service.skzconnect', True)])
        self.assertTrue(STATE.known_addons['service.skzconnect'])

    def test_aktualisierung_laesst_abgeschaltetes_aus(self):
        self.write_old('0.4.3')
        STATE.known_addons = {'service.skzconnect': False}
        installer.run(interactive=False)
        self.assertEqual(self.content(), '0.4.10')
        self.assertFalse(STATE.known_addons['service.skzconnect'])

    def test_neuere_version_bleibt(self):
        self.write_old('0.5.0')
        self.assertEqual(installer.install_addons()[0], ['plugin.skzconnect.status'])
        self.assertEqual(self.content(), 'alt')

    def test_unvollstaendige_installation_wird_repariert(self):
        for version, extra in ((None, True), ('0.4.10', False)):
            with self.subTest(version=version):
                shutil.rmtree(os.path.join(self.addons, 'service.skzconnect'), ignore_errors=True)
                self.write_old(version, extra)
                self.assertIn('service.skzconnect', installer.install_addons()[0])
                self.assertEqual(self.content(), '0.4.10')

    def test_abgebrochenes_entpacken_laesst_den_alten_stand(self):
        self.write_old('0.4.3')
        STATE.known_addons = {'service.skzconnect': True}
        with mock.patch.object(zipfile.ZipFile, 'extractall', side_effect=OSError(28, 'No space left on device')):
            installer.run(interactive=True)
        self.assertEqual(self.content(), 'alt')
        self.assertTrue(STATE.known_addons['service.skzconnect'])
        self.assertEqual(STATE.dialogs[0], ('ok', text(32007, 'service.skzconnect, plugin.skzconnect.status')))
        self.assertEqual(os.listdir(self.addons), ['service.skzconnect'])

    def test_installierte_werden_eingeschaltet(self):
        installer.run(interactive=False)
        self.assertEqual(STATE.known_addons, {'service.skzconnect': True, 'plugin.skzconnect.status': True})
        self.assertEqual([addon_id for addon_id, _ in STATE.rpc], ['service.skzconnect', 'plugin.skzconnect.status'])

    def test_einschalten_scheitert_nutzer_wird_aufgefordert(self):
        STATE.enable_fails = True
        installer.run(interactive=True)
        self.assertIn(text(32006, 'service.skzconnect, plugin.skzconnect.status'), STATE.dialogs[0][1])

    def test_aufruf_schaltet_vorhandene_ein(self):
        installer.install_addons()  # wie von einer früheren Bundle-Version hinterlassen: kopiert, aber abgeschaltet
        installer.run(interactive=True)
        self.assertEqual(STATE.known_addons, {'service.skzconnect': True, 'plugin.skzconnect.status': True})

    def test_dialoge_in_kodis_sprache(self):
        STATE.language = 'de_de'
        STATE.yesno = True
        installer.run(interactive=True)
        self.assertEqual(STATE.dialogs[0], ('ok', 'Installiert: service.skzconnect, plugin.skzconnect.status\n\n'
                                                  'Kodi neu starten, damit die Add-ons registriert werden.'))
        self.assertEqual(STATE.dialogs[1], ('yesno', 'Kodi jetzt neu starten?'))
        self.assertEqual(STATE.builtins, ['UpdateLocalAddons', 'RestartApp'])

    def test_schon_installiert(self):
        installer.install_addons()
        STATE.known_addons = {'service.skzconnect': True, 'plugin.skzconnect.status': True}
        installer.run(interactive=True)
        self.assertEqual(STATE.dialogs, [('ok', text(32002))])
        self.assertEqual(STATE.builtins, [])

    def test_beim_kodi_start_einmal(self):
        flag = os.path.join(kodi_stubs.translate_path('special://profile/addon_data/script.skzconnect.bundle/'),
                            'installed.flag')
        self.addCleanup(lambda: os.path.exists(flag) and os.remove(flag))
        # service.py läuft beim Import (wie in Kodi) und setzt seinen Ordner vor den Suchpfad – danach zurücksetzen
        with mock.patch.object(sys, 'path', list(sys.path)):
            kodi_stubs.load('script.skzconnect.bundle', 'service.py', 'bundle_service')
            self.assertEqual(STATE.dialogs, [('yesno', text(32000, 'service.skzconnect, plugin.skzconnect.status') + '\n' +
                                              text(32004))])
            kodi_stubs.load('script.skzconnect.bundle', 'service.py', 'bundle_service')  # zweiter Start: Merker da
        self.assertEqual(len(STATE.dialogs), 1)
        self.assertTrue(os.path.exists(flag))

    MENU = ('<?xml version="1.0" encoding="UTF-8"?>\n<shortcuts>\n' + ''.join(
        '\t<shortcut>\n\t\t<defaultID>{0}</defaultID>\n\t\t<label>{0}</label>\n\t</shortcut>\n'.format(i)
        for i in ('movies', 'settings', 'power')) + '</shortcuts>\n')

    def skin(self, default=MENU, user=None, props=None):
        """Skin-Ordner vorbereiten: Standardmenü des Skins, Menüdatei des Nutzers, .properties (None = fehlt)."""
        shortcuts = os.path.join(kodi_stubs.ROOT, 'shortcuts')
        shutil.rmtree(shortcuts, ignore_errors=True)
        os.makedirs(shortcuts)
        paths = {'SKIN_MENU_XML': os.path.join(shortcuts, 'skin.xml'),
                 'MENU_XML': os.path.join(shortcuts, 'mainmenu.DATA.xml'),
                 'PROPS_FILE': os.path.join(shortcuts, 'skin.properties')}
        for name, content in (('SKIN_MENU_XML', default), ('MENU_XML', user), ('PROPS_FILE', props)):
            if content is not None:
                with open(paths[name], 'w', encoding='utf-8') as f:
                    f.write(content)
        patcher = mock.patch.multiple(installer, SHORTCUTS_DIR=shortcuts, **paths)
        patcher.start()
        self.addCleanup(patcher.stop)
        return shortcuts

    def menu_ids(self):
        return [s.findtext('defaultID') for s in ET.parse(installer.MENU_XML).getroot().findall('shortcut')]

    def test_ohne_eigenes_menue_bleibt_das_standardmenue(self):
        self.skin()
        self.assertTrue(installer.integrate_silvo())
        self.assertEqual(self.menu_ids(), ['movies', 'skzconnect', 'settings', 'power'])

    def test_ohne_standardmenue_bleibt_der_skin_unveraendert(self):
        shortcuts = self.skin(default=None)
        self.assertFalse(installer.integrate_silvo())
        self.assertEqual(os.listdir(shortcuts), [])

    def test_eigenes_menue_bleibt_und_wird_gesichert(self):
        own = '<shortcuts>\n\t<shortcut><defaultID>eigenes</defaultID></shortcut>\n</shortcuts>'
        self.skin(user=own)
        self.assertTrue(installer.integrate_silvo())
        self.assertEqual(self.menu_ids(), ['eigenes', 'skzconnect'])
        with open(installer.MENU_XML + '.skzconnect.bak', encoding='utf-8') as f:
            self.assertEqual(f.read(), own)

    def test_unlesbares_eigenes_menue_bleibt_unveraendert(self):
        self.skin(user='<shortcuts><shortcut>')
        self.assertFalse(installer.integrate_silvo())
        with open(installer.MENU_XML, encoding='utf-8') as f:
            self.assertEqual(f.read(), '<shortcuts><shortcut>')

    def test_menue_frueherer_bundle_version_wird_wiederhergestellt(self):
        self.skin(user='<shortcuts>\n\t<shortcut><defaultID>skzconnect</defaultID>'
                       '<action>RunScript(service.skzconnect)</action></shortcut>\n</shortcuts>')
        self.assertTrue(installer.integrate_silvo())
        self.assertEqual(self.menu_ids(), ['movies', 'skzconnect', 'settings', 'power'])

    def test_widget_einstellungen_im_alten_format_bleiben(self):
        self.skin(props=repr([['mainmenu', 'movies', 'widget', 'Filme']]))
        self.assertTrue(installer.integrate_silvo())
        with open(installer.PROPS_FILE, encoding='utf-8') as f:
            data = json.load(f)
        self.assertIn(['mainmenu', 'movies', 'widget', 'Filme'], data)
        self.assertIn('service.skzconnect', [e[1] for e in data])

    def test_unlesbare_widget_einstellungen_werden_nicht_ueberschrieben(self):
        self.skin(props='[["mainmenu", "movies"')
        installer.integrate_silvo()
        with open(installer.PROPS_FILE, encoding='utf-8') as f:
            self.assertEqual(f.read(), '[["mainmenu", "movies"')

    def test_skin_eintrag_uebersetzt(self):
        self.skin()
        STATE.language = 'fr_fr'
        self.assertTrue(installer.integrate_silvo())
        self.assertFalse(installer.integrate_silvo())  # schon eingetragen
        with open(installer.MENU_XML, encoding='utf-8') as f:
            self.assertIn('<label2>Manettes</label2>', f.read())
        with open(installer.PROPS_FILE, encoding='utf-8') as f:
            props = {p[2]: p[3] for p in json.load(f)}
        self.assertEqual(props['widgetName'], 'SKZ Connect - Manettes')
        self.assertIn('SkzConnect.Reload', props['widgetPath'])

    def test_alle_texte_in_allen_sprachen(self):
        for language in ('en_gb', 'de_de', 'es_es', 'fr_fr', 'it_it', 'pt_pt', 'pt_br', 'nl_nl', 'pl_pl', 'ru_ru',
                         'ja_jp', 'zh_cn', 'ko_kr'):
            table = kodi_stubs.strings('script.skzconnect.bundle', language)
            self.assertEqual(sorted(table), list(range(32000, 32008)), language)
            self.assertTrue(all(table.values()), language)


if __name__ == '__main__':
    unittest.main()
