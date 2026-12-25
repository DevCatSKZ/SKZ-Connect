# -*- coding: utf-8 -*-
"""Installiert die mitgelieferten SKZ-Connect-Add-ons und richtet (falls vorhanden) im Skin Aeon Nox Silvo den
Menüpunkt samt Controller-Widget ein."""
import ast
import json
import os
import re
import shutil
import xml.etree.ElementTree as ET
import zipfile

import xbmc
import xbmcaddon
import xbmcgui
import xbmcvfs

ADDON = xbmcaddon.Addon()
ADDON_DIR = xbmcvfs.translatePath(ADDON.getAddonInfo('path'))
DATA_DIR = os.path.join(ADDON_DIR, 'resources', 'data')
ADDONS_DIR = xbmcvfs.translatePath('special://home/addons')
PROFILE_DIR = xbmcvfs.translatePath('special://profile')

# Mitgelieferte Add-ons. Ihre ZIPs (<id>-<version>.zip) legt linux/build-kodi-addon.ps1 beim Bauen jeweils in der
# aktuellen Version nach resources/data – darum hier keine festen Dateinamen.
BUNDLED = ['service.skzconnect', 'plugin.skzconnect.status']

SKIN_ID = 'skin.aeon.nox.silvo'
SHORTCUTS_DIR = os.path.join(PROFILE_DIR, 'addon_data', 'script.skinshortcuts')
MENU_XML = os.path.join(SHORTCUTS_DIR, 'mainmenu.DATA.xml')
SKIN_MENU_XML = os.path.join(ADDONS_DIR, SKIN_ID, 'shortcuts', 'mainmenu.DATA.xml')  # Standardmenü des Skins
PROPS_FILE = os.path.join(SHORTCUTS_DIR, SKIN_ID + '.properties')

MENU_LABEL = 'SKZ Connect'
WIDGET_PATH = ('plugin://plugin.skzconnect.status/?reload='
               '$INFO[Window(Home).Property(widgetreload)]'
               '$INFO[Window(Home).Property(widgetreload2)]'
               '$INFO[Window(Home).Property(SkzConnect.Reload)]')
ICON_PATH = os.path.join(ADDONS_DIR, 'service.skzconnect', 'resources', 'icon.png')


def text(string_id, *args):
    """Übersetzter Text aus resources/language (Kodis Sprache, sonst Englisch); {0} … werden ersetzt."""
    value = ADDON.getLocalizedString(string_id)
    return value.format(*args) if args else value


def widget_props():
    thumb = ICON_PATH.replace('\\', '/')
    thumb = 'image://{0}/'.format(
        thumb.replace('/', '%2f').replace(':', '%3a'))
    return [
        ('widget', 'Addon'),
        ('widgetName', '{0} - {1}'.format(MENU_LABEL, text(32005))),
        ('widgetType', 'videos'),
        ('widgetTarget', 'videos'),
        ('widgetPath', WIDGET_PATH),
        ('widgetStyle', 'Extended Compact Panel'),
        ('widgetPanelInfo', 'true'),
        ('widgetTitle', 'Panel'),
        ('widgetCase', 'Glass'),
        ('icon', 'DefaultShortcut.png'),
        ('thumb', thumb),
    ]


def log(msg, level=xbmc.LOGINFO):
    xbmc.log('[SKZ Connect Bundle] ' + msg, level)


def _zip_version(name, addonid):
    return name[len(addonid) + 1:-len('.zip')]


def _version_key(version):
    return [int(p) if p.isdigit() else -1 for p in re.split(r'[.\-+~]', version)]


def bundled_zip(addonid):
    """Mitgelieferte ZIP eines Add-ons in resources/data (bei mehreren die neueste) oder None."""
    try:
        names = [n for n in os.listdir(DATA_DIR) if n.startswith(addonid + '-') and n.endswith('.zip')]
    except OSError:
        return None
    if not names:
        return None
    return os.path.join(DATA_DIR, max(names, key=lambda n: _version_key(_zip_version(n, addonid))))


def _installed_version(target):
    """Version aus der addon.xml eines installierten Add-ons; None, wenn sie fehlt oder unlesbar ist (kaputt)."""
    try:
        return ET.parse(os.path.join(target, 'addon.xml')).getroot().get('version') or None
    except (OSError, ET.ParseError):
        return None


def _needs_install(addonid, src):
    """Fehlt das Add-on, ist es älter als das mitgelieferte oder unvollständig (früher abgebrochenes Entpacken)?"""
    target = os.path.join(ADDONS_DIR, addonid)
    version = _installed_version(target)
    if version is None:
        return True
    have, bundled = _version_key(version), _version_key(_zip_version(os.path.basename(src), addonid))
    if have != bundled:
        return have < bundled
    with zipfile.ZipFile(src) as z:
        # bin/ zählt nicht: Die ZIPs je Gerät enthalten nur das Programm für einen Prozessor.
        return any(not os.path.exists(os.path.join(ADDONS_DIR, *name.split('/'))) for name in z.namelist()
                   if not name.startswith(addonid + '/bin/'))


def _replace_addon(addonid, src):
    """ZIP erst vollständig in einen Zwischenordner entpacken, dann den Add-on-Ordner austauschen: Bricht das Entpacken ab
    (Speicher voll, Strom weg), bleibt der bisherige Stand unberührt."""
    target = os.path.join(ADDONS_DIR, addonid)
    staging = os.path.join(ADDONS_DIR, '.skzconnect-bundle.tmp')  # gleiches Laufwerk: Umbenennen statt Kopieren
    old = os.path.join(staging, 'alt')
    shutil.rmtree(staging, ignore_errors=True)
    try:
        with zipfile.ZipFile(src) as z:
            z.extractall(staging)
        enabled = os.path.isdir(target) and is_enabled(addonid)
        if enabled:
            set_enabled(addonid, False)  # laufenden Dienst vor dem Austausch anhalten
        try:
            if os.path.isdir(target):
                os.rename(target, old)
            try:
                os.rename(os.path.join(staging, addonid), target)
            except OSError:
                if os.path.isdir(old):
                    os.rename(old, target)
                raise
        except OSError:
            if enabled:
                set_enabled(addonid, True)
            raise
    finally:
        shutil.rmtree(staging, ignore_errors=True)


def install_addons():
    """Mitgelieferte Add-ons nach special://home/addons entpacken: fehlende, ältere und unvollständige.
    Ergebnis: (installierte, fehlgeschlagene, einzuschaltende) – ein von Hand abgeschaltetes Add-on bleibt bei einer
    Aktualisierung aus."""
    installed, failed, enable = [], [], []
    for addonid in BUNDLED:
        src = bundled_zip(addonid)
        if src is None:
            log('fehlt: {0} in {1}'.format(addonid, DATA_DIR))
            continue
        try:
            if not _needs_install(addonid, src):
                continue
            wanted = _installed_version(os.path.join(ADDONS_DIR, addonid)) is None or is_enabled(addonid)
            _replace_addon(addonid, src)
        except (OSError, zipfile.BadZipFile) as e:
            log('{0} nicht installiert: {1}'.format(addonid, e), xbmc.LOGERROR)
            failed.append(addonid)
            continue
        installed.append(addonid)
        if wanted:
            enable.append(addonid)
        log('installiert: {0} ({1})'.format(addonid, os.path.basename(src)))
    return installed, failed, enable


# ---------- Bei Kodi anmelden ----------

def _json_rpc(method, **params):
    try:
        reply = json.loads(xbmc.executeJSONRPC(json.dumps(
            {'jsonrpc': '2.0', 'id': 1, 'method': method, 'params': params})))
    except ValueError:
        return None
    return reply.get('result') if isinstance(reply, dict) else None


def is_enabled(addonid):
    """Kennt Kodi das Add-on, und ist es eingeschaltet?"""
    result = _json_rpc('Addons.GetAddonDetails', addonid=addonid, properties=['enabled'])
    return isinstance(result, dict) and (result.get('addon') or {}).get('enabled') is True


def set_enabled(addonid, enabled):
    _json_rpc('Addons.SetAddonEnabled', addonid=addonid, enabled=enabled)


def register_addons(addonids):
    """Neue Add-ons bei Kodi anmelden und einschalten: In den Add-on-Ordner kopierte trägt Kodi als abgeschaltet ein.
    SetAddonEnabled meldet auch dann „OK“, wenn das Einschalten scheiterte – darum nachsehen. Ergebnis: die Add-ons,
    die danach noch nicht eingeschaltet sind."""
    xbmc.executebuiltin('UpdateLocalAddons', True)
    for addonid in addonids:  # Reihenfolge von BUNDLED: erst der Dienst, dann das Plugin, das ihn braucht
        if not is_enabled(addonid):
            set_enabled(addonid, True)
    missing = [addonid for addonid in addonids if not is_enabled(addonid)]
    if missing:
        log('nicht eingeschaltet: ' + ', '.join(missing), xbmc.LOGWARNING)
    return missing


def _read(path):
    with open(path, encoding='utf-8') as f:
        return f.read()


def _write(path, content):
    """Atomar schreiben; eine vorhandene Datei vorher als <Datei>.skzconnect.bak sichern."""
    if os.path.isfile(path):
        shutil.copyfile(path, path + '.skzconnect.bak')
    temp = path + '.skzconnect.tmp'
    with open(temp, 'w', encoding='utf-8') as f:
        f.write(content)
    os.replace(temp, path)


def _base_menu():
    """Menü, in das der Eintrag kommt: die Menüdatei des Nutzers, sonst das Standardmenü des Skins. skinshortcuts nimmt
    die Nutzerdatei anstelle des Standardmenüs (es mischt nicht) – eine Datei nur mit unserem Eintrag ließe alle anderen
    Menüpunkte verschwinden. None, wenn es keine brauchbare Grundlage gibt."""
    try:
        xml = _read(MENU_XML)
        shortcuts = ET.fromstring(xml.encode('utf-8')).findall('shortcut')
        # Frühere Bundle-Versionen legten genau so eine Datei nur mit unserem Eintrag an – dann neu aufbauen.
        if not (len(shortcuts) == 1 and shortcuts[0].findtext('defaultID') == 'skzconnect'):
            return xml
    except FileNotFoundError:
        pass
    except (OSError, ValueError, ET.ParseError) as e:
        log('Skin-Menü unlesbar, bleibt unverändert: {0}'.format(e), xbmc.LOGWARNING)
        return None
    try:
        xml = _read(SKIN_MENU_XML)
        if ET.fromstring(xml.encode('utf-8')).find('shortcut') is not None:
            return xml
    except (OSError, ValueError, ET.ParseError) as e:
        log('Standardmenü des Skins: {0}'.format(e), xbmc.LOGWARNING)
    return None


def _read_properties():
    """Eigenschaften aus der .properties-Datei von skinshortcuts: JSON, in älteren Fassungen eine Python-Liste.
    Fehlt sie: leere Liste. Unlesbar: None – dann nicht überschreiben, darin stehen die Widgets des Nutzers."""
    try:
        raw = _read(PROPS_FILE)
    except FileNotFoundError:
        return []
    except (OSError, ValueError):
        return None
    for parse in (json.loads, ast.literal_eval):
        try:
            data = parse(raw)
        except (ValueError, SyntaxError):
            continue
        if isinstance(data, list) and all(isinstance(e, (list, tuple)) and len(e) >= 4 for e in data):
            return data
    return None


def integrate_silvo():
    """SKZ-Connect-Menüpunkt und Controller-Widget in Aeon Nox Silvo eintragen."""
    if not os.path.isdir(SHORTCUTS_DIR):
        return False
    xml = _base_menu()
    if xml is None:
        log('kein Menü als Grundlage gefunden – Skin bleibt unverändert')
        return False
    changed = False

    # --- Menüpunkt in mainmenu.DATA.xml ---
    if 'service.skzconnect' not in xml:
        thumb = ICON_PATH.replace('\\', '/')
        thumb = 'image://{0}/'.format(
            thumb.replace('/', '%2f').replace(':', '%3a'))
        item = ('\t<shortcut>\n'
                '\t\t<defaultID>skzconnect</defaultID>\n'
                '\t\t<label>{0}</label>\n'
                '\t\t<label2>{1}</label2>\n'
                '\t\t<icon>DefaultShortcut.png</icon>\n'
                '\t\t<thumb>{2}</thumb>\n'
                '\t\t<action>RunScript(service.skzconnect)</action>\n'
                '\t</shortcut>\n').format(MENU_LABEL, text(32005), thumb)
        pos = xml.rfind('<shortcut>', 0, max(xml.find('<defaultID>settings</defaultID>'), 0))
        if pos < 0:
            pos = xml.rfind('</shortcuts>')
        if pos < 0:
            log('Skin-Menü hat ein unbekanntes Format – bleibt unverändert', xbmc.LOGWARNING)
            return False
        _write(MENU_XML, xml[:pos] + item.lstrip('\t') + '\t' + xml[pos:])
        changed = True
        log('Menueeintrag hinzugefuegt')

    # --- Widget-Eigenschaften ---
    data = _read_properties()
    if data is None:
        log('Widget-Einstellungen des Skins unlesbar – bleiben unverändert', xbmc.LOGWARNING)
        return changed
    have = {tuple(e[:3]) for e in data}
    missing = [['mainmenu', 'service.skzconnect', prop, value] for prop, value in widget_props()
               if ('mainmenu', 'service.skzconnect', prop) not in have]
    if missing:
        _write(PROPS_FILE, json.dumps(list(data) + missing, indent=4))
        changed = True
        log('Widget-Properties geschrieben')
    return changed


def run(interactive=True):
    """Installieren, einschalten, Skin einrichten. Ergebnis: (installierte Add-ons, Skin geändert, Probleme als Texte)."""
    installed, failed, enable = install_addons()
    if interactive:
        # Von Hand aufgerufen: auch schon vorhandene, aber abgeschaltete Add-ons einschalten.
        enable = [a for a in BUNDLED if a in enable or (os.path.isdir(os.path.join(ADDONS_DIR, a)) and not is_enabled(a))]
    not_enabled = register_addons(enable) if installed or enable else []
    problems = []
    if failed:
        problems.append(text(32007, ', '.join(failed)))
    if not_enabled:
        problems.append(text(32006, ', '.join(not_enabled)))
    skin_done = False
    if os.path.isdir(xbmcvfs.translatePath(
            'special://home/addons/' + SKIN_ID)):
        try:
            skin_done = integrate_silvo()
        except OSError as e:
            log('Skin-Einbindung: {0}'.format(e), xbmc.LOGERROR)

    if interactive:
        dialog = xbmcgui.Dialog()
        if installed:
            dialog.ok('SKZ Connect Bundle', '\n\n'.join([text(32000, ', '.join(installed))] + problems + [text(32001)]))
        else:
            msg = '\n\n'.join(problems) or text(32002)
            if skin_done:
                msg += '\n' + text(32003)
            dialog.ok('SKZ Connect Bundle', msg)
        if installed or skin_done:
            if dialog.yesno('SKZ Connect Bundle', text(32004)):
                xbmc.executebuiltin('RestartApp')
    return installed, skin_done, problems
