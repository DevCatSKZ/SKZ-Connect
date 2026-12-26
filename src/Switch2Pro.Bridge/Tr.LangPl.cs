using System.Text.RegularExpressions;

namespace Switch2Pro.Bridge;

/// <summary>Feste Texte Deutsch → Polnisch. Schlüssel bleiben die deutschen Originaltexte.</summary>
internal static partial class Tr
{
    private static readonly Dictionary<string, string> TextsPl = new(StringComparer.Ordinal)
    {
        ["Controllerbilder"] = "Obrazy kontrolerów",
        ["Nur Tasten"] = "Tylko przyciski",
        // ---------- Kodi (DevCatSKZ Repository) ----------
        ["Kodi"] = "Kodi",
        ["In Kodi einrichten"] = "Skonfiguruj w Kodi",
        ["Kodi herunterladen …"] = "Pobierz Kodi …",
        ["Das DevCatSKZ Repository liegt jetzt in Kodi. Starte Kodi (neu) und schalte es ein: Add-ons → Meine Add-ons → Add-on-Repository → DevCatSKZ Repository → Aktivieren."] = "DevCatSKZ Repository jest już w Kodi. Uruchom (ponownie) Kodi i włącz je: Dodatki → Moje dodatki → Repozytorium dodatków → DevCatSKZ Repository → Włącz.",
        ["Download fehlgeschlagen – bitte die Internetverbindung prüfen."] = "Pobieranie nie powiodło się – sprawdź połączenie z internetem.",
        ["Einrichten fehlgeschlagen – der Kodi-Ordner ist nicht beschreibbar. Nutze „Repository herunterladen“."] = "Konfiguracja nie powiodła się – folder Kodi nie jest zapisywalny. Użyj „Pobierz repozytorium”.",
        ["Herunterladen …"] = "Pobierz …",
        ["DevCatSKZ Repository in Kodi einrichten"] = "Skonfiguruj DevCatSKZ Repository w Kodi",
        ["Kodi ist auf diesem PC installiert. Legt das Repository direkt in Kodi ab. Darüber kommen unsere Kodi-Plugins mit automatischen Updates. Danach in Kodi: Add-ons → Meine Add-ons → Add-on-Repository → DevCatSKZ Repository → Aktivieren."] = "Kodi jest zainstalowany na tym komputerze. Umieszcza repozytorium bezpośrednio w Kodi. Dzięki niemu nasze wtyczki Kodi aktualizują się automatycznie. Potem w Kodi: Dodatki → Moje dodatki → Repozytoria dodatków → DevCatSKZ Repository → Włącz.",
        ["Kodi ist auf diesem PC nicht installiert. Mit Kodi für Windows funktionieren deine Controller auch ohne Plugin – sie erscheinen dort als Xbox-Controller."] = "Kodi nie jest zainstalowane na tym komputerze. W Kodi dla Windows twoje kontrolery działają nawet bez wtyczki – widoczne są tam jako kontrolery Xbox.",
        ["Repository herunterladen"] = "Pobierz repozytorium",
        ["Speichert repository.devcatskz.zip im Download-Ordner – zum Installieren auf einem anderen Gerät über „Aus ZIP-Datei installieren“."] = "Zapisuje repository.devcatskz.zip w folderze Pobrane – do instalacji na innym urządzeniu przez „Zainstaluj z pliku zip”.",
        ["Kodi-Plugin für LibreELEC"] = "Wtyczka Kodi dla LibreELEC",
        ["Braucht Kodi ein Plugin?"] = "Czy Kodi potrzebuje wtyczki?",
        ["Nur auf anderen Geräten: Kodi für Windows braucht keins – deine Controller erscheinen dort als Xbox-Controller. Auf Raspberry Pi, LibreELEC und anderen Kodi-Geräten zeigt das Plugin verbundene Controller und Akkustand."] = "Tylko na innych urządzeniach: Kodi dla Windows jej nie potrzebuje – twoje kontrolery pojawiają się tam jako kontrolery Xbox. Na Raspberry Pi, LibreELEC i innych urządzeniach z Kodi wtyczka pokazuje podłączone kontrolery i poziom baterii.",
        ["Kodi-Plugin für LibreELEC (installiert)"] = "Wtyczka Kodi dla LibreELEC (zainstalowana)",
        ["Für Raspberry Pi und andere Geräte mit LibreELEC: SKZ Connect als Kodi-Plugin (alle Geräte). Am einfachsten über das DevCatSKZ Repository."] = "Dla Raspberry Pi i innych urządzeń z LibreELEC: SKZ Connect jako wtyczka Kodi (wszystkie urządzenia). Najprościej przez DevCatSKZ Repository.",
        // ---------- Fenster, Reiter, Abschnitte ----------
        ["Controller"] = "Kontrolery",
        // ---------- Desktop-Modus, Testseite, Vorlagen, Diagnose ----------
        ["Einblendung beim Verbinden"] = "Powiadomienie przy połączeniu",
        ["Kurze Anzeige am Bildschirmrand mit Spieler, Controller und Akkustand."] = "Krótki komunikat przy krawędzi ekranu z graczem, kontrolerem i baterią.",
        ["Desktop-Modus"] = "Tryb pulpitu",
        ["Läuft kein Spiel, steuert der Controller Windows: linker Stick = Maus, rechter Stick = Scrollen, A = Klick, B = Rechtsklick, X = Taskansicht, Y = Bildschirmtastatur, Steuerkreuz = Pfeiltasten, LB/RB = zurück/vor, Start = Enter, Back = Esc, HOME = Startmenü. Back + Start 1 Sekunde halten pausiert ihn. In Vollbildspielen und Programmen mit eigenem Profil ist er automatisch aus."] = "Gdy nie działa żadna gra, kontroler steruje systemem Windows: lewa gałka = mysz, prawa gałka = przewijanie, A = klik, B = prawy klik, X = widok zadań, Y = klawiatura ekranowa, krzyżak = strzałki, LB/RB = wstecz/dalej, Start = Enter, Back = Esc, HOME = menu Start. Przytrzymaj Back + Start przez 1 sekundę, aby wstrzymać. W grach pełnoekranowych i programach z własnym profilem wyłącza się automatycznie.",
        ["Zeigergeschwindigkeit"] = "Szybkość wskaźnika",
        ["RT gedrückt halten macht den Zeiger langsam und genau."] = "Przytrzymaj RT, aby wskaźnik był wolny i precyzyjny.",
        ["Desktop-Steuerung pausiert – Back + Start halten zum Fortsetzen."] = "Sterowanie pulpitem wstrzymane – przytrzymaj Back + Start, aby wznowić.",
        ["Desktop-Steuerung aktiv – der Controller steuert Maus und Tastatur."] = "Sterowanie pulpitem aktywne – kontroler steruje myszą i klawiaturą.",
        ["Test"] = "Test",
        ["Trigger"] = "Spusty",
        ["Bewegung"] = "Ruch",
        ["Rundheit"] = "Okrągłość",
        ["Berichte/s"] = "raportów/s",
        ["Vibration testen"] = "Testuj wibracje",
        ["Kreis zurücksetzen"] = "Zresetuj okrąg",
        ["Controller testen"] = "Testuj kontroler",
        ["Sticks einmal langsam ganz im Kreis drehen – die Linie zeigt, wie rund sie laufen. Gedrückte Tasten erscheinen unten in der Anzeige."] = "Obróć każdą gałkę raz powoli po pełnym okręgu – linia pokazuje, jak okrągło się porusza. Naciśnięte przyciski widać na dole.",
        ["🔇  Ton aus/an"] = "🔇  Wycisz/włącz dźwięk",
        ["⏭  Nächster Titel"] = "⏭  Następny utwór",
        ["⏮  Vorheriger Titel"] = "⏮  Poprzedni utwór",
        ["🎙  Mikrofon stumm (Win+Alt+K)"] = "🎙  Wycisz mikrofon (Win+Alt+K)",
        ["🎙  Discord: Mikrofon stumm (Strg+Umschalt+M)"] = "🎙  Discord: wycisz mikrofon (Ctrl+Shift+M)",
        ["🎧  Discord: Ton aus (Strg+Umschalt+D)"] = "🎧  Discord: wyłącz dźwięk (Ctrl+Shift+D)",
        ["🖥  Desktop anzeigen (Win+D)"] = "🖥  Pokaż pulpit (Win+D)",
        ["🗂  Taskansicht (Win+Tab)"] = "🗂  Widok zadań (Win+Tab)",
        ["↔  Zum letzten Fenster (Alt+Tab)"] = "↔  Ostatnie okno (Alt+Tab)",
        ["Diagnose exportieren"] = "Eksportuj diagnostykę",
        ["Protokoll, Einstellungen und Systeminfos als ZIP-Datei – zum Anhängen an eine Fehlermeldung. Enthält keine Kopplungsschlüssel."] = "Dziennik, ustawienia i informacje o systemie w pliku ZIP – do dołączenia do zgłoszenia problemu. Nie zawiera kluczy parowania.",
        // ---------- Desktop-Widget ----------
        ["Desktop-Widget"] = "Widżet pulpitu",
        ["Kleines Kärtchen auf dem Desktop: verbundene Controller, Akku, Verbindung und Ausgabe auf einen Blick. Mit der Maus verschieben, Rechtsklick für Optionen, Doppelklick öffnet SKZ Connect."] = "Mała karta na pulpicie: podłączone kontrolery, bateria, połączenie i wyjście w skrócie. Przeciągnij myszą, prawy przycisk – opcje, dwuklik otwiera SKZ Connect.",
        ["Immer im Vordergrund"] = "Zawsze na wierzchu",
        ["Widget bleibt über allen Fenstern sichtbar (sonst nur auf dem Desktop)."] = "Widżet pozostaje widoczny nad wszystkimi oknami (w przeciwnym razie tylko na pulpicie).",
        ["Kompakte Ansicht"] = "Widok kompaktowy",
        ["Eine Zeile je Controller: Spieler, Name und Akku."] = "Jeden wiersz na kontroler: gracz, nazwa i bateria.",
        ["Deckkraft"] = "Krycie",
        ["nativ"] = "natywny",
        ["Xbox · nativ"] = "Xbox · natywny",
        ["Controller einschalten oder SYNC drücken"] = "Włącz kontroler lub naciśnij SYNC",
        ["SKZ Connect öffnen"] = "Otwórz SKZ Connect",
        ["Position zurücksetzen"] = "Resetuj pozycję",
        ["Widget ausblenden"] = "Ukryj widżet",
        // ---------- Status-Kopfzeile, Ansicht ----------
        ["Farbschema"] = "Schemat kolorów",
        ["Farben für Akzente, Knöpfe, Flächen und Ränder."] = "Kolory akcentów, przycisków, powierzchni i obramowań.",
        ["bereit"] = "gotowy",
        ["nicht verfügbar"] = "niedostępny",
        ["Niedrigster Akku"] = "Najniższa bateria",
        ["lädt"] = "ładuje",
        ["gemischt"] = "mieszane",
        ["HidHide fehlt"] = "brak HidHide",
        ["Groß"] = "Duży",
        ["Kompakt"] = "Kompaktowy",
        ["Einstellungen (optional)"] = "Ustawienia (opcjonalne)",
        ["1. Windows und Spiele sehen den Controller als …"] = "1. Windows i gry widzą kontroler jako …",
        ["2. Tasten A/B/X/Y"] = "2. Przyciski A/B/X/Y",
        ["3. Vibration, Sticks, Verbinden, Gyro-Maus"] = "3. Wibracje, gałki, łączenie, mysz żyroskopowa",
        ["4. Joy-Con"] = "4. Joy-Con",
        ["4. Joy-Con und Wii"] = "4. Joy-Con i Wii",
        ["Wii-Fernbedienung: Zeiger (Sensorleiste) steuert die Maus"] = "Pilot Wii: wskaźnik (pasek sensorów) steruje myszą",
        ["Zeiger"] = "Wskaźnik",
        ["kein Zeiger – Sensorleiste nicht im Blick"] = "brak wskaźnika – pasek sensorów poza zasięgiem",
        ["MotionPlus"] = "MotionPlus",
        ["5. Zielen, Sticks, Trigger, Turbo"] = "5. Celowanie, gałki, spusty, turbo",
        ["6. Tastenbelegung und Profile  (Taste → Gamepad, Tastatur, Maus, Gyro-Maus, Shift-Ebene)"] =
            "6. Przypisanie przycisków i profile  (przycisk → gamepad, klawiatura, mysz, mysz żyroskopowa, warstwa Shift)",
        ["Xbox-360-Controller  (empfohlen – läuft mit fast allen Spielen)"] = "Kontroler Xbox 360  (zalecany – działa z niemal wszystkimi grami)",
        ["PlayStation DualShock 4  (mit Bewegungssteuerung/Gyro – für Steam && Emulatoren)"] =
            "PlayStation DualShock 4  (ze sterowaniem ruchem/żyroskopem – dla Steam i emulatorów)",
        ["Xbox-Belegung  (nach Position: untere Taste = A)"] = "Układ Xbox  (według pozycji: dolny przycisk = A)",
        ["Nintendo-Belegung  (nach Beschriftung: A bleibt A)"] = "Układ Nintendo  (według oznaczenia: A pozostaje A)",
        ["Vibration"] = "Wibracje",
        ["Stärke:"] = "Siła:",
        ["Stick-Totzone (alle Controller):"] = "Martwa strefa gałki (wszystkie kontrolery):",
        ["Beim Verbinden kurz vibrieren"] = "Krótko wibruj przy połączeniu",
        ["Meldung bei Verbinden"] = "Powiadomienie o połączeniu",
        ["Wer meldet, wenn ein Controller verbunden oder getrennt wird."] = "Wybierz, kto powiadamia o podłączeniu lub odłączeniu kontrolera.",
        ["„SKZ Connect“ zeigt den echten Controller-Namen und schaltet die Gerätemeldungen von Windows ab."] = "\"SKZ Connect\" pokazuje prawdziwą nazwę kontrolera i wyłącza powiadomienia urządzeń Windows.",
        ["SKZ Connect (empfohlen)"] = "SKZ Connect (zalecane)",
        ["SKZ Connect und Windows"] = "SKZ Connect i Windows",
        ["Keine"] = "Brak",
        ["Gekoppelte Controller per Tastendruck verbinden (ohne SYNC)"] = "Łącz sparowane kontrolery naciśnięciem przycisku (bez SYNC)",
        ["Automatisch mit Windows starten"] = "Uruchamiaj automatycznie z Windows",
        ["Gyro für Emulatoren bereitstellen (Cemuhook/DSU, Port 26760 – wirkt nach Neustart)"] =
            "Udostępniaj żyroskop emulatorom (Cemuhook/DSU, port 26760 – aktywne po restarcie)",
        ["Beim Start nach neuer Version suchen (GitHub)"] = "Szukaj nowej wersji przy starcie (GitHub)",
        ["Ohne Eingabe automatisch trennen nach:"] = "Rozłącz automatycznie bez czynności po:",
        ["Gyro-Maus-Geschwindigkeit:"] = "Prędkość myszy żyroskopowej:",
        ["Sprache / Language:"] = "Język / Language:",
        ["Automatisch (wie Windows)"] = "Automatyczny (jak Windows)",
        ["nie"] = "nigdy",
        ["Zwei Joy-Con automatisch zu einem Controller zusammenfassen"] = "Automatycznie łącz dwa Joy-Con w jeden kontroler",
        ["Gyro beim Paar vom:"] = "Żyroskop pary z:",
        ["rechter Joy-Con (wie Switch)"] = "prawy Joy-Con (jak na Switch)",
        ["linker Joy-Con"] = "lewy Joy-Con",
        ["Joy-Con 2 als Maus, wenn er auf dem Tisch liegt"] = "Joy-Con 2 jako mysz, gdy leży na stole",
        ["Mausgeschwindigkeit:"] = "Prędkość myszy:",
        ["Maus: links/rechts umkehren"] = "Mysz: odwróć lewo/prawo",
        ["Maus: hoch/runter umkehren"] = "Mysz: odwróć góra/dół",
        ["Wie an der Switch: SL + SR eine Sekunde halten löst einen Joy-Con aus dem Paar. L am linken und R am rechten einzelnen Joy-Con gleichzeitig drücken verbindet sie wieder zum Paar. Die Wahl wird je Joy-Con gemerkt (auch nach dem nächsten Verbinden). Im Mausmodus: R/L = Linksklick, ZR/ZL = Rechtsklick, Stick drücken = Mittelklick, Stick hoch/runter = Scrollen."] =
            "Jak na Switch: przytrzymanie SL + SR przez sekundę odłącza Joy-Con od pary. Jednoczesne naciśnięcie L na lewym i R na prawym pojedynczym Joy-Con łączy je z powrotem. Wybór jest zapamiętywany dla każdego Joy-Con (także przy następnym połączeniu). W trybie myszy: R/L = lewy przycisk, ZR/ZL = prawy przycisk, wciśnięcie gałki = środkowy przycisk, gałka góra/dół = przewijanie.",
        ["Gyro als rechter Stick:"] = "Żyroskop jako prawa gałka:",
        ["aus (nur per Taste „Gyro-Stick“)"] = "wyłączony (tylko przyciskiem „gałka żyroskopowa”)",
        ["immer"] = "zawsze",
        ["beim Zielen (solange ZL / linker Trigger gedrückt)"] = "przy celowaniu (dopóki ZL / lewy spust jest wciśnięty)",
        ["hoch/runter umkehren"] = "odwróć góra/dół",
        ["Empfindlichkeit:"] = "Czułość:",
        ["Mindestausschlag:"] = "Minimalne wychylenie:",
        ["Stick-Kennlinie:"] = "Charakterystyka gałki:",
        ["Turbo (pro Sekunde):"] = "Turbo (na sekundę):",
        ["Analoge Trigger (GameCube) – Totzone:"] = "Spusty analogowe (GameCube) – martwa strefa:",
        ["voll gedrückt ab:"] = "wciśnięty do końca od:",
        ["Profil:"] = "Profil:",
        ["Neu …"] = "Nowy …",
        ["Umbenennen …"] = "Zmień nazwę …",
        ["Löschen"] = "Usuń",
        ["Exportieren …"] = "Eksportuj …",
        ["Importieren …"] = "Importuj …",
        ["Aktiv bei Programm:"] = "Aktywny przy programie:",
        ["Programm wählen …"] = "Wybierz program …",
        ["Standard"] = "Domyślny",
        ["Standard gilt immer, wenn kein anderes Profil passt"] = "Domyślny obowiązuje, gdy żaden inny profil nie pasuje",
        ["z. B. Cemu.exe, Ryujinx.exe"] = "np. Cemu.exe, Ryujinx.exe",
        ["Ein eigenes Profil wird automatisch aktiv, solange eines seiner Programme im Vordergrund ist (sonst gilt „Standard“). Im Infobereich-Menü lässt sich ein Profil auch fest wählen."] =
            "Własny profil aktywuje się automatycznie, gdy jeden z jego programów jest na pierwszym planie (inaczej obowiązuje „Domyślny”). Profil można też wybrać na stałe w menu zasobnika.",
        ["Controller:"] = "Kontroler:",
        ["Eigene Stick-Totzone für diesen Controller:"] = "Własna martwa strefa gałki dla tego kontrolera:",
        ["Normale Belegung"] = "Normalne przypisanie",
        ["Shift-Ebene (gilt, solange eine Taste mit „Shift-Ebene“ gehalten wird)"] = "Warstwa Shift (obowiązuje, dopóki przycisk „warstwa Shift” jest wciśnięty)",
        ["Alles auf Standard"] = "Resetuj wszystko",
        ["Schließen"] = "Zamknij",
        ["wie normale Belegung"] = "jak normalne przypisanie",

        // ---------- Belegungsziele und Vorlagen ----------
        ["— keine Funktion —"] = "— brak funkcji —",
        ["A (Xbox) / Kreuz (PS)"] = "A (Xbox) / Krzyżyk (PS)",
        ["B (Xbox) / Kreis (PS)"] = "B (Xbox) / Kółko (PS)",
        ["X (Xbox) / Viereck (PS)"] = "X (Xbox) / Kwadrat (PS)",
        ["Y (Xbox) / Dreieck (PS)"] = "Y (Xbox) / Trójkąt (PS)",
        ["Ansicht (Back) / Share"] = "Podgląd (Back) / Share",
        ["Menü (Start) / Options"] = "Menu (Start) / Options",
        ["Xbox-Taste / PS-Taste"] = "Przycisk Xbox / przycisk PS",
        ["Linker Stick-Klick"] = "Kliknięcie lewej gałki",
        ["Rechter Stick-Klick"] = "Kliknięcie prawej gałki",
        ["Steuerkreuz hoch"] = "Krzyżak w górę",
        ["Steuerkreuz runter"] = "Krzyżak w dół",
        ["Steuerkreuz links"] = "Krzyżak w lewo",
        ["Steuerkreuz rechts"] = "Krzyżak w prawo",
        ["Touchpad-Klick (nur DualShock 4)"] = "Kliknięcie touchpada (tylko DualShock 4)",
        ["🖱  Maus: Linksklick"] = "🖱  Mysz: lewy przycisk",
        ["🖱  Maus: Rechtsklick"] = "🖱  Mysz: prawy przycisk",
        ["🖱  Maus: Mittelklick"] = "🖱  Mysz: środkowy przycisk",
        ["🎯  Gyro-Maus (solange gehalten)"] = "🎯  Mysz żyroskopowa (dopóki wciśnięte)",
        ["🎯  Gyro-Maus ein/aus"] = "🎯  Mysz żyroskopowa wł./wył.",
        ["🎯  Gyro als rechter Stick (solange gehalten)"] = "🎯  Żyroskop jako prawa gałka (dopóki wciśnięte)",
        ["🎯  Gyro als rechter Stick ein/aus"] = "🎯  Żyroskop jako prawa gałka wł./wył.",
        ["⇧  Shift-Ebene (solange gehalten)"] = "⇧  Warstwa Shift (dopóki wciśnięte)",
        ["🔁  Turbo / Dauerfeuer …"] = "🔁  Turbo / ogień ciągły …",
        ["⏯  Makro (Tastenfolge) …"] = "⏯  Makro (sekwencja przycisków) …",
        ["📷  Bildschirmfoto speichern (Win+Druck)"] = "📷  Zapisz zrzut ekranu (Win+Print)",
        ["📷  Bildschirmausschnitt (Win+Umschalt+S)"] = "📷  Fragment ekranu (Win+Shift+S)",
        ["⏺  Letzte 30 Sekunden aufnehmen (Win+Alt+G)"] = "⏺  Nagraj ostatnie 30 sekund (Win+Alt+G)",
        ["⏺  Aufnahme starten/stoppen (Win+Alt+R)"] = "⏺  Rozpocznij/zatrzymaj nagrywanie (Win+Alt+R)",
        ["🎮  Xbox Game Bar (Win+G)"] = "🎮  Xbox Game Bar (Win+G)",
        ["🔊  Lauter"] = "🔊  Głośniej",
        ["🔉  Leiser"] = "🔉  Ciszej",
        ["⏯  Wiedergabe/Pause"] = "⏯  Odtwarzaj/Pauza",
        ["⌨  Andere Taste / Tastenkombination aufnehmen …"] = "⌨  Zapisz inny klawisz / skrót klawiszowy …",

        // ---------- Tastennamen ----------
        ["+ (Plus)"] = "+ (Plus)",
        ["− (Minus)"] = "− (Minus)",
        ["Aufnahme"] = "Przechwytywanie",
        ["GL (Rücktaste links)"] = "GL (tylny przycisk lewy)",
        ["GR (Rücktaste rechts)"] = "GR (tylny przycisk prawy)",
        ["Linker Stick drücken"] = "Wciśnij lewą gałkę",
        ["Rechter Stick drücken"] = "Wciśnij prawą gałkę",
        ["Stick drücken"] = "Wciśnij gałkę",
        ["A (groß, unten)"] = "A (duży, na dole)",
        ["B (links)"] = "B (lewy)",
        ["X (rechts)"] = "X (prawy)",
        ["Y (oben)"] = "Y (górny)",
        ["L (ganz durchgedrückt)"] = "L (wciśnięty do końca)",
        ["R (ganz durchgedrückt)"] = "R (wciśnięty do końca)",
        ["untere Taste (quer)"] = "dolny przycisk (poziomo)",
        ["rechte Taste (quer)"] = "prawy przycisk (poziomo)",
        ["linke Taste (quer)"] = "lewy przycisk (poziomo)",
        ["obere Taste (quer)"] = "górny przycisk (poziomo)",
        ["1 (quer) / Classic Y"] = "1 (poziomo) / Classic Y",
        ["2 (quer) / Classic B"] = "2 (poziomo) / Classic B",
        ["B (Abzug) / Classic ZR"] = "B (spust) / Classic ZR",
        ["Kreuz (unten)"] = "Krzyżyk (dół)",
        ["Kreis (rechts)"] = "Kółko (prawo)",
        ["Viereck (links)"] = "Kwadrat (lewo)",
        ["Dreieck (oben)"] = "Trójkąt (góra)",
        ["Create"] = "Create",
        ["Share"] = "Share",
        ["Options"] = "Options",
        ["PS-Taste"] = "Przycisk PS",
        ["Touchpad-Klick"] = "Kliknięcie touchpada",
        ["Mikro stumm"] = "Wycisz mikrofon",
        ["Fn links (Edge)"] = "Fn lewy (Edge)",
        ["Fn rechts (Edge)"] = "Fn prawy (Edge)",
        ["Rücktaste links (Edge)"] = "Tylny przycisk lewy (Edge)",
        ["Rücktaste rechts (Edge)"] = "Tylny przycisk prawy (Edge)",
        ["L3 (Stick drücken)"] = "L3 (wciśnij gałkę)",
        ["R3 (Stick drücken)"] = "R3 (wciśnij gałkę)",
        ["Ansicht/Zurück"] = "Podgląd/Wstecz",
        ["Menü/Start"] = "Menu/Start",
        ["Xbox-Taste"] = "Przycisk Xbox",

        // ---------- Controller-Namen ----------
        ["Wii-Fernbedienung"] = "Pilot Wii",
        ["Sony DualShock 4"] = "Sony DualShock 4",
        ["Sony DualSense"] = "Sony DualSense",
        ["Xbox-Controller"] = "Kontroler Xbox",
        ["Xbox-Controller (Microsoft)"] = "Kontroler Xbox (Microsoft)",
        ["XInput (USB, Bluetooth oder Xbox-Adapter)"] = "XInput (USB, Bluetooth lub adapter Xbox)",

        // ---------- Übersicht / Karten ----------
        ["Trennen"] = "Rozłącz",
        ["Vibrieren"] = "Wibruj",
        ["Gyro kalibrieren"] = "Kalibruj żyroskop",
        ["Ruhig liegen lassen …"] = "Połóż nieruchomo …",
        ["Kalibriert ✓"] = "Skalibrowano ✓",
        ["Hochkant halten"] = "Trzymaj pionowo",
        ["Quer halten"] = "Trzymaj poziomo",
        ["Joy-Con trennen"] = "Rozdziel Joy-Con",
        ["Zum Paar verbinden"] = "Połącz w parę",
        ["Joy-Con trennen – beide werden einzelne Controller"] = "Rozdziel Joy-Con – oba staną się osobnymi kontrolerami",
        ["Zum Paar verbinden – sucht einen freien Joy-Con"] = "Połącz w parę – szuka wolnego Joy-Cona",
        ["Doppelt angezeigt? Verstecken"] = "Wyświetlany podwójnie? Ukryj",
        ["amiibo lesen"] = "Odczytaj amiibo",
        ["Ring-Con ein"] = "Włącz Ring-Con",
        ["Ring-Con aus"] = "Wyłącz Ring-Con",
        ["Ring-Con wird gesucht …"] = "Szukanie Ring-Con …",
        ["IR-Kamera"] = "Kamera IR",
        ["Akku"] = "Bateria",
        ["Verbindung"] = "Połączenie",
        ["Adresse"] = "Adres",
        ["Seriennummer"] = "Numer seryjny",
        ["Firmware"] = "Firmware",
        ["Griff"] = "Uchwyt",
        ["Maus"] = "Mysz",
        ["Gedrückt"] = "Wciśnięty",
        ["unbekannt"] = "nieznany",
        ["Charging Grip – GL/GR aktiv"] = "Charging Grip – GL/GR aktywne",
        ["aktiv (liegt auf dem Tisch)"] = "aktywny (leży na stole)",
        ["bereit – zum Benutzen auf den Tisch legen"] = "gotowy – połóż na stole, aby używać",
        ["Bluetooth LE"] = "Bluetooth LE",
        ["Bluetooth"] = "Bluetooth",
        ["Bewegungssensor: keine Daten"] = "Czujnik ruchu: brak danych",
        ["quer halten: Steuerkreuz links,\n1 und 2 rechts"] = "poziomo: krzyżak po lewej,\n1 i 2 po prawej",

        // ---------- Tooltips ----------
        ["Verbindung trennen. Der Controller verbindet sich beim nächsten Tastendruck wieder."] =
            "Rozłącz. Kontroler połączy się ponownie przy następnym naciśnięciu przycisku.",
        ["Controller kurz vibrieren lassen – zeigt, welcher Controller dieser Spieler ist."] =
            "Sprawia, że kontroler krótko wibruje – pokazuje, który kontroler należy do tego gracza.",
        ["Controller ruhig auf den Tisch legen und klicken: misst den Gyro-Nullpunkt neu (gegen Abdriften)."] =
            "Połóż kontroler nieruchomo na stole i kliknij: ponownie mierzy punkt zerowy żyroskopu (przeciw dryfowi).",
        ["Einzelnen Joy-Con quer (wie an der Switch) oder hochkant halten – wird je Joy-Con gemerkt. Hochkant gilt die Tastenbelegung von „Joy-Con-Paar“."] =
            "Trzymaj pojedynczy Joy-Con poziomo (jak na Switch) lub pionowo – zapamiętywane dla każdego Joy-Con. Pionowo obowiązuje przypisanie „pary Joy-Con”.",
        ["Versteckt den per USB angeschlossenen Controller vor Spielen (HidHide), damit sie nur den virtuellen Xbox-Controller sehen."] =
            "Ukrywa przed grami kontroler podłączony przez USB (HidHide), aby widziały tylko wirtualny kontroler Xbox.",
        ["amiibo mit dem NFC-Leser lesen und als Datei (.bin) speichern – z. B. für Emulatoren."] =
            "Odczytuje amiibo czytnikiem NFC i zapisuje jako plik (.bin) – np. dla emulatorów.",
        ["Ring-Con am rechten Joy-Con ein-/ausschalten: zusammendrücken = rechter Trigger, auseinanderziehen = linker Trigger. Beim Einschalten den Ring nicht berühren."] =
            "Włącza/wyłącza Ring-Con prawego Joy-Con: ściśnięcie = prawy spust, rozciągnięcie = lewy spust. Nie dotykaj pierścienia przy włączaniu.",
        ["Live-Bild der IR-Kamera im rechten Joy-Con anzeigen."] = "Pokazuje obraz na żywo z kamery IR prawego Joy-Con.",
        ["Links = empfindlicher (kleine Drehung, großer Ausschlag), rechts = ruhiger."] = "Lewo = czułeś (mały obrót, duże wychylenie), prawo = spokojniej.",
        ["Mindestausschlag des Sticks bei Bewegung – überwindet die Totzone des Spiels."] = "Minimalne wychylenie gałki w ruchu – pokonuje martwą strefę gry.",
        ["Mitte = linear. Rechts = feiner um die Mitte (präzises Zielen), links = schneller."] = "Środek = liniowo. Prawo = dokładniej wokół środka (precyzyjne celowanie), lewo = szybciej.",
        ["So weit lässt sich ein analoger Trigger drücken, bevor er wirkt."] = "Jak głęboko można wcisnąć spust analogowy, zanim zadziała.",
        ["Ab hier gilt der Trigger als ganz gedrückt (100 = erst am Anschlag)."] = "Od tego miejsca spust liczy się jako wciśnięty do końca (100 = dopiero na oporze).",

        // ---------- Infobereich ----------
        ["ViGEmBus-Treiber fehlt"] = "Brak sterownika ViGEmBus",
        ["ViGEmBus herunterladen …"] = "Pobierz ViGEmBus …",
        ["Verbinde …"] = "Łączenie …",
        ["Kein Controller – SYNC-Taste am Controller kurz drücken"] = "Brak kontrolera – naciśnij krótko przycisk SYNC na kontrolerze",
        ["Ausgabe als"] = "Wyjście jako",
        ["Xbox-360-Controller (empfohlen)"] = "Kontroler Xbox 360 (zalecany)",
        ["DualShock 4 (mit Gyro für Steam/Emulatoren)"] = "DualShock 4 (z żyroskopem dla Steam/emulatorów)",
        ["Tastenbelegung"] = "Przypisanie przycisków",
        ["Xbox-Belegung (untere Taste = A)"] = "Układ Xbox (dolny przycisk = A)",
        ["Nintendo-Belegung (A bleibt A)"] = "Układ Nintendo (A pozostaje A)",
        ["Automatisch (nach Spiel/Programm)"] = "Automatycznie (wg gry/programu)",
        ["Mit Windows starten"] = "Uruchamiaj z Windows",
        ["Einstellungen …"] = "Ustawienia …",
        ["Kurzanleitung"] = "Skrócona instrukcja",
        ["Protokoll öffnen"] = "Otwórz dziennik",
        ["Beenden"] = "Zakończ",
        ["SKZ Connect: warte auf Controller (SYNC drücken)"] = "SKZ Connect: oczekiwanie na kontroler (naciśnij SYNC)",
        ["SKZ Connect: ViGEmBus fehlt"] = "SKZ Connect: brak ViGEmBus",
        ["Neue Version verfügbar"] = "Dostępna nowa wersja",
        ["Einstellungen fehlerhaft"] = "Uszkodzone ustawienia",
        ["settings.json konnte nicht gelesen werden – es gelten die Standardwerte. Die beschädigte Datei wird als „settings.json.unlesbar-…“ aufbewahrt (Klicken öffnet den Ordner)."] =
            "Nie można odczytać settings.json – obowiązują wartości domyślne. Uszkodzony plik zostaje zachowany jako „settings.json.unlesbar-…” (kliknij, aby otworzyć folder).",
        ["Einstellungen wiederhergestellt"] = "Przywrócono ustawienia",
        ["Die Einstellungen waren beschädigt und wurden aus der letzten Sicherung wiederhergestellt. Die zuletzt geänderten Werte fehlen womöglich (Klicken öffnet den Ordner)."] =
            "Ustawienia były uszkodzone i zostały przywrócone z ostatniej kopii zapasowej. Może brakować ostatnich zmian (kliknij, aby otworzyć folder).",
        ["Ohne ViGEmBus kann kein virtueller Controller erzeugt werden. Bitte das Setup erneut ausführen oder ViGEmBus installieren (Rechtsklick auf das Symbol → ViGEmBus herunterladen)."] =
            "Bez ViGEmBus nie można utworzyć wirtualnego kontrolera. Uruchom ponownie instalator lub zainstaluj ViGEmBus (kliknij ikonę prawym przyciskiem → Pobierz ViGEmBus).",

        // ---------- Dialoge ----------
        ["Tastatur-Taste festlegen"] = "Ustaw klawisz klawiatury",
        ["Übernehmen"] = "Zastosuj",
        ["Esc schließt das Fenster ohne Änderung."] = "Esc zamyka okno bez zmian.",
        ["Abbrechen"] = "Anuluj",
        ["Ja"] = "Tak",
        ["Nein"] = "Nie",
        ["Turbo / Dauerfeuer"] = "Turbo / ogień ciągły",
        ["Tastatur-Taste aufnehmen …"] = "Zapisz klawisz klawiatury …",
        ["Makro (Tastenfolge)"] = "Makro (sekwencja przycisków)",
        ["Ungültig – bitte Schreibweise prüfen (siehe oben)."] = "Nieprawidłowe – sprawdź składnię (patrz wyżej).",
        ["Neues Profil"] = "Nowy profil",
        ["Name des Profils (z. B. der Spielname):"] = "Nazwa profilu (np. nazwa gry):",
        ["Profil umbenennen"] = "Zmień nazwę profilu",
        ["Neuer Name:"] = "Nowa nazwa:",
        ["Ein Profil mit diesem Namen gibt es schon."] = "Profil o tej nazwie już istnieje.",
        ["Die Datei enthält kein gültiges Controller-Profil."] = "Plik nie zawiera prawidłowego profilu kontrolera.",
        ["Alle Einstellungen und Tastenbelegungen auf Standard zurücksetzen?"] = "Zresetować wszystkie ustawienia i przypisania przycisków?",
        ["Suche …"] = "Szukanie …",
        ["Kein Bluetooth-Adapter gefunden."] = "Nie znaleziono adaptera Bluetooth.",
        ["IR-Kamera (Joy-Con R)"] = "Kamera IR (Joy-Con P)",
        ["Auflösung:"] = "Rozdzielczość:",
        ["40 × 30 (schnell)"] = "40 × 30 (szybka)",
        ["320 × 240 (langsam)"] = "320 × 240 (wolna)",
        ["Kamera startet …"] = "Uruchamianie kamery …",
        ["läuft – Joy-Con auf eine Lichtquelle oder die Hand richten"] = "działa – skieruj Joy-Con na źródło światła lub dłoń",
        ["Kamera startet nicht (Details im Protokoll)"] = "Kamera nie uruchamia się (szczegóły w dzienniku)",
        ["Ring-Con"] = "Ring-Con",
        ["Kein Ring-Con gefunden. Den rechten Joy-Con (Switch 1) fest in den Ring-Con schieben und erneut versuchen."] =
            "Nie znaleziono Ring-Con. Wsuń mocno prawy Joy-Con (Switch 1) do Ring-Con i spróbuj ponownie.",
        ["Kein amiibo erkannt. Bitte das amiibo flach an den NFC-Leser halten (Joy-Con: auf den rechten Stick, Pro Controller: auf das NFC-Logo) und erneut versuchen."] =
            "Nie wykryto amiibo. Przyłóż amiibo płasko do czytnika NFC (Joy-Con: na prawą gałkę; Pro Controller: na logo NFC) i spróbuj ponownie.",
        ["NFC-Leser wird eingeschaltet …"] = "Włączanie czytnika NFC …",
        ["amiibo an den Leser halten (rechter Stick des Joy-Con bzw. NFC-Logo des Pro Controllers) …"] =
            "Przyłóż amiibo do czytnika (prawa gałka Joy-Con lub logo NFC Pro Controllera) …",
        ["amiibo speichern"] = "Zapisz amiibo",
        ["Doppelte Controller verhindern"] = "Zapobiegaj podwójnym kontrolerom",
        ["Dafür wird das kostenlose Programm HidHide gebraucht (von den Machern von ViGEmBus).\n\nJetzt die Download-Seite öffnen? Nach der Installation hier erneut klicken."] =
            "Potrzebny jest bezpłatny program HidHide (od twórców ViGEmBus).\n\nOtworzyć teraz stronę pobierania? Po instalacji kliknij tu ponownie.",
        ["HidHide konnte nicht eingerichtet werden (abgebrochen oder fehlgeschlagen). Details im Protokoll."] =
            "Nie udało się skonfigurować HidHide (anulowano lub niepowodzenie). Szczegóły w dzienniku.",
        ["Der Controller hat sich bewegt oder keine Bewegungsdaten geliefert.\nBitte flach auf den Tisch legen, nicht berühren und erneut versuchen."] =
            "Kontroler się poruszył lub nie wysłał danych ruchu.\nPołóż go płasko na stole, nie dotykaj i spróbuj ponownie.",
        ["Spiel oder Programm wählen"] = "Wybierz grę lub program",
        ["Profil exportieren"] = "Eksportuj profil",
        ["Profil importieren"] = "Importuj profil",
        // ---------- Kurzanleitung (WelcomeForm, je Absatz ein Schlüssel) ----------
        ["SKZ Connect – Willkommen"] = "SKZ Connect – Witamy",
        ["So werden Controller verbunden:"] = "Jak połączyć kontrolery:",
        ["Switch 2 (Pro Controller, Joy-Con 2, GameCube):\n" +
         "   Kurz die kleine SYNC-Taste drücken – nach ein paar Sekunden vibriert der Controller.\n" +
         "   Danach reicht ein Tastendruck zum Verbinden. Pro Controller und GameCube gehen auch per USB-Kabel.\n" +
         "   Wichtig: NICHT über „Bluetooth → Gerät hinzufügen“ koppeln – das stört die Verbindung."] =
            "Switch 2 (Pro Controller, Joy-Con 2, GameCube):\n" +
            "   Naciśnij krótko mały przycisk SYNC – po kilku sekundach kontroler zawibruje.\n" +
            "   Potem do połączenia wystarczy jedno naciśnięcie. Pro Controller i GameCube działają też przez kabel USB.\n" +
            "   Ważne: NIE paruj przez „Bluetooth → Dodaj urządzenie” – to zakłóca połączenie.",
        ["Switch 1 (Pro Controller, Joy-Con, NES/SNES/N64/Mega Drive), Wii-Fernbedienung, Wii U Pro Controller:\n" +
         "   SYNC-Taste drücken, dann auf die Meldung „Neuer Controller gefunden“ klicken (kein Umweg über die Windows-Einstellungen).\n" +
         "   Danach verbindet er sich per Tastendruck. Gezielt suchen: Rechtsklick auf das Symbol → „Controller koppeln …“."] =
            "Switch 1 (Pro Controller, Joy-Con, NES/SNES/N64/Mega Drive), pilot Wii, Wii U Pro Controller:\n" +
            "   Naciśnij przycisk SYNC, a potem kliknij powiadomienie „Znaleziono nowy kontroler” (bez przechodzenia przez ustawienia Windows).\n" +
            "   Potem łączy się jednym naciśnięciem. Wyszukiwanie ręczne: kliknij ikonę prawym przyciskiem → „Sparuj kontroler …”.",
        ["PlayStation (DualShock 4, DualSense) und Xbox:\n" +
         "   Per USB-Kabel anschließen oder über Bluetooth koppeln: Rechtsklick auf das Symbol → „Controller koppeln …“."] =
            "PlayStation (DualShock 4, DualSense) i Xbox:\n" +
            "   Podłącz kablem USB lub sparuj przez Bluetooth: kliknij ikonę prawym przyciskiem → „Sparuj kontroler …”.",
        ["Der virtuelle Controller ließ sich nicht anlegen. Spiele sehen den Controller noch nicht – SKZ Connect versucht es weiter."] =
            "Nie udało się utworzyć wirtualnego kontrolera. Gry jeszcze go nie widzą – SKZ Connect próbuje dalej.",
        ["Tasten drücken – sie erscheinen oben in der Anzeige."] = "Naciskaj przyciski – pojawią się powyżej.",
        ["Ob Spiele das Original oder einen virtuellen Controller sehen, zeigt und ändert die Seite „Was sehen Spiele?“.\n" +
         "Das Programm läuft unten rechts im Infobereich – ein Klick öffnet die Übersicht."] =
            "Strona „Co widzą gry?” pokazuje i zmienia, czy gry widzą oryginalny, czy wirtualny kontroler.\n" +
            "Program działa w zasobniku w prawym dolnym rogu – kliknięcie otwiera przegląd.",
        ["Verstanden"] = "Rozumiem",
        ["Einstellungen öffnen"] = "Otwórz ustawienia",
        ["Willkommen"] = "Witamy",

        // ---------- Neues Hauptfenster (Navigation, Seiten, Zeilen) ----------
        ["Allgemein"] = "Ogólne",
        ["Sticks & Vibration"] = "Gałki i wibracje",
        ["Gyro & Maus"] = "Żyroskop i mysz",
        ["Joy-Con, Wii & PlayStation"] = "Joy-Con, Wii i PlayStation",
        ["Ein"] = "Wł.",
        ["Aus"] = "Wył.",
        ["Verbundene Controller mit Live-Anzeige. Über „Einstellungen“ an einem Controller passt du genau diesen an."] =
            "Połączone kontrolery z podglądem na żywo. Przez „Ustawienia” przy kontrolerze dostosujesz dokładnie ten.",
        ["Jede Taste kann ein Gamepad-Knopf, eine Tastaturtaste, ein Mausklick, Turbo oder ein Makro sein. " +
         "Tipp: Drückst du eine Taste am Controller, wird ihre Zeile hervorgehoben."] =
            "Każdy przycisk może być przyciskiem gamepada, klawiszem, kliknięciem myszy, turbo lub makrem. " +
            "Wskazówka: naciśnij przycisk na kontrolerze, aby podświetlić jego wiersz.",
        ["Profil"] = "Profil",
        ["Neu"] = "Nowy",
        ["Umbenennen, löschen, exportieren, importieren"] = "Zmień nazwę, usuń, eksportuj, importuj",
        ["Ein eigenes Profil gilt automatisch, solange eines seiner Programme im Vordergrund ist – sonst „Standard“."] =
            "Własny profil obowiązuje automatycznie, gdy jeden z jego programów jest na pierwszym planie – inaczej „Domyślny”.",
        ["Aktiv bei Programm"] = "Aktywny przy programie",
        ["Programmdateien, bei denen dieses Profil gilt (mit Komma trennen)."] = "Pliki programów, przy których obowiązuje ten profil (oddziel przecinkami).",
        ["Standard gilt für alle Programme"] = "Domyślny obowiązuje dla wszystkich programów",
        ["Wählen …"] = "Wybierz …",
        ["Bearbeiten"] = "Edytuj",
        ["Jeder Controller hat seine eigene Belegung."] = "Każdy kontroler ma własne przypisanie.",
        ["Ebene"] = "Warstwa",
        ["Normal"] = "Normalna",
        ["Shift-Ebene"] = "Warstwa Shift",
        ["Die Shift-Ebene gilt, solange eine Taste mit „Shift-Ebene“ gehalten wird."] = "Warstwa Shift obowiązuje, dopóki przycisk ustawiony na „warstwę Shift” jest wciśnięty.",
        ["Tasten"] = "Przyciski",
        ["Standardwerte für alle Controller. Eigene Werte für einzelne Controller stellst du unten oder in der Übersicht ein."] =
            "Wartości domyślne dla wszystkich kontrolerów. Własne wartości dla poszczególnych kontrolerów ustawisz poniżej lub w przeglądzie.",
        ["Sticks"] = "Gałki",
        ["Totzone"] = "Martwa strefa",
        ["So weit lässt sich ein Stick bewegen, bevor er wirkt (gegen Abdriften)."] = "Jak daleko gałka może się poruszyć, zanim zareaguje (przeciw dryfowi).",
        ["Kennlinie"] = "Charakterystyka",
        ["„linear“ = gleichmäßig. Höher = feiner um die Mitte (präzises Zielen), niedriger = schneller."] =
            "„liniowa” = równomierna. Wyższa = dokładniejsza wokół środka (precyzyjne celowanie), niższa = szybsza.",
        ["Analoge Trigger"] = "Spusty analogowe",
        ["So weit lässt sich ein Trigger drücken, bevor er wirkt."] = "Jak głęboko można wcisnąć spust, zanim zareaguje.",
        ["Voll gedrückt ab"] = "Wciśnięty do końca od",
        ["Ab hier gilt der Trigger als ganz gedrückt (100 % = erst am Anschlag)."] = "Od tego miejsca spust liczy się jako wciśnięty do końca (100 % = dopiero na oporze).",
        ["Spiele dürfen den Controller vibrieren lassen."] = "Gry mogą wibrować kontrolerem.",
        ["Stärke"] = "Siła",
        ["Turbo-Geschwindigkeit"] = "Prędkość turbo",
        ["Wie oft pro Sekunde Tasten mit „Turbo“ auslösen."] = "Ile razy na sekundę uruchamiają się przyciski „turbo”.",
        ["Eigene Werte je Controller"] = "Własne wartości na kontroler",
        ["Werte nur für diesen Controller – ohne eigenen Wert gilt der allgemeine."] = "Wartości tylko dla tego kontrolera – bez własnej wartości obowiązuje ogólna.",
        ["Bewegungssteuerung: Zielen per Gyro und den Controller als Maus nutzen."] = "Sterowanie ruchem: celowanie żyroskopem i używanie kontrolera jako myszy.",
        ["Gyro als rechter Stick"] = "Żyroskop jako prawa gałka",
        ["Modus"] = "Tryb",
        ["Zum Zielen in Spielen ohne eigene Gyro-Steuerung. „Gyro-Stick“ kann auch einer Taste zugewiesen werden."] =
            "Do celowania w grach bez własnego sterowania żyroskopem. „Gałka żyroskopowa” może być też przypisana do przycisku.",
        ["Aus (nur per Taste „Gyro-Stick“)"] = "Wyłączony (tylko przyciskiem „gałka żyroskopowa”)",
        ["Immer"] = "Zawsze",
        ["Beim Zielen (solange ZL / LT gedrückt)"] = "Przy celowaniu (dopóki ZL / LT jest wciśnięty)",
        ["Empfindlichkeit"] = "Czułość",
        ["Drehgeschwindigkeit für vollen Stick-Ausschlag – kleiner = empfindlicher."] = "Prędkość obrotu dla pełnego wychylenia gałki – niższa = czułeś.",
        ["Mindestausschlag"] = "Minimalne wychylenie",
        ["Überwindet die Stick-Totzone des Spiels bei kleinen Bewegungen."] = "Pokonuje martwą strefę gałki gry przy małych ruchach.",
        ["Hoch/runter umkehren"] = "Odwróć góra/dół",
        ["Links/rechts umkehren"] = "Odwróć lewo/prawo",
        ["Gyro-Maus"] = "Mysz żyroskopowa",
        ["Geschwindigkeit"] = "Prędkość",
        ["Mauszeiger per Bewegung – über eine Taste mit „Gyro-Maus“ (Tastenbelegung)."] = "Kursor myszy przez ruch – przez przycisk „mysz żyroskopowa” (przypisanie przycisków).",
        ["Mausrichtung (Gyro-Maus und Joy-Con-Maus)"] = "Kierunek myszy (mysz żyroskopowa i mysz Joy-Con)",
        ["Gyro-Funktionen einer Taste zuweisen"] = "Przypisz funkcje żyroskopu do przycisku",
        ["Gyro-Maus oder Gyro-Stick ein/aus bzw. solange gehalten"] = "Mysz żyroskopowa lub gałka żyroskopowa wł./wył. albo dopóki wciśnięte",
        ["Joy-Con als Paar oder einzeln, Joy-Con 2 als Maus, Wii-Controller und PlayStation-Touchpad."] = "Joy-Con w parze lub pojedynczo, Joy-Con 2 jako mysz, kontrolery Wii i panel dotykowy PlayStation.",
        ["Zu einem Controller zusammenfassen"] = "Połącz w jeden kontroler",
        ["Ein linker und ein rechter Joy-Con werden automatisch ein Paar."] = "Lewy i prawy Joy-Con automatycznie tworzą parę.",
        ["Gyro beim Paar vom"] = "Żyroskop pary z",
        ["Rechter Joy-Con (wie Switch)"] = "Prawy Joy-Con (jak na Switch)",
        ["Linker Joy-Con"] = "Lewy Joy-Con",
        ["Paar lösen oder verbinden"] = "Rozdziel lub połącz parę",
        ["Einen Joy-Con quer halten und SL oder SR drücken löst ihn aus dem Paar. L am linken und R am rechten Joy-Con gleichzeitig drücken verbindet sie wieder. Die Wahl wird je Joy-Con gemerkt."] =
            "Trzymaj Joy-Con poziomo i naciśnij SL lub SR, aby odłączyć go od pary. Jednoczesne naciśnięcie L na lewym i R na prawym łączy je z powrotem. Wybór jest zapamiętywany dla każdego Joy-Con.",
        ["Joy-Con 2 als Maus"] = "Joy-Con 2 jako mysz",
        ["Als Maus, wenn er auf dem Tisch liegt"] = "Jako mysz, gdy leży na stole",
        ["Joy-Con 2 auf die Seite legen und wie eine Maus schieben."] = "Połóż Joy-Con 2 na boku i przesuwaj jak mysz.",
        ["Mausgeschwindigkeit"] = "Prędkość myszy",
        ["Tasten im Mausmodus"] = "Przyciski w trybie myszy",
        ["R/L = Linksklick, ZR/ZL = Rechtsklick, Stick drücken = Mittelklick, Stick hoch/runter = Scrollen."] =
            "R/L = lewy przycisk, ZR/ZL = prawy przycisk, wciśnięcie gałki = środkowy przycisk, gałka góra/dół = przewijanie.",
        ["Zeiger steuert die Maus"] = "Wskaźnik steruje myszą",
        ["Wii-Fernbedienung auf die Sensorleiste richten, um den Mauszeiger zu bewegen."] = "Skieruj pilota Wii na pasek sensorów, aby poruszać kursorem.",
        ["Touchpad steuert die Maus"] = "Panel dotykowy steruje myszą",
        ["Ein Finger bewegt den Zeiger, zwei Finger scrollen, Klick = Linksklick, Klick mit zwei Fingern = Rechtsklick. Das Touchpad geht dann nicht ans Spiel."] = "Jeden palec porusza kursorem, dwa palce przewijają, kliknięcie = lewy przycisk, kliknięcie dwoma palcami = prawy przycisk. Panel dotykowy nie jest wtedy przekazywany do gry.",
        ["C (Pads für Switch 2)"] = "C (pady do Switch 2)",
        ["Wie Spiele die Controller sehen, Verbindung, Darstellung und Programm."] = "Jak gry widzą kontrolery, połączenie, wygląd i program.",
        ["Ausgabe"] = "Wyjście",
        ["Controller erscheint als"] = "Kontroler pojawia się jako",
        ["Xbox 360 läuft mit fast allen Spielen. DualShock 4 bietet Bewegungssteuerung (Steam, Emulatoren)."] =
            "Xbox 360 działa z niemal wszystkimi grami. DualShock 4 oferuje sterowanie ruchem (Steam, emulatory).",
        ["Xbox 360 läuft mit fast allen Spielen und Steam. DualShock 4 bietet zusätzlich Bewegungssteuerung (Steam, Emulatoren). Gilt für alle Controller ohne eigene Einstellung (Karte → Einstellungen → Tasten)."] =
            "Xbox 360 działa z niemal wszystkimi grami i Steam. DualShock 4 dodaje sterowanie ruchem (Steam, emulatory). Dotyczy wszystkich kontrolerów bez własnego ustawienia (karta → Ustawienia → Przyciski).",
        ["Original-Controller verstecken"] = "Ukryj oryginalne kontrolery",
        ["Controller verbinden"] = "Połącz kontrolery",
        ["SYNC-Taste am Controller drücken – SKZ Connect findet und koppelt ihn selbst. Danach reicht künftig ein Tastendruck."] =
            "Naciśnij przycisk SYNC na kontrolerze – SKZ Connect znajdzie go i sparuje sam. Potem wystarczy jedno naciśnięcie.",
        ["So kommt der Controller in den Kopplungsmodus"] = "Jak włączyć tryb parowania kontrolera",
        ["Switch 2: Pro Controller, Joy-Con 2, GameCube"] = "Switch 2: Pro Controller, Joy-Con 2, GameCube",
        ["Kurz die kleine SYNC-Taste drücken."] = "Naciśnij krótko mały przycisk SYNC.",
        ["Switch 1: Joy-Con, Pro Controller, NES/SNES/N64/Mega Drive"] = "Switch 1: Joy-Con, Pro Controller, NES/SNES/N64/Mega Drive",
        ["SYNC-Taste drücken, bis die Lichter laufen."] = "Naciśnij przycisk SYNC, aż światełka zaczną biec.",
        ["Batteriefach öffnen und die rote SYNC-Taste drücken."] = "Otwórz schowek na baterie i naciśnij czerwony przycisk SYNC.",
        ["Die SYNC-Taste auf der Unterseite drücken."] = "Naciśnij przycisk SYNC na spodzie.",
        ["PlayStation: DualShock 4, DualSense"] = "PlayStation: DualShock 4, DualSense",
        ["PS + Teilen bzw. Create halten, bis die Lichtleiste schnell blinkt."] =
            "Przytrzymaj PS + Share/Create, aż pasek świetlny zacznie szybko migać.",
        ["Xbox über Bluetooth: One S, Series X|S, Elite"] = "Xbox przez Bluetooth: One S, Series X|S, Elite",
        ["Kopplungstaste oben halten, bis die Xbox-Taste blinkt."] = "Przytrzymaj górny przycisk parowania, aż przycisk Xbox zacznie migać.",
        ["Status"] = "Stan",
        ["Suche läuft …"] = "Szukanie …",
        ["Suche läuft – jetzt SYNC drücken …"] = "Trwa szukanie – naciśnij teraz SYNC …",
        ["Weitere Controller? Einfach SYNC drücken."] = "Kolejne kontrolery? Po prostu naciśnij SYNC.",
        ["Wartet auf einen Controller im Kopplungsmodus."] = "Oczekiwanie na kontroler w trybie parowania.",
        ["Suche beendet"] = "Szukanie zakończone",
        ["Die Controller stehen in der Übersicht und verbinden sich künftig per Tastendruck."] =
            "Kontrolery są w przeglądzie i będą się łączyć jednym naciśnięciem.",
        ["Kein Controller im Kopplungsmodus gefunden. SYNC-Taste drücken und „Erneut suchen“ klicken."] =
            "Nie znaleziono kontrolera w trybie parowania. Naciśnij SYNC i kliknij „Szukaj ponownie”.",
        ["Verbunden"] = "Połączono",
        ["Erneut suchen"] = "Szukaj ponownie",
        ["Fertig"] = "Gotowe",
        ["Im Spiel"] = "W grze",
        ["Dreht …"] = "Obrót …",
        ["Testdrehung (360°)"] = "Obrót testowy (360°)",
        ["Testdrehung"] = "Obrót testowy",
        ["aus"] = "wył.",
        ["Gyro-Beschleunigung"] = "Przyspieszenie żyroskopu",
        ["Bei schneller Drehung"] = "Przy szybkim obrocie",
        ["Langsame Bewegungen bleiben fein, schnelle drehen weiter (wie JoyShockMapper). Voll ab 120 °/s, unter 20 °/s normal. Gilt für Gyro-Stick und Gyro-Maus."] =
            "Wolne ruchy pozostają precyzyjne, szybkie obracają dalej (jak JoyShockMapper). Pełne od 120 °/s, normalne poniżej 20 °/s. Dotyczy gałki i myszy żyroskopowej.",
        ["Flick-Stick (Spiele mit Maussteuerung)"] = "Flick stick (gry ze sterowaniem myszą)",
        ["Flick-Stick"] = "Flick stick",
        ["Rechten Stick in eine Richtung schieben = Kamera dreht sofort dorthin; am Rand drehen = Kamera dreht mit. Zielen dann per Gyro. Der rechte Stick geht nicht mehr ans Spiel."] =
            "Pchnięcie prawej gałki w kierunku = kamera natychmiast tam się obraca; obracanie przy krawędzi = kamera podąża. Potem celuje się żyroskopem. Prawa gałka nie trafia już do gry.",
        ["Mausbewegung je Umdrehung"] = "Ruch myszy na obrót",
        ["Je Spiel einmal einstellen: „Testdrehung“ klicken, ins Spiel wechseln – nach 3 s dreht die Kamera einmal. Genau eine volle Drehung = richtig."] =
            "Do ustawienia raz na grę: kliknij „Obrót testowy”, przejdź do gry – po 3 s kamera obróci się raz. Dokładnie jeden pełny obrót = poprawnie.",
        ["Flick-Dauer"] = "Czas flicka",
        ["So lange dauert die Drehung beim Flick (0 = sofort)."] = "Jak długo trwa obrót flicka (0 = natychmiast).",
        ["Gyro-Maus oder Gyro-Stick ein/aus bzw. solange gehalten, „Gyro anhalten“ (Ratchet: Controller zurückführen, ohne dass sich das Ziel bewegt)"] =
            "Mysz żyroskopowa lub gałka żyroskopowa wł./wył. albo dopóki wciśnięte, „wstrzymaj żyroskop” (ratchet: cofnij kontroler bez poruszania celownikiem)",
        ["✋  Gyro anhalten (solange gehalten, „Ratchet“)"] = "✋  Wstrzymaj żyroskop (dopóki wciśnięte, „ratchet”)",
        ["Spieler-LED und Lichtleiste vom Spiel"] = "LED gracza i pasek świetlny z gry",
        ["Die Spieler-LEDs zeigen den Xbox-Platz, den Windows vergibt. Bei DualShock 4 steuert die Lichtleiste des Spiels die HOME-LED (Switch 1 Pro Controller, rechter Joy-Con)."] =
            "Diody LED gracza pokazują miejsce Xbox przydzielone przez Windows. W DualShock 4 pasek świetlny gry steruje diodą HOME (Pro Controller Switch 1, prawy Joy-Con).",
        ["HidHide installieren …"] = "Zainstaluj HidHide …",
        ["Empfohlen: Steam und viele Spiele kennen Switch-1-, NSO- und USB-Controller selbst und sähen sie sonst doppelt. Läuft nach der Installation ohne Rückfrage (sonst fragt Windows nach Adminrechten)."] =
            "Zalecane: Steam i wiele gier samo rozpoznaje kontrolery Switch 1, NSO i USB i widziałoby je podwójnie. Po instalacji działa bez pytań (inaczej Windows prosi o uprawnienia administratora).",
        ["Steam und viele Spiele sehen Switch-1-, NSO- und USB-Controller sonst doppelt. Dafür wird das kostenlose HidHide gebraucht (bei der SKZ-Connect-Installation dabei, hier nachträglich)."] =
            "W przeciwnym razie Steam i wiele gier widzi kontrolery Switch 1, NSO i USB podwójnie. Potrzebny jest bezpłatny HidHide (dołączony do instalacji SKZ Connect, do zainstalowania tutaj).",
        ["Erscheint als"] = "Pojawia się jako",
        ["Wie allgemein"] = "Jak w Ogólne",
        ["Nur für diesen Controller. Xbox 360 läuft überall; DualShock 4 bringt zusätzlich Gyro nach Steam und in Emulatoren. „Wie allgemein“ folgt der Seite „Allgemein“."] =
            "Tylko dla tego kontrolera. Xbox 360 działa wszędzie; DualShock 4 dodaje żyroskop w Steam i emulatorach. „Jak w Ogólne” podąża za stroną „Ogólne”.",
        ["Der echte Xbox-Controller – Spiele sehen ihn von Windows aus direkt. Belegungen hier wirken auf Sonderaktionen (Tastatur, Makros), nicht auf den Controller selbst – außer mit „Belegung bei Xbox-Controllern im Spiel“ (Einstellungen → Allgemein)."] =
            "Prawdziwy kontroler Xbox – gry widzą go już bezpośrednio z Windows. Przypisania tutaj działają na akcje specjalne (klawiatura, makra), nie na sam kontroler – chyba że włączono „Przypisanie kontrolerów Xbox w grze” (Ustawienia → Ogólne).",
        ["Belegung bei Xbox-Controllern im Spiel"] = "Przypisanie kontrolerów Xbox w grze",
        ["Tastenbelegung, Profile und Turbo wirken auch im Spiel. Spiele sehen dafür nur noch den virtuellen Controller – ohne laufendes SKZ Connect also keinen. Braucht HidHide und „Original-Controller verstecken“. Höchstens zwei Xbox-Controller gleichzeitig, ohne Vibration in den Triggern."] =
            "Przypisanie przycisków, profile i turbo działają także w grze. Gry widzą wtedy tylko kontroler wirtualny – czyli żadnego, gdy SKZ Connect nie działa. Wymaga HidHide i „Ukryj oryginalne kontrolery”. Najwyżej dwa kontrolery Xbox jednocześnie, bez wibracji w spustach.",
        ["Weitere Gamepads verwenden"] = "Używaj innych gamepadów",
        ["Controller von 8BitDo, Google (Stadia), Logitech und vielen anderen, die sich nicht als Xbox-, PlayStation- oder Nintendo-Controller melden."] =
            "Kontrolery 8BitDo, Google (Stadia), Logitech i wielu innych, które nie zgłaszają się jako kontroler Xbox, PlayStation ani Nintendo.",
        ["Untere Taste"] = "Dolny przycisk",
        ["Rechte Taste"] = "Prawy przycisk",
        ["Linke Taste"] = "Lewy przycisk",
        ["Obere Taste"] = "Górny przycisk",
        ["Die Belegung wirkt bei diesem Xbox-Controller nicht im Spiel: Windows hat nur vier Xbox-Plätze, oder der Controller lässt sich nicht eindeutig zuordnen."] =
            "Przypisanie nie działa w grze dla tego kontrolera Xbox: Windows ma tylko cztery miejsca Xbox albo kontrolera nie da się jednoznacznie rozpoznać.",
        ["Xbox-Controller nicht versteckt (Abfrage abgebrochen) – die Belegung wirkt nicht im Spiel."] =
            "Kontroler Xbox nie ukryty (anulowano pytanie) – przypisanie nie działa w grze.",
        ["Xbox-Controller nicht versteckt (Fehler, Details im Protokoll) – die Belegung wirkt nicht im Spiel."] =
            "Kontroler Xbox nie ukryty (błąd, szczegóły w dzienniku) – przypisanie nie działa w grze.",
        ["Steam und manche Spiele sehen diesen Controller sonst doppelt. Abhilfe: HidHide installieren (Seite „Allgemein“ → „Original-Controller verstecken“)."] =
            "W przeciwnym razie Steam i niektóre gry widzą ten kontroler podwójnie. Rozwiązanie: zainstaluj HidHide (strona „Ogólne” → „Ukryj oryginalne kontrolery”).",
        ["Original-Controller vor Spielen versteckt. Steam bitte einmal neu starten – danach sieht es nur noch den virtuellen Controller."] =
            "Oryginalne kontrolery ukryte przed grami. Uruchom Steam raz ponownie – wtedy widzi już tylko wirtualny kontroler.",
        ["Original-Controller vor Spielen versteckt – Steam und Spiele sehen nur noch den virtuellen Controller."] =
            "Oryginalne kontrolery ukryte przed grami – Steam i gry widzą już tylko wirtualny kontroler.",
        ["Original-Controller nicht versteckt (Abfrage abgebrochen). Nachholen: Controller → Einstellungen → Extras → „Doppelt angezeigt?“."] =
            "Oryginalne kontrolery nie ukryte (przerwano zapytanie). Później: kontroler → Ustawienia → Dodatki → „Wyświetlany podwójnie?”.",
        ["Original-Controller nicht versteckt (Fehler, Details im Protokoll). Nachholen: Controller → Einstellungen → Extras → „Doppelt angezeigt?“."] =
            "Oryginalne kontrolery nie ukryte (błąd, szczegóły w dzienniku). Później: kontroler → Ustawienia → Dodatki → „Wyświetlany podwójnie?”.",
        ["Eine ältere SKZ-Connect-Version hat das eigene virtuelle DualShock 4 vor Spielen versteckt. Freigeben hat nicht geklappt – bitte im HidHide Configuration Client den Haken beim virtuellen DualShock 4 entfernen."] =
            "Starsza wersja SKZ Connect ukryła przed grami własnego wirtualnego DualShock 4. Nie udało się go ponownie udostępnić – odznacz wirtualnego DualShock 4 w HidHide Configuration Client.",
        ["Tastenanordnung A/B/X/Y"] = "Układ przycisków A/B/X/Y",
        ["Xbox: nach Position (untere Taste = A). Nintendo: nach Beschriftung (A bleibt A)."] = "Xbox: wg pozycji (dolny przycisk = A). Nintendo: wg oznaczenia (A pozostaje A).",
        ["Verbinden"] = "Połączenie",
        ["Per Tastendruck verbinden"] = "Łącz jednym naciśnięciem",
        ["Gekoppelte Controller verbinden sich ohne SYNC-Taste."] = "Sparowane kontrolery łączą się bez przycisku SYNC.",
        ["Ohne Eingabe trennen nach"] = "Rozłącz bez czynności po",
        ["Spart Akku, wenn ein Controller liegen bleibt."] = "Oszczędza baterię, gdy kontroler leży bezczynnie.",
        ["SKZ Connect startet unsichtbar im Infobereich."] = "SKZ Connect uruchamia się dyskretnie w zasobniku.",
        ["Darstellung und Sprache"] = "Wygląd i język",
        ["Farbmodus"] = "Tryb koloru",
        ["Mica-Effekt"] = "Efekt Mica",
        ["Durchscheinende Titelleiste (ab Windows 11)."] = "Półprzezroczysty pasek tytułu (od Windows 11).",
        ["Erweitert"] = "Zaawansowane",
        ["Gyro für Emulatoren (DSU)"] = "Żyroskop dla emulatorów (DSU)",
        ["Cemuhook-Server auf Port 26760 – wirkt nach einem Neustart von SKZ Connect."] = "Serwer Cemuhook na porcie 26760 – aktywny po restarcie SKZ Connect.",
        ["Nach Updates suchen"] = "Szukaj aktualizacji",
        ["Beim Start auf GitHub nach einer neuen Version suchen."] = "Szukaj nowej wersji na GitHub przy starcie.",
        ["Tastenbelegungen und Werte zurücksetzen. Gekoppelte Controller bleiben erhalten."] = "Resetuj przypisania przycisków i wartości. Sparowane kontrolery pozostają.",
        ["Zurücksetzen"] = "Resetuj",

        // ---------- Controller-Karte ----------
        ["Einstellungen"] = "Ustawienia",
        ["Tastenbelegung und Einstellungen nur für diesen Controller"] = "Przypisanie przycisków i ustawienia tylko dla tego kontrolera",
        ["Feineinstellung"] = "Regulacja precyzyjna",
        ["Details"] = "Szczegóły",
        ["Gyro"] = "Żyroskop",
        ["Extras"] = "Dodatki",
        ["Belegung für alle Spiele (Standard) oder ein eigenes Profil."] = "Przypisanie dla wszystkich gier (domyślne) lub własny profil.",
        ["Profile"] = "Profile",
        ["Profile anlegen, umbenennen, exportieren …"] = "Twórz, zmieniaj nazwę, eksportuj profile …",
        ["Drück eine Taste am Controller – ihre Zeile leuchtet auf. ⌨ weist eine Tastaturtaste zu, ↺ setzt zurück."] =
            "Naciśnij przycisk na kontrolerze – jego wiersz się podświetli. ⌨ przypisuje klawisz, ↺ resetuje.",
        ["Tastatur-Taste zuweisen: klicken und die gewünschte Taste oder Kombination drücken."] = "Przypisz klawisz: kliknij i naciśnij żądany klawisz lub skrót.",
        ["Zurück auf die Standardbelegung"] = "Wróć do przypisania domyślnego",
        ["Ohne eigenen Wert gilt der allgemeine Wert der Seite „Sticks & Vibration“."] = "Bez własnej wartości obowiązuje ogólna ze strony „Gałki i wibracje”.",
        ["Stick-Totzone"] = "Martwa strefa gałki",
        ["Stick-Kennlinie"] = "Charakterystyka gałki",
        ["Trigger-Totzone"] = "Martwa strefa spustu",
        ["Trigger voll gedrückt ab"] = "Spust wciśnięty do końca od",
        ["Vibrationsstärke"] = "Siła wibracji",
        ["Gyro-Maus-Geschwindigkeit"] = "Prędkość myszy żyroskopowej",
        ["Eigenen Wert entfernen – es gilt wieder der allgemeine Wert"] = "Usuń własną wartość – znów obowiązuje ogólna",
        ["Kalibrieren"] = "Kalibruj",
        ["Controller ruhig auf den Tisch legen und klicken: misst den Nullpunkt neu (gegen Abdriften)."] =
            "Połóż kontroler nieruchomo na stole i kliknij: ponownie mierzy punkt zerowy (przeciw dryfowi).",
        ["Gyro als rechter Stick und Mausrichtung"] = "Żyroskop jako prawa gałka i kierunek myszy",
        ["Gilt für alle Controller"] = "Dotyczy wszystkich kontrolerów",
        ["Paar"] = "Para",
        ["Joy-Con quer halten und SL oder SR drücken löst das Paar, L + R gleichzeitig verbindet es."] =
            "Trzymaj Joy-Con poziomo i naciśnij SL lub SR, aby rozdzielić parę; L + R jednocześnie łączy ją.",
        ["Haltung"] = "Orientacja",
        ["Quer"] = "Poziomo",
        ["Hochkant"] = "Pionowo",
        ["Quer wie an der Switch oder hochkant – hochkant gilt die Belegung von „Joy-Con-Paar“."] =
            "Poziomo jak na Switch lub pionowo – pionowo obowiązuje przypisanie „pary Joy-Con”.",
        ["Mausmodus, Geschwindigkeit und Tasten"] = "Tryb myszy, prędkość i przyciski",
        ["Lesen …"] = "Odczytaj …",
        ["Einschalten"] = "Włącz",
        ["Ausschalten"] = "Wyłącz",
        ["Wird gesucht …"] = "Szukanie …",
        ["Öffnen"] = "Otwórz",
        ["Verstecken"] = "Ukryj",
        ["amiibo an den NFC-Leser halten und als Datei (.bin) speichern – z. B. für Emulatoren."] =
            "Przyłóż amiibo do czytnika NFC i zapisz jako plik (.bin) – np. dla emulatorów.",
        ["Zusammendrücken = rechter Trigger, auseinanderziehen = linker Trigger. Beim Einschalten nicht berühren."] =
            "Ściśnięcie = prawy spust, rozciągnięcie = lewy spust. Nie dotykaj przy włączaniu.",
        ["Live-Bild der Infrarotkamera im rechten Joy-Con."] = "Obraz na żywo z kamery podczerwieni prawego Joy-Con.",
        ["Wieder sichtbar machen"] =
            "Pokaż ponownie",
        ["Original-Controller versteckt"] =
            "Oryginalny kontroler ukryty",
        ["Andere Programme sehen nur den virtuellen Controller. Wieder sichtbar gemacht, bleibt der Original-Controller auch beim nächsten Verbinden sichtbar."] =
            "Inne programy widzą tylko kontroler wirtualny. Po ponownym pokazaniu oryginalny kontroler pozostanie widoczny także przy następnym połączeniu.",
        ["Der Original-Controller bleibt versteckt (abgebrochen oder Fehler, Details im Protokoll)."] =
            "Oryginalny kontroler pozostaje ukryty (anulowano lub błąd, szczegóły w dzienniku).",
        ["Original"] =
            "Oryginał",
        ["lang"] =
            "długo",
        ["doppelt"] =
            "podwójnie",
        ["👆  Kurz, lang, doppelt …"] =
            "👆  Krótko, długo, podwójnie…",
        ["Kurz, lang, doppelt"] =
            "Krótko, długo, podwójnie",
        ["Eine Taste, bis zu drei Aktionen. Ist „Doppelt tippen“ belegt, kommt die kurze Aktion einen Moment später, weil auf das zweite Tippen gewartet wird."] =
            "Jeden przycisk, do trzech akcji. Jeśli przypisano „Podwójne naciśnięcie”, krótka akcja następuje chwilę później, bo program czeka na drugie naciśnięcie.",
        ["Kurz drücken"] =
            "Krótkie naciśnięcie",
        ["Lang drücken (ab 0,4 Sekunden)"] =
            "Długie naciśnięcie (od 0,4 sekundy)",
        ["Doppelt tippen"] =
            "Podwójne naciśnięcie",
        ["Wie sonst"] =
            "Jak zwykle",
        ["Was sehen Spiele?"] =
            "Co widzą gry?",
        ["Werte des Profils"] =
            "Wartości profilu",
        ["Spiele sehen"] =
            "Gry widzą",
        ["Nur in eigenen Profilen einstellbar. Gilt, solange eines der Programme läuft, auch wenn du kurz auf den Desktop wechselst."] =
            "Dostępne tylko we własnych profilach. Obowiązuje, dopóki działa jeden z programów, także po krótkim przejściu na pulpit.",
        ["Zum Beispiel nur im Shooter „Beim Zielen“."] =
            "Na przykład „Podczas celowania” tylko w strzelance.",
        ["Gyro-Stick-Empfindlichkeit"] =
            "Czułość gałki żyroskopowej",
        ["Unterstützte Controller im Original lassen"] =
            "Pozostaw obsługiwane kontrolery w oryginale",
        ["Neu: Controller, die Steam selbst kennt, können im Original bleiben. Klicken öffnet die Seite „Was sehen Spiele?“."] =
            "Nowość: kontrolery, które Steam sam obsługuje, mogą pozostać oryginalne. Kliknij, aby otworzyć stronę „Co widzą gry?”.",
        ["Dieses Programm erzeugt ebenfalls virtuelle Controller. Neben SKZ Connect erscheinen Controller dann doppelt. Am besten nur eines von beiden laufen lassen."] =
            "Ten program także tworzy wirtualne kontrolery. Razem z SKZ Connect kontrolery pojawiają się podwójnie. Najlepiej używać tylko jednego z nich.",
        ["Automatisch: Was Steam selbst kennt (Switch-1-Controller, DualShock 4, DualSense und viele andere), bleibt im Original. Switch-2- und Wii-Controller, eigene Belegungen und Werte bekommen den virtuellen Controller. Spiele ohne Steam sehen Originale oft nicht: Dafür „Virtueller Controller“ wählen oder ein Profil mit eigener Ausgabe anlegen."] =
            "Automatycznie: to, co Steam sam obsługuje (kontrolery Switch 1, DualShock 4, DualSense i wiele innych), pozostaje oryginalne. Kontrolery Switch 2 i Wii oraz własne przypisania i wartości korzystają z wirtualnego kontrolera. Gry bez Steama często nie widzą oryginałów: wybierz wtedy „Wirtualny kontroler” albo utwórz profil z własnym wyjściem.",
        ["Automatisch"] =
            "Automatycznie",
        ["Virtueller Controller"] =
            "Wirtualny kontroler",
        ["Beheben"] =
            "Napraw",
        ["Welche Controller Spiele und Steam gerade finden und welche sich von selbst verbinden."] =
            "Które kontrolery widzą teraz gry i Steam i które łączą się same.",
        ["Original oder virtuell"] =
            "Oryginał czy wirtualny",
        ["Kein Controller sichtbar"] =
            "Brak widocznych kontrolerów",
        ["Das sehen Spiele gerade"] =
            "Co teraz widzą gry",
        ["Automatisch verbinden"] =
            "Łącz automatycznie",
        ["Welche Controller sich von selbst verbinden"] =
            "Które kontrolery łączą się same",
        ["Gilt beim Start von Windows und SKZ Connect und bei jedem Tastendruck. Ausgeschaltete Controller warten auf „Jetzt verbinden“. Switch-2-Controller verbinden sich auch mit der SYNC-Taste."] =
            "Obowiązuje przy starcie Windows i SKZ Connect oraz przy każdym naciśnięciu przycisku. Wyłączone tutaj kontrolery czekają na „Połącz teraz”. Kontrolery Switch 2 łączą się też przyciskiem SYNC.",
        ["Jetzt verbinden"] =
            "Połącz teraz",
        ["Kein ähnliches Programm läuft"] =
            "Żaden podobny program nie działa",
        ["DS4Windows, BetterJoy, reWASD und andere machen aus demselben Controller ebenfalls einen virtuellen. Dann erscheint er doppelt."] =
            "DS4Windows, BetterJoy, reWASD i inne też tworzą z tego samego kontrolera wirtualny. Wtedy pojawia się podwójnie.",
        ["Ähnliche Programme"] =
            "Podobne programy",
        ["Vor ähnlichen Programmen warnen"] =
            "Ostrzegaj przed podobnymi programami",
        ["Meldung, sobald eines davon neben SKZ Connect läuft."] =
            "Powiadomienie, gdy jeden z nich działa obok SKZ Connect.",
        ["Virtueller DualShock 4 von SKZ Connect."] =
            "Wirtualny DualShock 4 z SKZ Connect.",
        ["Virtueller Xbox-360-Controller von SKZ Connect."] =
            "Wirtualny kontroler Xbox 360 z SKZ Connect.",
        ["Windows und Steam kennen diesen Controller nicht."] =
            "Windows i Steam nie znają tego kontrolera.",
        ["Am Kabel kennt ihn nur Steam, und das nicht überall."] =
            "Po kablu zna go tylko Steam, i to nie wszędzie.",
        ["Steam ist nicht installiert, viele Spiele sähen das Original nicht."] =
            "Steam nie jest zainstalowany, wiele gier nie widziałoby oryginału.",
        ["Eigene Belegung und Werte wirken nur so."] =
            "Własne przypisania i wartości działają tylko w ten sposób.",
        ["Original-Controller. SKZ Connect verwaltet ihn nur."] =
            "Oryginalny kontroler. SKZ Connect tylko nim zarządza.",
        ["Doppelt: das Original zusätzlich zum virtuellen Controller."] =
            "Podwójnie: oryginał obok wirtualnego kontrolera.",
        ["Virtueller Controller eines anderen Programms."] =
            "Wirtualny kontroler innego programu.",
        ["Wird von SKZ Connect nicht verwaltet."] =
            "Nie jest zarządzany przez SKZ Connect.",
        ["Ein Controller erscheint doppelt"] =
            "Jeden kontroler pojawia się podwójnie",
        ["Mehrere Controller erscheinen doppelt"] =
            "Kilka kontrolerów pojawia się podwójnie",
        ["Kein Controller erscheint doppelt"] =
            "Żaden kontroler nie pojawia się podwójnie",
        ["Jetzt am Controller eine Taste drücken (eine Minute lang)"] =
            "Naciśnij teraz przycisk na kontrolerze (w ciągu minuty)",
        ["Verbindet sich von selbst"] =
            "Łączy się sam",
        ["Wartet auf „Jetzt verbinden“"] =
            "Czeka na „Połącz teraz”",
        ["Spiele sehen jetzt den Original-Controller."] =
            "Gry widzą teraz oryginalny kontroler.",
        ["Spiele sehen jetzt den virtuellen Controller."] =
            "Gry widzą teraz wirtualny kontroler.",
        ["Spiele sehen jetzt den virtuellen Controller, damit eigene Belegung und Werte wirken."] =
            "Gry widzą teraz wirtualny kontroler, aby działały własne przypisania i wartości.",
        ["Original-Controller nicht versteckt (Fehler, Details im Protokoll). Nachholen: Seite „Was sehen Spiele?“ → „Beheben“."] =
            "Oryginalny kontroler nie został ukryty (błąd, szczegóły w dzienniku). Później: strona „Co widzą gry?” → „Napraw”.",
        ["Doppelt angezeigt?"] = "Wyświetlany podwójnie?",
        ["Versteckt den Original-Controller vor Steam und Spielen (HidHide) – sie sehen dann nur den virtuellen Controller."] =
            "Ukrywa oryginalny kontroler przed Steam i grami (HidHide) – widzą wtedy tylko wirtualny kontroler.",
        ["bereit (auf den Tisch legen)"] = "gotowy (połóż na stole)",
        ["amiibo-Abbild (*.bin)|*.bin"] = "Obraz amiibo (*.bin)|*.bin",
        ["Controller-Profil (*.ncprofile.json)|*.ncprofile.json|JSON (*.json)|*.json"] = "Profil kontrolera (*.ncprofile.json)|*.ncprofile.json|JSON (*.json)|*.json",
        ["Programme (*.exe)|*.exe"] = "Programy (*.exe)|*.exe",
        ["Kein Controller verbunden\n\n" +
         "Switch-2-Controller: kurz die SYNC-Taste drücken – danach reicht ein beliebiger Tastendruck.\n" +
         "Switch-1-, NSO- und Wii-Controller: SYNC-Taste drücken, dann auf die Meldung klicken.\n" +
         "Oder hier gezielt suchen und koppeln:"] =
            "Brak połączonego kontrolera\n\n" +
            "Kontrolery Switch 2: naciśnij krótko przycisk SYNC – potem wystarczy dowolne naciśnięcie.\n" +
            "Kontrolery Switch 1, NSO i Wii: naciśnij przycisk SYNC, a potem kliknij powiadomienie.\n" +
            "Albo wyszukaj i sparuj bezpośrednio tutaj:",
        ["Controller suchen …"] = "Szukaj kontrolerów …",
        ["Kein Controller verbunden"] = "Brak połączonego kontrolera",
        ["Controller von Switch 1, NSO, Wii, PlayStation und Xbox über Bluetooth suchen und koppeln."] =
            "Wyszukaj i sparuj przez Bluetooth kontrolery Switch 1, NSO, Wii, PlayStation i Xbox.",
        ["Controller im Hintergrund suchen"] = "Szukaj kontrolerów w tle",
        ["Nach SYNC koppelt SKZ Connect bekannte Controller von selbst. Neue meldet es nur – ein Klick " +
         "auf die Meldung öffnet das Koppeln. Gesucht wird nur, solange niemand spielt."] =
            "Po naciśnięciu SYNC SKZ Connect sam paruje znane kontrolery. Nowe tylko zgłasza – kliknięcie komunikatu otwiera parowanie. Szukanie odbywa się tylko, gdy nikt nie gra.",
        ["Neuer Controller gefunden"] = "Znaleziono nowy kontroler",
        ["Ein neuer Controller ist im Kopplungsmodus. Zum Koppeln hier klicken."] = "Nowy kontroler jest w trybie parowania. Kliknij tutaj, aby go sparować.",
        ["Original-Controller bleiben versteckt (abgebrochen oder Fehler, Details im Protokoll). Zum Freigeben " +
         "„Original-Controller verstecken“ ein- und wieder ausschalten."] =
            "Oryginalne kontrolery pozostają ukryte (przerwano lub błąd, szczegóły w dzienniku). Aby je odkryć, włącz i ponownie wyłącz „Ukryj oryginalne kontrolery”.",
        ["Gezielt suchen"] = "Wyszukiwanie ukierunkowane",
        ["Sucht eine Minute lang nach Controllern im Kopplungsmodus."] = "Szuka kontrolerów w trybie parowania przez minutę.",
        ["Controller koppeln …"] = "Sparuj kontroler …",
        ["Controller koppeln"] = "Sparuj kontroler",
        ["Linken Joy-Con umbenennen …"] = "Zmień nazwę lewego Joy-Con …",
        ["Rechten Joy-Con umbenennen …"] = "Zmień nazwę prawego Joy-Con …",
        ["Controller umbenennen"] = "Zmień nazwę kontrolera",
        ["Spielerplatz"] = "Miejsce gracza",
        ["SKZ Connect aktualisieren"] = "Aktualizuj SKZ Connect",
        ["HidHide aktualisieren"] = "Aktualizuj HidHide",
        ["HidHide-Update verfügbar"] = "Dostępna aktualizacja HidHide",
        ["HidHide aktuell halten"] = "Utrzymuj HidHide aktualny",
        ["Beim Start nach einer neuen HidHide-Version suchen. Installiert wird nur nach Rückfrage (geprüfter Download vom Hersteller, Neustart nötig)."] =
            "Szukaj nowej wersji HidHide przy starcie. Instalacja tylko po potwierdzeniu (zweryfikowane pobieranie od producenta, wymagany restart).",
        ["Lizenzen Dritter"] = "Licencje stron trzecich",
        ["Open-Source-Software und übernommener Code in SKZ Connect – mit Lizenzen und Copyright-Vermerken."] =
            "Oprogramowanie open source i przejęty kod w SKZ Connect – z licencjami i informacjami o prawach autorskich.",
        ["Der Download hat nicht geklappt oder die Datei war fehlerhaft. Die Release-Seite im Browser öffnen?"] =
            "Pobieranie nie powiodło się lub plik był wadliwy. Otworzyć stronę wydania w przeglądarce?",
        ["Alle Controller trennen"] = "Rozłącz wszystkie kontrolery",
        ["Sticks kalibrieren"] = "Kalibruj gałki",
        ["Kalibrieren …"] = "Kalibruj …",
        ["Gegen Drift oder zu kleinen Ausschlag: Mitte und Rand neu messen. Wird nur in SKZ Connect gespeichert, der Controller bleibt unverändert."] =
            "Przeciw dryfowi lub zbyt małemu zakresowi: zmierz ponownie środek i krawędź. Zapisane tylko w SKZ Connect, kontroler pozostaje bez zmian.",
        ["Linker Stick"] = "Lewa gałka",
        ["Rechter Stick"] = "Prawa gałka",
        ["Stick"] = "Gałka",
        ["L-Stick"] = "Gałka L",
        ["R-Stick"] = "Gałka R",
        ["Stick (linker Joy-Con)"] = "Gałka (lewy Joy-Con)",
        ["Stick (rechter Joy-Con)"] = "Gałka (prawy Joy-Con)",
        ["Neu messen"] = "Zmierz ponownie",
        ["Werkswerte"] = "Wartości fabryczne",
        ["Der Punkt zeigt, wo der Stick gerade steht. Steht er losgelassen nicht in der Mitte oder erreicht er den Kreis nicht, auf „Neu messen“ klicken."] =
            "Kropka pokazuje, gdzie jest gałka. Jeśli po puszczeniu nie jest na środku lub nie sięga okręgu, kliknij „Zmierz ponownie”.",
        ["Gilt gerade: eigene Kalibrierung."] = "Obecnie używana: własna kalibracja.",
        ["Gilt gerade: Werkswerte des Controllers."] = "Obecnie używane: wartości fabryczne kontrolera.",
        ["1/2 – Stick loslassen und den Controller ruhig halten …"] = "1/2 – puść gałkę i trzymaj kontroler nieruchomo …",
        ["2/2 – Stick bis zum Anschlag drücken und langsam ein- bis zweimal im Kreis drehen."] =
            "2/2 – wciśnij gałkę do oporu i powoli obróć ją w kółko raz lub dwa razy.",
        ["Fertig. „Übernehmen“ speichert die neue Kalibrierung für diesen Controller."] = "Gotowe. „Zastosuj” zapisuje nową kalibrację dla tego kontrolera.",
        ["Der Stick hat den Rand nicht erreicht. Bitte bis zum Anschlag drücken und erneut messen."] =
            "Gałka nie osiągnęła krawędzi. Wciśnij ją do oporu i zmierz ponownie.",
        ["Übernommen ✓ – gilt ab sofort."] = "Zastosowano ✓ – aktywne od razu.",
        ["Werkswerte des Controllers gelten wieder."] = "Znów obowiązują wartości fabryczne kontrolera.",
        ["Gyro einrichten"] = "Skonfiguruj żyroskop",
        ["Einrichten …"] = "Skonfiguruj …",
        ["Zielen per Bewegung einrichten"] = "Skonfiguruj celowanie ruchem",
        ["Schritt für Schritt: Nullpunkt, wann der Gyro zielt, Empfindlichkeit – mit Vorschau."] =
            "Krok po kroku: punkt zerowy, kiedy żyroskop celuje, czułość – z podglądem.",
        ["1  Nullpunkt"] = "1  Punkt zerowy",
        ["Controller flach auf den Tisch legen, nicht berühren – verhindert, dass das Ziel von selbst wandert."] =
            "Połóż kontroler płasko na stole, nie dotykaj – zapobiega samoczynnemu dryfowi celownika.",
        ["Nullpunkt messen"] = "Zmierz punkt zerowy",
        ["Der Controller hat sich bewegt – bitte flach hinlegen und erneut versuchen."] = "Kontroler się poruszył – połóż go płasko i spróbuj ponownie.",
        ["Nullpunkt gemessen ✓"] = "Punkt zerowy zmierzony ✓",
        ["2  Wann zielt der Gyro?"] = "2  Kiedy żyroskop celuje?",
        ["Nur per Taste"] = "Tylko przyciskiem",
        ["Beim Zielen (ZL/LT)"] = "Przy celowaniu (ZL/LT)",
        ["„Beim Zielen“: nur solange ZL (linker Trigger) gehalten wird – wie in vielen Shootern."] =
            "„Przy celowaniu”: tylko dopóki ZL (lewy spust) jest wciśnięty – jak w wielu strzelankach.",
        ["3  Empfindlichkeit"] = "3  Czułość",
        ["Voller Ausschlag ab"] = "Pełne wychylenie od",
        ["Kleinerer Wert bei „Voller Ausschlag ab“ = empfindlicher. „Mindestausschlag“ überwindet die Totzone des Spiels."] =
            "Niższa wartość przy „Pełne wychylenie od” = czułeś. „Minimalne wychylenie” pokonuje martwą strefę gry.",
        ["Mitte"] = "Środek",
        ["Vorschau: Fadenkreuz folgt dem Controller (unabhängig von Schritt 2)."] = "Podgląd: celownik podąża za kontrolerem (niezależnie od kroku 2).",
        ["Keine Bewegungsdaten"] = "Brak danych ruchu",
        ["Controller gekoppelt"] = "Kontroler sparowany",
        ["Joy-Con, Pro Controller, NES/SNES/N64/Mega Drive: SYNC-Taste drücken, bis die Lichter laufen.\n" +
         "Wii-Fernbedienung: Batteriefach öffnen und die rote SYNC-Taste drücken.\n" +
         "Wii U Pro Controller: die SYNC-Taste auf der Unterseite drücken.\n" +
         "Danach verbindet sich der Controller künftig per Tastendruck."] =
            "Joy-Con, Pro Controller, NES/SNES/N64/Mega Drive: naciśnij przycisk SYNC, aż światełka zaczną biec.\n" +
            "Pilot Wii: otwórz schowek na baterie i naciśnij czerwony przycisk SYNC.\n" +
            "Wii U Pro Controller: naciśnij przycisk SYNC na spodzie.\n" +
            "Potem kontroler łączy się jednym naciśnięciem.",
        ["Suche … SYNC-Taste drücken (Xbox: Kopplungstaste oben halten, PlayStation: PS + Teilen/Create halten)."] =
            "Szukanie … naciśnij przycisk SYNC (Xbox: przytrzymaj górny przycisk parowania; PlayStation: przytrzymaj PS + Share/Create).",
        ["Kein Controller im Kopplungsmodus gefunden. SYNC-Taste drücken und erneut versuchen."] =
            "Nie znaleziono kontrolera w trybie parowania. Naciśnij SYNC i spróbuj ponownie.",
        ["Darstellung:"] = "Wygląd:",
        ["Dunkel"] = "Ciemny",
        ["Hell"] = "Jasny",
        ["Wie Windows"] = "Jak Windows",
        ["Mica-Effekt in der Titelleiste (ab Windows 11)"] = "Efekt Mica na pasku tytułu (od Windows 11)",

        // ---------- Fehlerfälle und Hinweise ----------
        ["Bluetooth ist ausgeschaltet."] = "Bluetooth jest wyłączony.",
        ["Dieser Bluetooth-Adapter unterstützt kein Bluetooth LE."] = "Ten adapter Bluetooth nie obsługuje Bluetooth LE.",
        ["Bluetooth-Suche konnte nicht starten."] = "Nie można rozpocząć wyszukiwania Bluetooth.",
        ["Bluetooth in den Windows-Einstellungen einschalten."] = "Włącz Bluetooth w ustawieniach Windows.",
        ["Controller per USB funktionieren weiterhin."] = "Kontrolery przez USB nadal działają.",
        ["Für Switch-2-Controller wird ein Adapter mit Bluetooth 4.0 oder neuer gebraucht."] = "Kontrolery Switch 2 wymagają adaptera z Bluetooth 4.0 lub nowszym.",
        ["Andere Controller und USB funktionieren weiterhin."] = "Inne kontrolery i USB nadal działają.",
        ["Bluetooth-Adapter (z. B. USB-Stick) einstecken bzw. Bluetooth in Windows aktivieren."] =
            "Podłącz adapter Bluetooth (np. dongle USB) lub włącz Bluetooth w Windows.",
        ["Bluetooth ist bereit – Controller können verbunden werden."] = "Bluetooth gotowy – można łączyć kontrolery.",
        ["Bluetooth-Einstellungen öffnen"] = "Otwórz ustawienia Bluetooth",
        ["ViGEmBus-Treiber fehlt – ohne ihn kann kein virtueller Controller erzeugt werden."] =
            "Brak sterownika ViGEmBus – bez niego nie można utworzyć wirtualnego kontrolera.",
        ["Bitte das Setup erneut ausführen."] = "Uruchom ponownie instalator.",
        ["Das Programm schließen oder in Steam die Nintendo-Unterstützung abschalten."] =
            "Zamknij ten program lub wyłącz obsługę Nintendo w Steam.",
        ["Erst einen anderen trennen."] = "Najpierw rozłącz inny.",
        ["Tipp: Bluetooth-Stick per Verlängerung näher an den Controller, weg von USB-3-Anschlüssen und Funkkopfhörern."] =
            "Wskazówka: przybliż dongle Bluetooth do kontrolera przedłużaczem, z dala od portów USB 3 i słuchawek bezprzewodowych.",
        ["Controller mit dem PC gekoppelt – ab jetzt reicht ein Tastendruck."] = "Kontroler sparowany z komputerem – od teraz wystarczy jedno naciśnięcie.",
        ["Hinweis: Um ihn wieder an der Switch 2 zu nutzen, dort einmal kurz SYNC drücken."] =
            "Uwaga: aby znów używać go na Switch 2, naciśnij raz krótko SYNC na konsoli.",
        ["Dieser Bluetooth-Adapter unterstützt kein Bluetooth LE"] = "Ten adapter Bluetooth nie obsługuje Bluetooth LE",
        ["Erst IR-Kamera bzw. Ring-Con ausschalten (sie nutzen denselben Zusatzprozessor wie der NFC-Leser)."] =
            "Najpierw wyłącz kamerę IR lub Ring-Con (używają tego samego koprocesora co czytnik NFC).",
        ["Erst die IR-Kamera schließen (Ring-Con und IR-Kamera nutzen denselben Zusatzprozessor)."] =
            "Najpierw zamknij kamerę IR (Ring-Con i kamera IR używają tego samego koprocesora).",
        ["Erst den Ring-Con ausschalten (Ring-Con und IR-Kamera nutzen denselben Zusatzprozessor)."] =
            "Najpierw wyłącz Ring-Con (Ring-Con i kamera IR używają tego samego koprocesora).",
        ["amiibo zu früh entfernt"] = "amiibo odsunięte zbyt wcześnie",
        ["MCU startet nicht"] = "koprocesor nie uruchamia się",
        ["NFC-Modus nicht aktiv"] = "tryb NFC nieaktywny",
        ["Kopplung fehlgeschlagen – Details im Protokoll."] = "Parowanie nie powiodło się – szczegóły w dzienniku.",

        // ---------- Kopplungsdaten (Switch-SD-Karte, anderer PC) ----------
        ["Kopplungsdaten"] = "Dane parowania",
        ["Kopplungen übernehmen oder weitergeben"] = "Przejmij lub udostępnij parowania",
        ["Kopplungsdaten von der Switch übernehmen"] = "Przejmij dane parowania ze Switcha",
        ["Von der Switch-SD-Karte (Bluepick_RCM/hekate) oder von einem anderen PC übernehmen, oder für einen anderen PC exportieren."] =
            "Przejmij z karty SD Switcha (Bluepick_RCM/hekate) lub z innego komputera, albo wyeksportuj dla innego komputera.",
        ["Bei Switch-SD-Karte nachfragen"] = "Pytaj przy włożonej karcie SD Switcha",
        ["Steckt eine SD-Karte der Switch im PC (Kartenleser oder hekate „USB Tools“), bietet SKZ Connect die Übernahme an. Die Karte wird nur gelesen."] =
            "Gdy karta SD Switcha jest w komputerze (czytnik kart lub hekate „USB Tools”), SKZ Connect proponuje przejęcie. Karta jest tylko odczytywana.",
        ["Switch-SD-Karte erkannt"] = "Wykryto kartę SD Switcha",
        ["Kopplungsdaten der Controller gefunden – klicken, um sie anzusehen und zu übernehmen."] =
            "Znaleziono dane parowania kontrolerów – kliknij, aby je zobaczyć i przejąć.",
        ["Klicken, um Kopplungsdaten der Controller zu übernehmen."] = "Kliknij, aby przejąć dane parowania kontrolerów.",
        ["Controller-Kopplungen von der Switch-SD-Karte oder von einem anderen PC übernehmen – oder für einen anderen PC exportieren. Es werden nur Einstellungen von SKZ Connect geändert; Windows und der Bluetooth-Adapter bleiben unverändert."] =
            "Przejmij parowania kontrolerów z karty SD Switcha lub z innego komputera – albo wyeksportuj je dla innego komputera. Zmieniane są tylko ustawienia SKZ Connect; Windows i adapter Bluetooth pozostają bez zmian.",
        ["Spieler-Reihenfolge – Spieler 1 ist für Windows, Steam und Spiele der erste Controller. Mit ‹ › umsortieren."] =
            "Kolejność graczy – gracz 1 jest pierwszym kontrolerem dla Windows, Steam i gier. Zmień kolejność za pomocą ‹ ›.",
        ["Von der Switch-SD-Karte"] = "Z karty SD Switcha",
        ["Mit Bluepick_RCM oder hekate erstellte Kopplungsdaten (switchroot/joycon_mac.ini)"] =
            "Dane parowania utworzone przez Bluepick_RCM lub hekate (switchroot/joycon_mac.ini)",
        ["Einlesen …"] = "Wczytaj …",
        ["Von einem anderen PC"] = "Z innego komputera",
        ["Mit SKZ Connect exportierte Datei (*.skzpair)"] = "Plik wyeksportowany przez SKZ Connect (*.skzpair)",
        ["Datei öffnen …"] = "Otwórz plik …",
        ["Inhalt"] = "Zawartość",
        ["Weitergeben und sichern"] = "Udostępnij i zabezpiecz",
        ["Für einen anderen PC exportieren"] = "Eksportuj dla innego komputera",
        ["Bekannte Controller und Einstellungen je Controller, optional mit Passwort"] =
            "Znane kontrolery i ustawienia na kontroler, opcjonalnie z hasłem",
        ["Sicherung wiederherstellen"] = "Przywróć kopię zapasową",
        ["Vor jedem „Übernehmen“ wird automatisch eine Sicherung angelegt"] = "Przed każdym „Zastosuj” automatycznie tworzona jest kopia zapasowa",
        ["Wiederherstellen …"] = "Przywróć …",
        ["Bluetooth-Adapter dieses PCs"] = "Adapter Bluetooth tego komputera",
        ["wird ermittelt …"] = "wykrywanie …",
        ["nicht gefunden"] = "nie znaleziono",
        ["Quelle wählen: Switch-SD-Karte (mit Bluepick_RCM oder hekate erstellte Kopplungsdaten) oder eine Datei von einem anderen PC."] =
            "Wybierz źródło: karta SD Switcha (dane parowania utworzone przez Bluepick_RCM lub hekate) albo plik z innego komputera.",
        ["Keine Switch-SD-Karte gefunden. SD-Karte in den Kartenleser stecken oder die Switch per hekate („USB Tools“ → „SD Card“) als Laufwerk verbinden.\n\nOrdner selbst auswählen?"] =
            "Nie znaleziono karty SD Switcha. Włóż kartę SD do czytnika lub podłącz Switcha jako dysk przez hekate („USB Tools” → „SD Card”).\n\nWybrać folder ręcznie?",
        ["Stammordner der Switch-SD-Karte wählen"] = "Wybierz folder główny karty SD Switcha",
        ["Switch-SD-Karte:"] = "Karta SD Switcha:",
        ["Auf der Karte liegen keine Kopplungsdaten (switchroot/joycon_mac.ini)."] = "Karta nie zawiera danych parowania (switchroot/joycon_mac.ini).",
        ["So erstellst du sie: Joy-Con an die Switch stecken, Bluepick_RCM starten und „Dump Joy-Con BT pairing → SD“ (oder FULL AUTO) wählen. Alternativ in hekate: Nyx → Konsole → „Dump Joy-Con BT“."] =
            "Aby je utworzyć: podłącz Joy-Con do Switcha, uruchom Bluepick_RCM i wybierz „Dump Joy-Con BT pairing → SD” (lub FULL AUTO). Alternatywnie w hekate: Nyx → Console → „Dump Joy-Con BT”.",
        ["Gefunden wurde eine Bluepick-Sicherung des Bluetooth-Speichers (8000000000000050.bin). Sie ist ein Switch-Speicherabbild und kann hier nicht ausgewertet werden."] =
            "Znaleziono kopię zapasową Bluepick pamięci Bluetooth (8000000000000050.bin). To obraz pamięci Switcha i nie może zostać tutaj odczytany.",
        ["Bluetooth-Adresse der Switch:"] = "Adres Bluetooth Switcha:",
        ["Gefundene Controller:"] = "Znalezione kontrolery:",
        ["mit der Switch gekoppelt"] = "sparowany ze Switchem",
        ["zuletzt mit einem anderen Gerät gekoppelt (nicht der Switch)"] = "ostatnio sparowany z innym urządzeniem (nie ze Switchem)",
        ["Joy-Con (L)"] = "Joy-Con (L)",
        ["Joy-Con (R)"] = "Joy-Con (P)",
        ["HORI-Controller (links)"] = "Kontroler HORI (lewy)",
        ["HORI-Controller (rechts)"] = "Kontroler HORI (prawy)",
        ["Hinweis: Pro Controller stehen nur im Bluetooth-Speicher der Switch (8000000000000050.bin); dieses Speicherabbild kann SKZ Connect nicht auswerten."] =
            "Uwaga: Pro Controllery widnieją tylko w pamięci Bluetooth Switcha (8000000000000050.bin); SKZ Connect nie może odczytać tego obrazu pamięci.",
        ["Was diese Daten können – und was nicht:"] = "Co te dane umożliwiają – a czego nie:",
        ["Die Daten zeigen, welche Controller mit deiner Switch gekoppelt sind und an welche Bluetooth-Adresse sie gebunden sind."] =
            "Dane pokazują, które kontrolery są sparowane z twoim Switchem i z jakim adresem Bluetooth są powiązane.",
        ["Ein Switch-1-Controller verbindet sich auf Tastendruck nur mit dem Gerät, dessen Adresse er gespeichert hat – hier mit der Switch. Der Bluetooth-Adapter des PCs hat eine andere Adresse, deshalb kann Windows diese Kopplung nicht einfach weiterverwenden."] =
            "Kontroler Switch 1 łączy się jednym naciśnięciem tylko z urządzeniem, którego adres zapamiętał – tutaj ze Switchem. Adapter Bluetooth komputera ma inny adres, więc Windows nie może po prostu ponownie użyć tego parowania.",
        ["Die Adresse des PC-Adapters zu ändern, unterstützt SKZ Connect bewusst nicht (herstellerabhängig, riskant und nicht vorgesehen)."] =
            "SKZ Connect celowo nie obsługuje zmiany adresu adaptera komputera (zależy od producenta, ryzykowne i nieprzewidziane).",
        ["Windows bietet keinen offiziellen Weg, fremde Kopplungsschlüssel einzutragen: Sie liegen in einem Teil der Registrierung, auf den nur das System zugreifen darf. SKZ Connect ändert dort nichts."] =
            "Windows nie oferuje oficjalnego sposobu dodawania obcych kluczy parowania: znajdują się w części rejestru zarezerwowanej dla systemu. SKZ Connect niczego tam nie zmienia.",
        ["So klappt der Wechsel am einfachsten: am PC den Controller einmal über „Controller koppeln“ per SYNC-Taste koppeln. Zurück an der Switch die Joy-Con an die Konsole stecken bzw. den Pro Controller per USB-Kabel anschließen – dann sind sie ohne Menü wieder mit der Switch gekoppelt."] =
            "Najprostszy sposób na zmianę: na komputerze sparuj kontroler raz przyciskiem SYNC przez „Sparuj kontroler”. Wracając do Switcha, włóż Joy-Con do konsoli lub podłącz Pro Controllera kablem USB – będą ponownie sparowane bez menu.",
        ["„Übernehmen“ merkt sich diese Controller in SKZ Connect (Liste bekannter Controller, Zuordnung zur Switch). Kopplungsschlüssel werden nicht gespeichert."] =
            "„Zastosuj” zapamiętuje te kontrolery w SKZ Connect (lista znanych kontrolerów, powiązanie ze Switchem). Klucze parowania nie są zapisywane.",
        ["SKZ-Connect-Kopplungsdaten"] = "Dane parowania SKZ Connect",
        ["Kopplungsdaten von einem anderen PC öffnen"] = "Otwórz dane parowania z innego komputera",
        ["Die Datei ist zu groß."] = "Plik jest zbyt duży.",
        ["Keine Kopplungsdaten-Datei."] = "To nie jest plik danych parowania.",
        ["Die Datei stammt von einer neueren SKZ-Connect-Version."] = "Plik pochodzi z nowszej wersji SKZ-Connect.",
        ["Die Datei ist mit einem Passwort geschützt."] = "Plik jest zabezpieczony hasłem.",
        ["Falsches Passwort oder die Datei wurde verändert."] = "Błędne hasło lub plik został zmieniony.",
        ["Die Datei ist beschädigt."] = "Plik jest uszkodzony.",
        ["Datei von:"] = "Plik od:",
        ["Bluetooth-Adapter dort:"] = "Adapter Bluetooth tam:",
        ["Bluetooth-Adapter hier:"] = "Adapter Bluetooth tutaj:",
        ["gekoppelt mit der Switch"] = "sparowany ze Switchem",
        ["gekoppelt mit dem anderen PC"] = "sparowany z innym komputerem",
        ["Weitere Einstellungen je Controller:"] = "Dalsze ustawienia na kontroler:",
        ["Was du erwarten kannst:"] = "Czego się spodziewać:",
        ["Gleiche Adapter-Adresse (z. B. derselbe USB-Bluetooth-Stick umgesteckt): Switch-2-Controller verbinden sich hier auf Tastendruck wie am anderen PC."] =
            "Ten sam adres adaptera (np. ta sama przełożona przejściówka Bluetooth USB): kontrolery Switch 2 łączą się tutaj jednym naciśnięciem jak na drugim komputerze.",
        ["Switch-1-Controller (Pro Controller, Joy-Con) brauchen zusätzlich die Kopplung in Windows. Die kann SKZ Connect nicht übertragen – einmal per SYNC-Taste koppeln."] =
            "Kontrolery Switch 1 (Pro Controller, Joy-Con) potrzebują dodatkowo parowania w Windows. SKZ Connect nie może go przenieść – sparuj raz przyciskiem SYNC.",
        ["Anderer Bluetooth-Adapter: Controller verbinden sich auf Tastendruck nur mit dem Gerät, mit dem sie zuletzt gekoppelt wurden. Hier einmal SYNC drücken – danach verbinden sie sich mit diesem PC (am anderen PC dann wieder per SYNC)."] =
            "Inny adapter Bluetooth: kontrolery łączą się jednym naciśnięciem tylko z urządzeniem, z którym ostatnio były sparowane. Naciśnij raz SYNC tutaj – potem łączą się z tym komputerem (na drugim komputerze znów przez SYNC).",
        ["Tipp: Wer denselben USB-Bluetooth-Stick zwischen den PCs umsteckt, nimmt die Adresse mit – Switch-2-Controller verbinden sich dann an beiden PCs ohne SYNC."] =
            "Wskazówka: kto przekłada ten sam dongle Bluetooth USB między komputerami, zabiera adres ze sobą – kontrolery Switch 2 łączą się wtedy na obu komputerach bez SYNC.",
        ["Übernommen werden die Einstellungen je Controller (Joy-Con einzeln/hochkant, Gyro-Kalibrierung) und die Liste bekannter Controller."] =
            "Przenoszone są ustawienia na kontroler (Joy-Con pojedynczo/pionowo, kalibracja żyroskopu) oraz lista znanych kontrolerów.",
        ["Die Datei enthält Kopplungsschlüssel. Windows bietet keinen offiziellen Weg, sie einzutragen – SKZ Connect übernimmt sie deshalb nicht."] =
            "Plik zawiera klucze parowania. Windows nie oferuje oficjalnego sposobu ich dodania – SKZ Connect ich więc nie przejmuje.",
        ["„Übernehmen“ ergänzt die Controller-Listen und Einstellungen von SKZ Connect (nichts wird gelöscht). Vorher wird eine Sicherung angelegt."] =
            "„Zastosuj” uzupełnia listy kontrolerów i ustawienia SKZ Connect (nic nie jest usuwane). Wcześniej tworzona jest kopia zapasowa.",
        ["Kopplungsdaten in SKZ Connect übernehmen? Vorher wird eine Sicherung der Einstellungen angelegt."] =
            "Przejąć dane parowania do SKZ Connect? Wcześniej zostanie utworzona kopia zapasowa ustawień.",
        ["Nichts zu ändern – diese Daten sind schon übernommen."] = "Nic do zmiany – te dane zostały już przejęte.",
        ["Übernommen. Die Sicherung lässt sich hier über „Sicherung wiederherstellen“ zurückholen."] =
            "Przejęto. Kopię zapasową można przywrócić tutaj przez „Przywróć kopię zapasową”.",
        ["Sicherung der Einstellungen"] = "Kopia zapasowa ustawień",
        ["Die Sicherung ist beschädigt und wurde nicht übernommen."] = "Kopia zapasowa jest uszkodzona i nie została zastosowana.",
        ["Alle Einstellungen durch diese Sicherung ersetzen?"] = "Zastąpić wszystkie ustawienia tą kopią zapasową?",
        ["Sicherung wiederhergestellt."] = "Kopia zapasowa przywrócona.",
        ["Kopplungsdaten für einen anderen PC speichern"] = "Zapisz dane parowania dla innego komputera",
        ["Gespeichert. Die Datei am anderen PC in SKZ Connect unter „Joy-Con, Wii & PlayStation“ → „Kopplungsdaten“ → „Von einem anderen PC“ öffnen."] =
            "Zapisano. Na drugim komputerze otwórz plik w SKZ Connect w „Joy-Con, Wii i PlayStation” → „Dane parowania” → „Z innego komputera”.",
        ["Kopplungsdaten exportieren"] = "Eksportuj dane parowania",
        ["Passwort eingeben"] = "Wprowadź hasło",
        ["Passwort (optional). Ohne Passwort steht der Inhalt lesbar in der Datei. Mit Kopplungsschlüsseln ist ein Passwort Pflicht."] =
            "Hasło (opcjonalne). Bez hasła zawartość jest czytelna w pliku. Przy kluczach parowania hasło jest wymagane.",
        ["Passwort"] = "Hasło",
        ["Passwort wiederholen"] = "Powtórz hasło",
        ["Kopplungsschlüssel der Switch-Controller mitnehmen"] = "Dołącz klucze parowania kontrolerów Switch",
        ["Kopplungsschlüssel mitnehmen (erst Switch-SD-Karte einlesen)"] = "Dołącz klucze parowania (najpierw wczytaj kartę SD Switcha)",
        ["Die Passwörter stimmen nicht überein."] = "Hasła nie są zgodne.",
        ["Mit Schlüsseln: Passwort mit mindestens 8 Zeichen."] = "Z kluczami: hasło co najmniej 8-znakowe.",
        ["Mindestens 8 Zeichen."] = "Co najmniej 8 znaków.",
        ["Ohne Passwort."] = "Bez hasła.",
    };

    /// <summary>Meldungen mit Platzhaltern (Polnisch).</summary>
    private static readonly (Regex Pattern, Func<Match, string> Replace)[] PatternsPl =
    [
        (Re(@"^Allgemeiner Wert \((?<v>.+)\) – Regler verschieben für einen eigenen$"), m => $"Wartość ogólna ({m.Groups["v"]}) – przesuń suwak dla własnej"),
        (Re(@"^Eigener Wert · allgemein: (?<v>.+)$"), m => $"Wartość własna · ogólna: {m.Groups["v"]}"),
        (Re(@"^Spieler (?<n>\d+)  ·  (?<k>.+?)(?<rest>(  ·  .*)?)$"), m => $"Gracz {m.Groups["n"]}  ·  {N(m, "k")}{T(m.Groups["rest"].Value)}"),
        (Re(@"^  ·  Gyro-Maus(?<r>.*)$"), m => "  ·  Mysz żyroskopowa" + T(m.Groups["r"].Value)),
        (Re(@"^  ·  Gyro-Stick$"), _ => "  ·  Gałka żyroskopowa"),
        (Re(@"^Spieler (?<n>\d+) · (?<k>.+?) (?<b>\d+ %.*)?$"), m => $"Gracz {m.Groups["n"]} · {N(m, "k")} {m.Groups["b"]}"),
        (Re(@"^(?<k>.+) verbunden \(Spieler (?<n>\d+)\)$"), m => $"{N(m, "k")} połączony (gracz {m.Groups["n"]})"),
        (Re(@"^Spieler (?<n>\d+) – tauschen mit (?<k>.+)$"), m => $"Gracz {m.Groups["n"]} – zamień z {N(m, "k")}"),
        (Re(@"^Spieler (?<n>\d+) – frei$"), m => $"Gracz {m.Groups["n"]} – wolne"),
        (Re(@"^Spieler (?<n>\d+)$"), m => $"Gracz {m.Groups["n"]}"),
        (Re(@"^Xbox 360 · Platz (?<n>\d+)$"), m => $"Xbox 360 · miejsce {m.Groups["n"]}"),
        (Re(@"^Xbox · Platz (?<n>\d+) · nativ$"), m => $"Xbox · miejsce {m.Groups["n"]} · natywny"),
        (Re(@"^noch (?<n>\d+) s$"), m => $"jeszcze {m.Groups["n"]} s"),
        (Re(@"^Fertig – (?<n>\d+) Controller verbunden$"), m => $"Gotowe – połączono {m.Groups["n"]} kontroler(y/ów)"),
        (Re(@"^✓ (?<k>.+) verbunden – Spieler (?<n>\d+)$"), m => $"✓ {N(m, "k")} połączony – gracz {m.Groups["n"]}"),
        (Re(@"^Spieler (?<n>\d+)  ·  (?<v>.+)$"), m => $"Gracz {m.Groups["n"]}  ·  {m.Groups["v"]}"),
        (Re(@"^Gekoppelt: (?<k>.+) – verbindet gleich …$"), m => $"Sparowano: {m.Groups["k"]} – łączenie …"),
        (Re(@"^Ins Spiel wechseln … (?<n>\d+)$"), m => $"Przejdź do gry … {m.Groups["n"]}"),
        (Re(@"^(?<k>.+) ist jetzt Spieler (?<n>\d+)$"), m => $"{N(m, "k")} jest teraz graczem {m.Groups["n"]}"),
        (Re(@"^Spieler (?<a>\d+) und (?<b>\d+) getauscht$"), m => $"Gracze {m.Groups["a"]} i {m.Groups["b"]} zamienieni"),
        (Re(@"^Name für (?<k>.+) \(leer = Standardname\):$"), m => $"Nazwa dla {N(m, "k")} (puste = nazwa domyślna):"),
        (Re(@"^(?<k>.+) \(Joy-Con-Paar\)$"), m => $"{m.Groups["k"]} (para Joy-Con)"),
        (Re(@"^Mitte (?<x>\d+) / (?<y>\d+) · Abweichung vom Kreis: vorher (?<a>\d+) %, neu (?<b>\d+) %$"),
            m => $"Środek {m.Groups["x"]} / {m.Groups["y"]} · odchylenie od okręgu: wcześniej {m.Groups["a"]} %, teraz {m.Groups["b"]} %"),
        (Re(@"^Joy-Con zusammengefasst \(Spieler (?<n>\d+)\)$"), m => $"Joy-Con połączone (gracz {m.Groups["n"]})"),
        (Re(@"^Joy-Con getrennt – (?<k>.+) ist jetzt Spieler (?<n>\d+)$"), m => $"Joy-Con rozdzielony – {N(m, "k")} jest teraz graczem {m.Groups["n"]}"),
        (Re(@"^Spieler (?<n>\d+): Akku (?<k>.+) fast leer \((?<p>\d+) %\) – bitte aufladen$"),
            m => $"Gracz {m.Groups["n"]}: bateria {N(m, "k")} prawie pusta ({m.Groups["p"]} %) – naładuj"),
        (Re(@"^Spieler (?<n>\d+): nach (?<m>\d+) min ohne Eingabe getrennt$"),
            m => $"Gracz {m.Groups["n"]}: rozłączono po {m.Groups["m"]} min bez czynności"),
        (Re(@"^Profil „(?<p>.+)“ aktiv$"), m => $"Profil „{ProfileName(m.Groups["p"].Value)}” aktywny"),
        (Re(@"^Profil: (?<p>.+)$"), m => $"Profil: {ProfileName(m.Groups["p"].Value)}"),
        (Re(@"^Profil „(?<p>.+)“ löschen\?$"), m => $"Usunąć profil „{m.Groups["p"]}”?"),
        (Re(@"^Profil „(?<p>.+)“ importiert(?<r>.*)$"), m => $"Profil „{m.Groups["p"]}” zaimportowany" + m.Groups["r"].Value.Replace("aktiv bei:", "aktywny przy:")),
        (Re(@"^⬇ Neue Version (?<v>.+) herunterladen …$"), m => $"⬇ Pobierz nową wersję {m.Groups["v"]} …"),
        (Re(@"^Version (?<v>.+) ist erschienen \(installiert: (?<i>.+)\)\. Klicken zum Herunterladen\.$"),
            m => $"Wersja {m.Groups["v"]} jest dostępna (zainstalowana: {m.Groups["i"]}). Kliknij, aby pobrać."),
        (Re(@"^Version (?<v>.+) ist erschienen \(installiert: (?<i>.+)\)\. Klicken zum Installieren\.$"),
            m => $"Wersja {m.Groups["v"]} jest dostępna (zainstalowana: {m.Groups["i"]}). Kliknij, aby zainstalować."),
        (Re(@"^⬇ Auf Version (?<v>.+) aktualisieren …$"), m => $"⬇ Aktualizuj do wersji {m.Groups["v"]} …"),
        (Re(@"^Lade Version (?<v>.+) herunter …$"), m => $"Pobieranie wersji {m.Groups["v"]} …"),
        (Re(@"^HidHide (?<v>.+) ist erschienen \(installiert: (?<i>.+)\)\. Klicken zum Installieren\.$"),
            m => $"HidHide {m.Groups["v"]} jest dostępny (zainstalowany: {m.Groups["i"]}). Kliknij, aby zainstalować."),
        (Re(@"^Lade HidHide (?<v>.+) herunter …$"), m => $"Pobieranie HidHide {m.Groups["v"]} …"),
        (Re(@"^HidHide (?<v>.+) herunterladen und installieren\? Das HidHide-Setup entfernt zuerst die alte Version und verlangt einen Neustart von Windows – bitte seinen Anweisungen folgen\. Windows fragt dabei nach Administratorrechten\. Danach versteckt SKZ Connect die Controller automatisch neu\.$"),
            m => $"Pobrać i zainstalować HidHide {m.Groups["v"]}? Instalator HidHide najpierw usuwa starą wersję i wymaga ponownego uruchomienia Windows – postępuj zgodnie z jego instrukcjami. Windows poprosi o uprawnienia administratora. Potem SKZ Connect automatycznie ponownie ukryje kontrolery."),
        (Re(@"^Version (?<v>.+) herunterladen und installieren\? SKZ Connect wird dafür kurz beendet und danach wieder gestartet\.(?<a> Windows fragt dabei nach Administratorrechten\.)?$"),
            m => $"Pobrać i zainstalować wersję {m.Groups["v"]}? SKZ Connect zostanie na chwilę zamknięty, a potem uruchomi się ponownie." +
                 (m.Groups["a"].Success ? " Windows poprosi o uprawnienia administratora." : "")),
        (Re(@"^(?<t>.+) · (?<r>\d+) Berichte/s$"), m => $"{T(m.Groups["t"].Value)} · {m.Groups["r"]} raportów/s"),
        (Re(@"^(?<p>\d+ %)(?<v>  \(.*\))?  ⚡ lädt$"), m => $"{m.Groups["p"]}{m.Groups["v"]}  ⚡ ładowanie"),
        (Re(@"^Speichern fehlgeschlagen: (?<e>.*)$"), m => $"Zapisywanie nie powiodło się: {m.Groups["e"]}"),
        (Re(@"^Lesen fehlgeschlagen: (?<e>.*)$"), m => $"Odczyt nie powiódł się: {m.Groups["e"]}"),
        (Re(@"^amiibo konnte nicht gelesen werden: (?<e>.*)$"), m => $"Nie można odczytać amiibo: {T(m.Groups["e"].Value)}"),
        (Re(@"^Gekoppelt: (?<k>.+)\nDer Controller erscheint gleich in der Übersicht\.$"),
            m => $"Sparowano: {m.Groups["k"]}\nKontroler za chwilę pojawi się w przeglądzie."),
        (Re(@"^Gekoppelt: (?<k>.+)$"), m => $"Sparowano: {m.Groups["k"]}"),
        (Re(@"^Gefunden: (?<k>.+) – kopple …$"), m => $"Znaleziono: {m.Groups["k"]} – parowanie …"),
        (Re(@"^amiibo erkannt \((?<u>.+)\) – lese …$"), m => $"Wykryto amiibo ({m.Groups["u"]}) – odczyt …"),
        (Re(@"^(?<w>\d+) × (?<h>\d+) · (?<f>[\d.,]+) Bilder/s$"), m => $"{m.Groups["w"]} × {m.Groups["h"]} · {m.Groups["f"]} klatek/s"),
        (Re(@"^(?<n>\d+) Minuten$"), m => $"{m.Groups["n"]} minut"),
        (Re(@"^✓ (?<n>\d+) Schritte, Dauer (?<ms>\d+) ms$"), m => $"✓ {m.Groups["n"]} kroków, razem {m.Groups["ms"]} ms"),
        (Re(@"^Controller-Taste „(?<b>.+)“:\nJetzt die gewünschte Taste oder Tastenkombination drücken\.$"),
            m => $"Przycisk kontrolera „{T(m.Groups["b"].Value)}”:\nNaciśnij teraz żądany klawisz lub skrót."),
        (Re(@"^Solange „(?<b>.+)“ gehalten wird, wird diese Taste schnell wiederholt gedrückt\.\nGeschwindigkeit: Seite „Sticks & Vibration“\.$"),
            m => $"Dopóki „{T(m.Groups["b"].Value)}” jest wciśnięty, ten przycisk powtarza się szybko.\nPrędkość: strona „{T("Sticks & Vibration")}”."),
        (Re(@"^Beim Drücken von „(?<b>.+?)“ wird diese Folge einmal abgespielt\.(?<r>.*)$", RegexOptions.Singleline),
            m => $"Naciśnięcie „{T(m.Groups["b"].Value)}” odtwarza tę sekwencję jeden raz. Kroki oddzielaj przecinkami; w każdym kroku: co jest trzymane " +
                 "i jak długo (ms). Gamepad: A B X Y LB RB LT RT Up Down Left Right LS RS Start Back Guide, kilka naraz przez +. " +
                 "Klawiatura: Key:Ctrl+C. Czekanie: Pause.\nPrzykłady:  „A 80, Pause 60, A 80” (podwójne dotknięcie)  ·  „Down+B 150”  ·  „Key:Ctrl+S 50”"),
        (Re(@"^Ring-Con: (?<e>.*)$"), m => $"Ring-Con: {T(m.Groups["e"].Value)}"),
        (Re(@"^⌨  Taste: (?<k>.+)$"), m => $"⌨  Klawisz: {m.Groups["k"]}"),
        (Re(@"^🔁  Turbo: Taste (?<k>.+)$"), m => $"🔁  Turbo: klawisz {m.Groups["k"]}"),
        (Re(@"^🔁  Turbo: (?<k>.+)$"), m => $"🔁  Turbo: {T(m.Groups["k"].Value)}"),
        (Re(@"^⏯  Makro: (?<k>.+)$"), m => $"⏯  Makro: {m.Groups["k"]}"),
        (Re(@"^Tastatur: (?<k>.+)$"), m => $"Klawiatura: {m.Groups["k"]}"),
        (Re(@"^Gamepad: (?<k>.+)$"), m => $"Gamepad: {m.Groups["k"]}"),
        (Re(@"^(?<k>.+)  \(verbunden\)$"), m => $"{N(m, "k")}  (połączony)"),
        // Tooltip „P1 Pro 2 57 %“: Namen bleiben, wie sie sind.
        (Re(@"^P(?<n>\d+) (?<k>.+)$"), m => m.Value),
        (Re(@"^Bluetooth nicht verfügbar: (?<e>.*)$"), m => $"Bluetooth niedostępny: {m.Groups["e"]}"),
        (Re(@"^SKZ Connect: (?<p>.+)$"), m => $"SKZ Connect: {T(m.Groups["p"].Value)}"),
        (Re(@"^(?<k>.+) per USB ist von einem anderen Programm belegt \(z\. B\. Steam\)\.$"),
            m => $"{N(m, "k")} przez USB jest zajęty przez inny program (np. Steam)."),
        (Re(@"^Schon (?<n>\d+) Controller verbunden – (?<k>.+) wird nicht verwendet\.$"),
            m => $"Już {m.Groups["n"]} kontrolerów połączonych – {N(m, "k")} nie jest używany."),
        (Re(@"^(?<k>.+): schwache Bluetooth-Verbindung \((?<r>\d+) statt 33–60 Berichte/s\)\.$"),
            m => $"{N(m, "k")}: słabe połączenie Bluetooth ({m.Groups["r"]} zamiast 33–60 raportów/s)."),
        (Re(@"^(?<k>.+) getrennt$"), m => $"{N(m, "k")} rozłączony"),
    ];
}
