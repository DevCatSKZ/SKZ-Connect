# -*- coding: utf-8 -*-
"""service.skzconnect/default.py: Selbsttest mit dem gewählten Adapter, Details in Kodis Sprache."""
import json
import types
import unittest
from unittest import mock

import kodi_stubs
from kodi_stubs import STATE
from resources.lib import common
from resources.lib.common import text

menu = kodi_stubs.load('service.skzconnect', 'default.py', 'skzconnect_menu')
kodi_stubs.xbmcgui.DialogProgress = lambda: types.SimpleNamespace(create=lambda *a: None, close=lambda: None)


class SelftestTest(unittest.TestCase):
    def setUp(self):
        kodi_stubs.reset()

    def run_selftest(self, *entries):
        output = '\n'.join(json.dumps(e) for e in entries)
        with mock.patch.object(common, 'has_daemon', return_value=True), \
                mock.patch.object(common, 'binary_candidates', return_value=['skzconnect']), \
                mock.patch.object(menu.subprocess, 'run', return_value=types.SimpleNamespace(stdout=output)) as run:
            menu.run_selftest()
        return run.call_args.args[0]

    def test_gewaehlter_adapter(self):
        self.assertNotIn('--adapter', self.run_selftest({'result': 'ok'}))
        STATE.settings['adapter'] = ' hci1 '
        args = self.run_selftest({'result': 'ok'})
        self.assertEqual(args[args.index('--adapter') + 1], 'hci1')

    def detail(self, detail):
        return menu.selftest_detail({'detail': detail})

    def test_details_uebersetzt(self):
        address = 'AA:BB:CC:DD:EE:01'
        hci = '/org/bluez/hci0'
        for german, expected in (
                ('angelegt', ''), ('angelegt als /dev/input/event5', '/dev/input/event5'),
                ('BlueZ erreichbar', ''), ('lesbar', ''), ('kein Bluetooth-Adapter gefunden', text(30610)),
                ('{0} {1} an'.format(hci, address), '{0} {1}'.format(hci, address)),
                ('{0} {1} aus'.format(hci, address), '{0} {1} – {2}'.format(hci, address, text(30608))),
                (hci + ': Bluetooth LE vorhanden', hci),
                (hci + ': kein Bluetooth LE – Switch-2-Controller gehen nicht, andere Controller schon',
                 '{0} – {1}'.format(hci, text(30635))),
                (hci + ': BlueZ meldet keine Rollen (ältere Version) – Bluetooth LE angenommen', hci),
                ('BlueZ nicht erreichbar – Bluetooth-Dienst aktiv? (timeout)', text(30608) + ' (timeout)'),
                ('Permission denied', 'Permission denied')):
            self.assertEqual(self.detail(german), expected)

    def test_deutsch_bleibt(self):
        STATE.language = 'de_de'
        self.assertEqual(self.detail('angelegt als /dev/input/event5'), 'angelegt als /dev/input/event5')

    def test_anzeige_ohne_leere_zeile(self):
        self.run_selftest({'check': 'bluez', 'ok': True, 'required': True, 'detail': 'BlueZ erreichbar'},
                          {'check': 'adapter', 'ok': False, 'required': True, 'detail': 'kein Bluetooth-Adapter gefunden'},
                          {'result': 'fail'})
        shown = STATE.dialogs[-1][1]
        self.assertIn('[B]{0}[/B][CR]['.format(text(30641)), shown)
        self.assertTrue(shown.endswith(text(30610)))


if __name__ == '__main__':
    unittest.main()
