using System.Text.RegularExpressions;

namespace Switch2Pro.Bridge;

/// <summary>Feste Texte Deutsch → Französisch. Schlüssel bleiben die deutschen Originaltexte.</summary>
internal static partial class Tr
{
    private static readonly Dictionary<string, string> TextsFr = new(StringComparer.Ordinal)
    {
        ["Controllerbilder"] = "Images des manettes",
        ["Nur Tasten"] = "Touches seules",
        // ---------- Kodi (DevCatSKZ Repository) ----------
        ["Kodi"] = "Kodi",
        ["In Kodi einrichten"] = "Installer dans Kodi",
        ["Kodi herunterladen …"] = "Télécharger Kodi …",
        ["Das DevCatSKZ Repository liegt jetzt in Kodi. Starte Kodi (neu) und schalte es ein: Add-ons → Meine Add-ons → Add-on-Repository → DevCatSKZ Repository → Aktivieren."] = "Le DevCatSKZ Repository est maintenant dans Kodi. Démarrez (ou redémarrez) Kodi et activez-le : Extensions → Mes extensions → Dépôt d’extensions → DevCatSKZ Repository → Activer.",
        ["Download fehlgeschlagen – bitte die Internetverbindung prüfen."] = "Échec du téléchargement – vérifiez la connexion Internet.",
        ["Einrichten fehlgeschlagen – der Kodi-Ordner ist nicht beschreibbar. Nutze „Repository herunterladen“."] = "Échec de l’installation – le dossier de Kodi n’est pas accessible en écriture. Utilisez « Télécharger le dépôt ».",
        ["Herunterladen …"] = "Télécharger …",
        ["DevCatSKZ Repository in Kodi einrichten"] = "Installer le DevCatSKZ Repository dans Kodi",
        ["Kodi ist auf diesem PC installiert. Legt das Repository direkt in Kodi ab. Darüber kommen unsere Kodi-Plugins mit automatischen Updates. Danach in Kodi: Add-ons → Meine Add-ons → Add-on-Repository → DevCatSKZ Repository → Aktivieren."] = "Kodi est installé sur ce PC. Place le dépôt directement dans Kodi. Il apporte nos plugins Kodi avec mises à jour automatiques. Ensuite dans Kodi : Extensions → Mes extensions → Dépôts d'extensions → DevCatSKZ Repository → Activer.",
        ["Kodi ist auf diesem PC nicht installiert. Mit Kodi für Windows funktionieren deine Controller auch ohne Plugin – sie erscheinen dort als Xbox-Controller."] = "Kodi n’est pas installé sur ce PC. Avec Kodi pour Windows, vos manettes fonctionnent même sans extension – elles y apparaissent comme des manettes Xbox.",
        ["Repository herunterladen"] = "Télécharger le dépôt",
        ["Speichert repository.devcatskz.zip im Download-Ordner – zum Installieren auf einem anderen Gerät über „Aus ZIP-Datei installieren“."] = "Enregistre repository.devcatskz.zip dans le dossier Téléchargements – pour l’installer sur un autre appareil via « Installer depuis un fichier zip ».",
        ["Kodi-Plugin für LibreELEC"] = "Extension Kodi pour LibreELEC",
        ["Braucht Kodi ein Plugin?"] = "Kodi a-t-il besoin d'un plugin ?",
        ["Nur auf anderen Geräten: Kodi für Windows braucht keins – deine Controller erscheinen dort als Xbox-Controller. Auf Raspberry Pi, LibreELEC und anderen Kodi-Geräten zeigt das Plugin verbundene Controller und Akkustand."] = "Seulement sur d'autres appareils : Kodi pour Windows n'en a pas besoin – vos manettes y apparaissent comme des manettes Xbox. Sur Raspberry Pi, LibreELEC et les autres appareils Kodi, le plugin affiche les manettes connectées et leur niveau de batterie.",
        ["Kodi-Plugin für LibreELEC (installiert)"] = "Plugin Kodi pour LibreELEC (installé)",
        ["Für Raspberry Pi und andere Geräte mit LibreELEC: SKZ Connect als Kodi-Plugin (alle Geräte). Am einfachsten über das DevCatSKZ Repository."] = "Pour Raspberry Pi et les autres appareils sous LibreELEC : SKZ Connect comme extension Kodi (tous les appareils). Le plus simple : via le DevCatSKZ Repository.",
        // ---------- Fenster, Reiter, Abschnitte ----------
        ["Controller"] = "Manettes",
        // ---------- Desktop-Modus, Testseite, Vorlagen, Diagnose ----------
        ["Einblendung beim Verbinden"] = "Notification à la connexion",
        ["Kurze Anzeige am Bildschirmrand mit Spieler, Controller und Akkustand."] = "Bref affichage au bord de l'écran avec joueur, manette et batterie.",
        ["Desktop-Modus"] = "Mode bureau",
        ["Läuft kein Spiel, steuert der Controller Windows: linker Stick = Maus, rechter Stick = Scrollen, A = Klick, B = Rechtsklick, X = Taskansicht, Y = Bildschirmtastatur, Steuerkreuz = Pfeiltasten, LB/RB = zurück/vor, Start = Enter, Back = Esc, HOME = Startmenü. Back + Start 1 Sekunde halten pausiert ihn. In Vollbildspielen und Programmen mit eigenem Profil ist er automatisch aus."] = "Sans jeu lancé, la manette contrôle Windows : stick gauche = souris, stick droit = défilement, A = clic, B = clic droit, X = vue des tâches, Y = clavier visuel, croix = flèches, LB/RB = précédent/suivant, Start = Entrée, Back = Échap, HOME = menu Démarrer. Maintenir Back + Start 1 seconde le met en pause. Il se désactive tout seul dans les jeux en plein écran et les programmes ayant leur propre profil.",
        ["Zeigergeschwindigkeit"] = "Vitesse du pointeur",
        ["RT gedrückt halten macht den Zeiger langsam und genau."] = "Maintenir RT rend le pointeur lent et précis.",
        ["Desktop-Steuerung pausiert – Back + Start halten zum Fortsetzen."] = "Contrôle du bureau en pause – maintenez Back + Start pour reprendre.",
        ["Desktop-Steuerung aktiv – der Controller steuert Maus und Tastatur."] = "Contrôle du bureau actif – la manette contrôle la souris et le clavier.",
        ["Test"] = "Test",
        ["Trigger"] = "Gâchettes",
        ["Bewegung"] = "Mouvement",
        ["Rundheit"] = "Rondeur",
        ["Berichte/s"] = "rapports/s",
        ["Vibration testen"] = "Tester les vibrations",
        ["Kreis zurücksetzen"] = "Réinitialiser le cercle",
        ["Controller testen"] = "Tester la manette",
        ["Sticks einmal langsam ganz im Kreis drehen – die Linie zeigt, wie rund sie laufen. Gedrückte Tasten erscheinen unten in der Anzeige."] = "Tournez lentement chaque stick une fois sur tout le cercle – la ligne montre à quel point il est rond. Les boutons pressés apparaissent en bas.",
        ["🔇  Ton aus/an"] = "🔇  Couper/rétablir le son",
        ["⏭  Nächster Titel"] = "⏭  Piste suivante",
        ["⏮  Vorheriger Titel"] = "⏮  Piste précédente",
        ["🎙  Mikrofon stumm (Win+Alt+K)"] = "🎙  Couper le micro (Win+Alt+K)",
        ["🎙  Discord: Mikrofon stumm (Strg+Umschalt+M)"] = "🎙  Discord : couper le micro (Ctrl+Maj+M)",
        ["🎧  Discord: Ton aus (Strg+Umschalt+D)"] = "🎧  Discord : mettre en sourdine (Ctrl+Maj+D)",
        ["🖥  Desktop anzeigen (Win+D)"] = "🖥  Afficher le bureau (Win+D)",
        ["🗂  Taskansicht (Win+Tab)"] = "🗂  Vue des tâches (Win+Tab)",
        ["↔  Zum letzten Fenster (Alt+Tab)"] = "↔  Dernière fenêtre (Alt+Tab)",
        ["Diagnose exportieren"] = "Exporter le diagnostic",
        ["Protokoll, Einstellungen und Systeminfos als ZIP-Datei – zum Anhängen an eine Fehlermeldung. Enthält keine Kopplungsschlüssel."] = "Journal, réglages et infos système dans un ZIP – à joindre à un signalement. Ne contient aucune clé d'association.",
        // ---------- Desktop-Widget ----------
        ["Desktop-Widget"] = "Widget de bureau",
        ["Kleines Kärtchen auf dem Desktop: verbundene Controller, Akku, Verbindung und Ausgabe auf einen Blick. Mit der Maus verschieben, Rechtsklick für Optionen, Doppelklick öffnet SKZ Connect."] = "Petite carte sur le bureau : manettes connectées, batterie, connexion et sortie en un coup d'œil. Déplacez-la à la souris, clic droit pour les options, double-clic ouvre SKZ Connect.",
        ["Immer im Vordergrund"] = "Toujours au premier plan",
        ["Widget bleibt über allen Fenstern sichtbar (sonst nur auf dem Desktop)."] = "Le widget reste visible au-dessus de toutes les fenêtres (sinon seulement sur le bureau).",
        ["Kompakte Ansicht"] = "Vue compacte",
        ["Eine Zeile je Controller: Spieler, Name und Akku."] = "Une ligne par manette : joueur, nom et batterie.",
        ["Deckkraft"] = "Opacité",
        ["nativ"] = "natif",
        ["Xbox · nativ"] = "Xbox · natif",
        ["Controller einschalten oder SYNC drücken"] = "Allumez une manette ou appuyez sur SYNC",
        ["SKZ Connect öffnen"] = "Ouvrir SKZ Connect",
        ["Position zurücksetzen"] = "Réinitialiser la position",
        ["Widget ausblenden"] = "Masquer le widget",
        // ---------- Status-Kopfzeile, Ansicht ----------
        ["Farbschema"] = "Jeu de couleurs",
        ["Farben für Akzente, Knöpfe, Flächen und Ränder."] = "Couleurs des accents, boutons, surfaces et bordures.",
        ["bereit"] = "prêt",
        ["nicht verfügbar"] = "indisponible",
        ["Niedrigster Akku"] = "Batterie la plus faible",
        ["lädt"] = "en charge",
        ["gemischt"] = "mixte",
        ["HidHide fehlt"] = "HidHide manquant",
        ["Groß"] = "Grand",
        ["Kompakt"] = "Compact",
        ["Einstellungen (optional)"] = "Paramètres (facultatif)",
        ["1. Windows und Spiele sehen den Controller als …"] = "1. Windows et les jeux voient la manette comme …",
        ["2. Tasten A/B/X/Y"] = "2. Boutons A/B/X/Y",
        ["3. Vibration, Sticks, Verbinden, Gyro-Maus"] = "3. Vibration, sticks, connexion, souris gyro",
        ["4. Joy-Con"] = "4. Joy-Con",
        ["4. Joy-Con und Wii"] = "4. Joy-Con et Wii",
        ["Wii-Fernbedienung: Zeiger (Sensorleiste) steuert die Maus"] = "Télécommande Wii : le pointeur (barre de détection) déplace la souris",
        ["Zeiger"] = "Pointeur",
        ["kein Zeiger – Sensorleiste nicht im Blick"] = "pas de pointeur : barre de détection hors de vue",
        ["MotionPlus"] = "MotionPlus",
        ["5. Zielen, Sticks, Trigger, Turbo"] = "5. Visée, sticks, gâchettes, turbo",
        ["6. Tastenbelegung und Profile  (Taste → Gamepad, Tastatur, Maus, Gyro-Maus, Shift-Ebene)"] =
            "6. Attribution des boutons et profils  (bouton → manette, clavier, souris, souris gyro, couche Shift)",
        ["Xbox-360-Controller  (empfohlen – läuft mit fast allen Spielen)"] = "Manette Xbox 360  (recommandée – fonctionne avec presque tous les jeux)",
        ["PlayStation DualShock 4  (mit Bewegungssteuerung/Gyro – für Steam && Emulatoren)"] =
            "PlayStation DualShock 4  (avec contrôle gyroscopique – pour Steam et les émulateurs)",
        ["Xbox-Belegung  (nach Position: untere Taste = A)"] = "Disposition Xbox  (par position : bouton du bas = A)",
        ["Nintendo-Belegung  (nach Beschriftung: A bleibt A)"] = "Disposition Nintendo  (par libellé : A reste A)",
        ["Vibration"] = "Vibration",
        ["Stärke:"] = "Intensité :",
        ["Stick-Totzone (alle Controller):"] = "Zone morte du stick (toutes les manettes) :",
        ["Beim Verbinden kurz vibrieren"] = "Vibrer brièvement à la connexion",
        ["Meldung bei Verbinden"] = "Notification de connexion",
        ["Wer meldet, wenn ein Controller verbunden oder getrennt wird."] = "Choisissez qui notifie lorsqu’une manette se connecte ou se déconnecte.",
        ["„SKZ Connect“ zeigt den echten Controller-Namen und schaltet die Gerätemeldungen von Windows ab."] = "\"SKZ Connect\" affiche le vrai nom de la manette et désactive les notifications de périphériques de Windows.",
        ["SKZ Connect (empfohlen)"] = "SKZ Connect (recommandé)",
        ["SKZ Connect und Windows"] = "SKZ Connect et Windows",
        ["Keine"] = "Aucune",
        ["Gekoppelte Controller per Tastendruck verbinden (ohne SYNC)"] = "Connecter les manettes appairées d'une pression sur un bouton (sans SYNC)",
        ["Automatisch mit Windows starten"] = "Démarrer automatiquement avec Windows",
        ["Gyro für Emulatoren bereitstellen (Cemuhook/DSU, Port 26760 – wirkt nach Neustart)"] =
            "Fournir le gyroscope aux émulateurs (Cemuhook/DSU, port 26760 – actif après redémarrage)",
        ["Beim Start nach neuer Version suchen (GitHub)"] = "Rechercher une nouvelle version au démarrage (GitHub)",
        ["Ohne Eingabe automatisch trennen nach:"] = "Déconnecter automatiquement sans action après :",
        ["Gyro-Maus-Geschwindigkeit:"] = "Vitesse de la souris gyro :",
        ["Sprache / Language:"] = "Langue / Language :",
        ["Automatisch (wie Windows)"] = "Automatique (comme Windows)",
        ["nie"] = "jamais",
        ["Zwei Joy-Con automatisch zu einem Controller zusammenfassen"] = "Combiner automatiquement deux Joy-Con en une seule manette",
        ["Gyro beim Paar vom:"] = "Gyroscope de la paire depuis :",
        ["rechter Joy-Con (wie Switch)"] = "Joy-Con droit (comme sur Switch)",
        ["linker Joy-Con"] = "Joy-Con gauche",
        ["Joy-Con 2 als Maus, wenn er auf dem Tisch liegt"] = "Joy-Con 2 comme souris posé sur la table",
        ["Mausgeschwindigkeit:"] = "Vitesse de la souris :",
        ["Maus: links/rechts umkehren"] = "Souris : inverser gauche/droite",
        ["Maus: hoch/runter umkehren"] = "Souris : inverser haut/bas",
        ["Wie an der Switch: SL + SR eine Sekunde halten löst einen Joy-Con aus dem Paar. L am linken und R am rechten einzelnen Joy-Con gleichzeitig drücken verbindet sie wieder zum Paar. Die Wahl wird je Joy-Con gemerkt (auch nach dem nächsten Verbinden). Im Mausmodus: R/L = Linksklick, ZR/ZL = Rechtsklick, Stick drücken = Mittelklick, Stick hoch/runter = Scrollen."] =
            "Comme sur Switch : maintenir SL + SR une seconde détache un Joy-Con de la paire. Appuyer en même temps sur L à gauche et R à droite les réunit. Le choix est mémorisé par Joy-Con (aussi à la prochaine connexion). En mode souris : R/L = clic gauche, ZR/ZL = clic droit, presser le stick = clic central, stick haut/bas = défilement.",
        ["Gyro als rechter Stick:"] = "Gyroscope comme stick droit :",
        ["aus (nur per Taste „Gyro-Stick“)"] = "désactivé (seulement via un bouton « stick gyro »)",
        ["immer"] = "toujours",
        ["beim Zielen (solange ZL / linker Trigger gedrückt)"] = "en visant (tant que ZL / gâchette gauche est maintenu)",
        ["hoch/runter umkehren"] = "inverser haut/bas",
        ["Empfindlichkeit:"] = "Sensibilité :",
        ["Mindestausschlag:"] = "Déflexion minimale :",
        ["Stick-Kennlinie:"] = "Courbe du stick :",
        ["Turbo (pro Sekunde):"] = "Turbo (par seconde) :",
        ["Analoge Trigger (GameCube) – Totzone:"] = "Gâchettes analogiques (GameCube) – zone morte :",
        ["voll gedrückt ab:"] = "enfoncé à fond à partir de :",
        ["Profil:"] = "Profil :",
        ["Neu …"] = "Nouveau …",
        ["Umbenennen …"] = "Renommer …",
        ["Löschen"] = "Supprimer",
        ["Exportieren …"] = "Exporter …",
        ["Importieren …"] = "Importer …",
        ["Aktiv bei Programm:"] = "Actif avec le programme :",
        ["Programm wählen …"] = "Choisir un programme …",
        ["Standard"] = "Par défaut",
        ["Standard gilt immer, wenn kein anderes Profil passt"] = "Par défaut s'applique quand aucun autre profil ne convient",
        ["z. B. Cemu.exe, Ryujinx.exe"] = "p. ex. Cemu.exe, Ryujinx.exe",
        ["Ein eigenes Profil wird automatisch aktiv, solange eines seiner Programme im Vordergrund ist (sonst gilt „Standard“). Im Infobereich-Menü lässt sich ein Profil auch fest wählen."] =
            "Un profil personnalisé devient actif automatiquement tant qu'un de ses programmes est au premier plan (sinon « Par défaut » s'applique). Un profil peut aussi être fixé dans le menu de la zone de notification.",
        ["Controller:"] = "Manette :",
        ["Eigene Stick-Totzone für diesen Controller:"] = "Zone morte de stick propre à cette manette :",
        ["Normale Belegung"] = "Attribution normale",
        ["Shift-Ebene (gilt, solange eine Taste mit „Shift-Ebene“ gehalten wird)"] = "Couche Shift (s'applique tant qu'un bouton « couche Shift » est maintenu)",
        ["Alles auf Standard"] = "Tout réinitialiser",
        ["Schließen"] = "Fermer",
        ["wie normale Belegung"] = "comme l'attribution normale",

        // ---------- Belegungsziele und Vorlagen ----------
        ["— keine Funktion —"] = "— aucune fonction —",
        ["A (Xbox) / Kreuz (PS)"] = "A (Xbox) / Croix (PS)",
        ["B (Xbox) / Kreis (PS)"] = "B (Xbox) / Rond (PS)",
        ["X (Xbox) / Viereck (PS)"] = "X (Xbox) / Carré (PS)",
        ["Y (Xbox) / Dreieck (PS)"] = "Y (Xbox) / Triangle (PS)",
        ["Ansicht (Back) / Share"] = "Affichage (Back) / Share",
        ["Menü (Start) / Options"] = "Menu (Start) / Options",
        ["Xbox-Taste / PS-Taste"] = "Bouton Xbox / bouton PS",
        ["Linker Stick-Klick"] = "Clic du stick gauche",
        ["Rechter Stick-Klick"] = "Clic du stick droit",
        ["Steuerkreuz hoch"] = "Croix directionnelle haut",
        ["Steuerkreuz runter"] = "Croix directionnelle bas",
        ["Steuerkreuz links"] = "Croix directionnelle gauche",
        ["Steuerkreuz rechts"] = "Croix directionnelle droite",
        ["Touchpad-Klick (nur DualShock 4)"] = "Clic du pavé tactile (DualShock 4 uniquement)",
        ["🖱  Maus: Linksklick"] = "🖱  Souris : clic gauche",
        ["🖱  Maus: Rechtsklick"] = "🖱  Souris : clic droit",
        ["🖱  Maus: Mittelklick"] = "🖱  Souris : clic central",
        ["🎯  Gyro-Maus (solange gehalten)"] = "🎯  Souris gyro (tant que maintenu)",
        ["🎯  Gyro-Maus ein/aus"] = "🎯  Souris gyro activer/désactiver",
        ["🎯  Gyro als rechter Stick (solange gehalten)"] = "🎯  Gyroscope comme stick droit (tant que maintenu)",
        ["🎯  Gyro als rechter Stick ein/aus"] = "🎯  Gyroscope comme stick droit activer/désactiver",
        ["⇧  Shift-Ebene (solange gehalten)"] = "⇧  Couche Shift (tant que maintenu)",
        ["🔁  Turbo / Dauerfeuer …"] = "🔁  Turbo / tir rapide …",
        ["⏯  Makro (Tastenfolge) …"] = "⏯  Macro (séquence de boutons) …",
        ["📷  Bildschirmfoto speichern (Win+Druck)"] = "📷  Enregistrer une capture d'écran (Win+Impr. écran)",
        ["📷  Bildschirmausschnitt (Win+Umschalt+S)"] = "📷  Capture partielle (Win+Maj+S)",
        ["⏺  Letzte 30 Sekunden aufnehmen (Win+Alt+G)"] = "⏺  Enregistrer les 30 dernières secondes (Win+Alt+G)",
        ["⏺  Aufnahme starten/stoppen (Win+Alt+R)"] = "⏺  Démarrer/arrêter l'enregistrement (Win+Alt+R)",
        ["🎮  Xbox Game Bar (Win+G)"] = "🎮  Xbox Game Bar (Win+G)",
        ["🔊  Lauter"] = "🔊  Augmenter le volume",
        ["🔉  Leiser"] = "🔉  Baisser le volume",
        ["⏯  Wiedergabe/Pause"] = "⏯  Lecture/pause",
        ["⌨  Andere Taste / Tastenkombination aufnehmen …"] = "⌨  Enregistrer une autre touche / combinaison de touches …",

        // ---------- Tastennamen ----------
        ["+ (Plus)"] = "+ (Plus)",
        ["− (Minus)"] = "− (Moins)",
        ["Aufnahme"] = "Capture",
        ["GL (Rücktaste links)"] = "GL (bouton arrière gauche)",
        ["GR (Rücktaste rechts)"] = "GR (bouton arrière droit)",
        ["Linker Stick drücken"] = "Presser le stick gauche",
        ["Rechter Stick drücken"] = "Presser le stick droit",
        ["Stick drücken"] = "Presser le stick",
        ["A (groß, unten)"] = "A (grand, en bas)",
        ["B (links)"] = "B (gauche)",
        ["X (rechts)"] = "X (droite)",
        ["Y (oben)"] = "Y (haut)",
        ["L (ganz durchgedrückt)"] = "L (enfoncé à fond)",
        ["R (ganz durchgedrückt)"] = "R (enfoncé à fond)",
        ["untere Taste (quer)"] = "bouton du bas (à plat)",
        ["rechte Taste (quer)"] = "bouton droit (à plat)",
        ["linke Taste (quer)"] = "bouton gauche (à plat)",
        ["obere Taste (quer)"] = "bouton du haut (à plat)",
        ["1 (quer) / Classic Y"] = "1 (à plat) / Classic Y",
        ["2 (quer) / Classic B"] = "2 (à plat) / Classic B",
        ["B (Abzug) / Classic ZR"] = "B (gâchette) / Classic ZR",
        ["Kreuz (unten)"] = "Croix (bas)",
        ["Kreis (rechts)"] = "Rond (droite)",
        ["Viereck (links)"] = "Carré (gauche)",
        ["Dreieck (oben)"] = "Triangle (haut)",
        ["Create"] = "Create",
        ["Share"] = "Share",
        ["Options"] = "Options",
        ["PS-Taste"] = "Bouton PS",
        ["Touchpad-Klick"] = "Clic du pavé tactile",
        ["Mikro stumm"] = "Micro muet",
        ["Fn links (Edge)"] = "Fn gauche (Edge)",
        ["Fn rechts (Edge)"] = "Fn droit (Edge)",
        ["Rücktaste links (Edge)"] = "Bouton arrière gauche (Edge)",
        ["Rücktaste rechts (Edge)"] = "Bouton arrière droit (Edge)",
        ["L3 (Stick drücken)"] = "L3 (presser le stick)",
        ["R3 (Stick drücken)"] = "R3 (presser le stick)",
        ["Ansicht/Zurück"] = "Affichage/Retour",
        ["Menü/Start"] = "Menu/Start",
        ["Xbox-Taste"] = "Bouton Xbox",

        // ---------- Controller-Namen ----------
        ["Wii-Fernbedienung"] = "Télécommande Wii",
        ["Sony DualShock 4"] = "Sony DualShock 4",
        ["Sony DualSense"] = "Sony DualSense",
        ["Xbox-Controller"] = "Manette Xbox",
        ["Xbox-Controller (Microsoft)"] = "Manette Xbox (Microsoft)",
        ["XInput (USB, Bluetooth oder Xbox-Adapter)"] = "XInput (USB, Bluetooth ou adaptateur Xbox)",

        // ---------- Übersicht / Karten ----------
        ["Trennen"] = "Déconnecter",
        ["Vibrieren"] = "Vibrer",
        ["Gyro kalibrieren"] = "Étalonner le gyroscope",
        ["Ruhig liegen lassen …"] = "Laisser immobile …",
        ["Kalibriert ✓"] = "Étalonné ✓",
        ["Hochkant halten"] = "Tenir à la verticale",
        ["Quer halten"] = "Tenir à plat",
        ["Joy-Con trennen"] = "Séparer les Joy-Con",
        ["Zum Paar verbinden"] = "Combiner en paire",
        ["Joy-Con trennen – beide werden einzelne Controller"] = "Séparer les Joy-Con – les deux deviennent des manettes individuelles",
        ["Zum Paar verbinden – sucht einen freien Joy-Con"] = "Combiner en paire – cherche un Joy-Con libre",
        ["Doppelt angezeigt? Verstecken"] = "Affiché en double ? Masquer",
        ["amiibo lesen"] = "Lire un amiibo",
        ["Ring-Con ein"] = "Activer le Ring-Con",
        ["Ring-Con aus"] = "Désactiver le Ring-Con",
        ["Ring-Con wird gesucht …"] = "Recherche du Ring-Con …",
        ["IR-Kamera"] = "Caméra IR",
        ["Akku"] = "Batterie",
        ["Verbindung"] = "Connexion",
        ["Adresse"] = "Adresse",
        ["Seriennummer"] = "Numéro de série",
        ["Firmware"] = "Firmware",
        ["Griff"] = "Support",
        ["Maus"] = "Souris",
        ["Gedrückt"] = "Enfoncé",
        ["unbekannt"] = "inconnu",
        ["Charging Grip – GL/GR aktiv"] = "Charging Grip – GL/GR actifs",
        ["aktiv (liegt auf dem Tisch)"] = "actif (posé sur la table)",
        ["bereit – zum Benutzen auf den Tisch legen"] = "prêt – posez-le sur la table pour l'utiliser",
        ["Bluetooth LE"] = "Bluetooth LE",
        ["Bluetooth"] = "Bluetooth",
        ["Bewegungssensor: keine Daten"] = "Capteur de mouvement : aucune donnée",
        ["quer halten: Steuerkreuz links,\n1 und 2 rechts"] = "à plat : croix directionnelle à gauche,\n1 et 2 à droite",

        // ---------- Tooltips ----------
        ["Verbindung trennen. Der Controller verbindet sich beim nächsten Tastendruck wieder."] =
            "Déconnecter. La manette se reconnecte à la prochaine pression.",
        ["Controller kurz vibrieren lassen – zeigt, welcher Controller dieser Spieler ist."] =
            "Faire vibrer brièvement la manette – montre quelle manette appartient à ce joueur.",
        ["Controller ruhig auf den Tisch legen und klicken: misst den Gyro-Nullpunkt neu (gegen Abdriften)."] =
            "Poser la manette immobile sur la table et cliquer : mesure à nouveau le point zéro du gyroscope (contre la dérive).",
        ["Einzelnen Joy-Con quer (wie an der Switch) oder hochkant halten – wird je Joy-Con gemerkt. Hochkant gilt die Tastenbelegung von „Joy-Con-Paar“."] =
            "Tenir un Joy-Con seul à plat (comme sur Switch) ou à la verticale – mémorisé par Joy-Con. À la verticale, l'attribution « paire Joy-Con » s'applique.",
        ["Versteckt den per USB angeschlossenen Controller vor Spielen (HidHide), damit sie nur den virtuellen Xbox-Controller sehen."] =
            "Masque la manette branchée en USB aux jeux (HidHide) pour qu'ils ne voient que la manette Xbox virtuelle.",
        ["amiibo mit dem NFC-Leser lesen und als Datei (.bin) speichern – z. B. für Emulatoren."] =
            "Lire un amiibo avec le lecteur NFC et l'enregistrer en fichier (.bin) – p. ex. pour les émulateurs.",
        ["Ring-Con am rechten Joy-Con ein-/ausschalten: zusammendrücken = rechter Trigger, auseinanderziehen = linker Trigger. Beim Einschalten den Ring nicht berühren."] =
            "Activer/désactiver le Ring-Con du Joy-Con droit : presser = gâchette droite, écarter = gâchette gauche. Ne pas toucher l'anneau en l'activant.",
        ["Live-Bild der IR-Kamera im rechten Joy-Con anzeigen."] = "Afficher l'image en direct de la caméra IR du Joy-Con droit.",
        ["Links = empfindlicher (kleine Drehung, großer Ausschlag), rechts = ruhiger."] = "Gauche = plus sensible (petite rotation, grande déflexion), droite = plus calme.",
        ["Mindestausschlag des Sticks bei Bewegung – überwindet die Totzone des Spiels."] = "Déflexion minimale du stick en mouvement – dépasse la zone morte du jeu.",
        ["Mitte = linear. Rechts = feiner um die Mitte (präzises Zielen), links = schneller."] = "Milieu = linéaire. Droite = plus fin autour du centre (visée précise), gauche = plus rapide.",
        ["So weit lässt sich ein analoger Trigger drücken, bevor er wirkt."] = "Jusqu'où une gâchette analogique peut être enfoncée avant d'agir.",
        ["Ab hier gilt der Trigger als ganz gedrückt (100 = erst am Anschlag)."] = "À partir d'ici, la gâchette compte comme enfoncée à fond (100 = seulement en butée).",

        // ---------- Infobereich ----------
        ["ViGEmBus-Treiber fehlt"] = "Pilote ViGEmBus manquant",
        ["ViGEmBus herunterladen …"] = "Télécharger ViGEmBus …",
        ["Verbinde …"] = "Connexion …",
        ["Kein Controller – SYNC-Taste am Controller kurz drücken"] = "Aucune manette – appuyez brièvement sur le bouton SYNC de la manette",
        ["Ausgabe als"] = "Sortie en tant que",
        ["Xbox-360-Controller (empfohlen)"] = "Manette Xbox 360 (recommandée)",
        ["DualShock 4 (mit Gyro für Steam/Emulatoren)"] = "DualShock 4 (avec gyro pour Steam/émulateurs)",
        ["Tastenbelegung"] = "Attribution des boutons",
        ["Xbox-Belegung (untere Taste = A)"] = "Disposition Xbox (bouton du bas = A)",
        ["Nintendo-Belegung (A bleibt A)"] = "Disposition Nintendo (A reste A)",
        ["Automatisch (nach Spiel/Programm)"] = "Automatique (selon le jeu/programme)",
        ["Mit Windows starten"] = "Démarrer avec Windows",
        ["Einstellungen …"] = "Paramètres …",
        ["Kurzanleitung"] = "Guide rapide",
        ["Protokoll öffnen"] = "Ouvrir le journal",
        ["Beenden"] = "Quitter",
        ["SKZ Connect: warte auf Controller (SYNC drücken)"] = "SKZ Connect : en attente d'une manette (appuyez sur SYNC)",
        ["SKZ Connect: ViGEmBus fehlt"] = "SKZ Connect : ViGEmBus manquant",
        ["Neue Version verfügbar"] = "Nouvelle version disponible",
        ["Einstellungen fehlerhaft"] = "Paramètres endommagés",
        ["settings.json konnte nicht gelesen werden – es gelten die Standardwerte. Die beschädigte Datei wird als „settings.json.unlesbar-…“ aufbewahrt (Klicken öffnet den Ordner)."] =
            "settings.json n'a pas pu être lu – les valeurs par défaut s'appliquent. Le fichier endommagé est conservé sous « settings.json.unlesbar-… » (cliquer pour ouvrir le dossier).",
        ["Einstellungen wiederhergestellt"] = "Paramètres restaurés",
        ["Die Einstellungen waren beschädigt und wurden aus der letzten Sicherung wiederhergestellt. Die zuletzt geänderten Werte fehlen womöglich (Klicken öffnet den Ordner)."] =
            "Les paramètres étaient endommagés et ont été restaurés depuis la dernière sauvegarde. Les dernières modifications manquent peut-être (cliquer pour ouvrir le dossier).",
        ["Ohne ViGEmBus kann kein virtueller Controller erzeugt werden. Bitte das Setup erneut ausführen oder ViGEmBus installieren (Rechtsklick auf das Symbol → ViGEmBus herunterladen)."] =
            "Sans ViGEmBus, aucune manette virtuelle ne peut être créée. Relancez l'installation ou installez ViGEmBus (clic droit sur l'icône → Télécharger ViGEmBus).",

        // ---------- Dialoge ----------
        ["Tastatur-Taste festlegen"] = "Définir une touche du clavier",
        ["Übernehmen"] = "Appliquer",
        ["Esc schließt das Fenster ohne Änderung."] = "Échap ferme la fenêtre sans modification.",
        ["Abbrechen"] = "Annuler",
        ["Ja"] = "Oui",
        ["Nein"] = "Non",
        ["Turbo / Dauerfeuer"] = "Turbo / tir rapide",
        ["Tastatur-Taste aufnehmen …"] = "Enregistrer une touche du clavier …",
        ["Makro (Tastenfolge)"] = "Macro (séquence de boutons)",
        ["Ungültig – bitte Schreibweise prüfen (siehe oben)."] = "Non valide – vérifiez la syntaxe (voir ci-dessus).",
        ["Neues Profil"] = "Nouveau profil",
        ["Name des Profils (z. B. der Spielname):"] = "Nom du profil (p. ex. le nom du jeu) :",
        ["Profil umbenennen"] = "Renommer le profil",
        ["Neuer Name:"] = "Nouveau nom :",
        ["Ein Profil mit diesem Namen gibt es schon."] = "Un profil avec ce nom existe déjà.",
        ["Die Datei enthält kein gültiges Controller-Profil."] = "Le fichier ne contient pas de profil de manette valide.",
        ["Alle Einstellungen und Tastenbelegungen auf Standard zurücksetzen?"] = "Réinitialiser tous les paramètres et attributions de boutons ?",
        ["Suche …"] = "Recherche …",
        ["Kein Bluetooth-Adapter gefunden."] = "Aucun adaptateur Bluetooth trouvé.",
        ["IR-Kamera (Joy-Con R)"] = "Caméra IR (Joy-Con D)",
        ["Auflösung:"] = "Résolution :",
        ["40 × 30 (schnell)"] = "40 × 30 (rapide)",
        ["320 × 240 (langsam)"] = "320 × 240 (lent)",
        ["Kamera startet …"] = "Démarrage de la caméra …",
        ["läuft – Joy-Con auf eine Lichtquelle oder die Hand richten"] = "en marche – dirigez le Joy-Con vers une source de lumière ou votre main",
        ["Kamera startet nicht (Details im Protokoll)"] = "La caméra ne démarre pas (détails dans le journal)",
        ["Ring-Con"] = "Ring-Con",
        ["Kein Ring-Con gefunden. Den rechten Joy-Con (Switch 1) fest in den Ring-Con schieben und erneut versuchen."] =
            "Aucun Ring-Con trouvé. Insérez fermement le Joy-Con droit (Switch 1) dans le Ring-Con et réessayez.",
        ["Kein amiibo erkannt. Bitte das amiibo flach an den NFC-Leser halten (Joy-Con: auf den rechten Stick, Pro Controller: auf das NFC-Logo) und erneut versuchen."] =
            "Aucun amiibo détecté. Tenez l'amiibo à plat contre le lecteur NFC (Joy-Con : sur le stick droit ; Pro Controller : sur le logo NFC) et réessayez.",
        ["NFC-Leser wird eingeschaltet …"] = "Activation du lecteur NFC …",
        ["amiibo an den Leser halten (rechter Stick des Joy-Con bzw. NFC-Logo des Pro Controllers) …"] =
            "Tenez l'amiibo contre le lecteur (stick droit du Joy-Con ou logo NFC du Pro Controller) …",
        ["amiibo speichern"] = "Enregistrer l'amiibo",
        ["Doppelte Controller verhindern"] = "Éviter les manettes en double",
        ["Dafür wird das kostenlose Programm HidHide gebraucht (von den Machern von ViGEmBus).\n\nJetzt die Download-Seite öffnen? Nach der Installation hier erneut klicken."] =
            "Le programme gratuit HidHide est nécessaire pour cela (des créateurs de ViGEmBus).\n\nOuvrir la page de téléchargement maintenant ? Cliquez ici à nouveau après l'installation.",
        ["HidHide konnte nicht eingerichtet werden (abgebrochen oder fehlgeschlagen). Details im Protokoll."] =
            "HidHide n'a pas pu être configuré (annulé ou échoué). Détails dans le journal.",
        ["Der Controller hat sich bewegt oder keine Bewegungsdaten geliefert.\nBitte flach auf den Tisch legen, nicht berühren und erneut versuchen."] =
            "La manette a bougé ou n'a pas fourni de données de mouvement.\nPosez-la à plat sur la table sans la toucher et réessayez.",
        ["Spiel oder Programm wählen"] = "Choisir un jeu ou un programme",
        ["Profil exportieren"] = "Exporter le profil",
        ["Profil importieren"] = "Importer le profil",
        // ---------- Kurzanleitung (WelcomeForm, je Absatz ein Schlüssel) ----------
        ["SKZ Connect – Willkommen"] = "SKZ Connect – Bienvenue",
        ["So werden Controller verbunden:"] = "Connecter les manettes :",
        ["Switch 2 (Pro Controller, Joy-Con 2, GameCube):\n" +
         "   Kurz die kleine SYNC-Taste drücken – nach ein paar Sekunden vibriert der Controller.\n" +
         "   Danach reicht ein Tastendruck zum Verbinden. Pro Controller und GameCube gehen auch per USB-Kabel.\n" +
         "   Wichtig: NICHT über „Bluetooth → Gerät hinzufügen“ koppeln – das stört die Verbindung."] =
            "Switch 2 (Pro Controller, Joy-Con 2, GameCube) :\n" +
            "   Appuyez brièvement sur le petit bouton SYNC – après quelques secondes, la manette vibre.\n" +
            "   Ensuite, une pression suffit pour la connecter. Le Pro Controller et la manette GameCube fonctionnent aussi en câble USB.\n" +
            "   Important : ne PAS appairer via « Bluetooth → Ajouter un appareil » – cela perturbe la connexion.",
        ["Switch 1 (Pro Controller, Joy-Con, NES/SNES/N64/Mega Drive), Wii-Fernbedienung, Wii U Pro Controller:\n" +
         "   SYNC-Taste drücken, dann auf die Meldung „Neuer Controller gefunden“ klicken (kein Umweg über die Windows-Einstellungen).\n" +
         "   Danach verbindet er sich per Tastendruck. Gezielt suchen: Rechtsklick auf das Symbol → „Controller koppeln …“."] =
            "Switch 1 (Pro Controller, Joy-Con, NES/SNES/N64/Mega Drive), télécommande Wii, Wii U Pro Controller :\n" +
            "   Appuyez sur le bouton SYNC, puis cliquez sur la notification « Nouvelle manette trouvée » (sans passer par les paramètres Windows).\n" +
            "   Ensuite, elle se connecte d'une pression. Recherche ciblée : clic droit sur l'icône → « Appairer une manette … ».",
        ["PlayStation (DualShock 4, DualSense) und Xbox:\n" +
         "   Per USB-Kabel anschließen oder über Bluetooth koppeln: Rechtsklick auf das Symbol → „Controller koppeln …“."] =
            "PlayStation (DualShock 4, DualSense) et Xbox :\n" +
            "   Branchez la manette en USB ou appairez-la en Bluetooth : clic droit sur l'icône → « Appairer une manette … ».",
        ["Der virtuelle Controller ließ sich nicht anlegen. Spiele sehen den Controller noch nicht – SKZ Connect versucht es weiter."] =
            "La manette virtuelle n'a pas pu être créée. Les jeux ne voient pas encore la manette – SKZ Connect continue d'essayer.",
        ["Tasten drücken – sie erscheinen oben in der Anzeige."] = "Appuyez sur les boutons – ils apparaissent dans l'affichage au-dessus.",
        ["Ob Spiele das Original oder einen virtuellen Controller sehen, zeigt und ändert die Seite „Was sehen Spiele?“.\n" +
         "Das Programm läuft unten rechts im Infobereich – ein Klick öffnet die Übersicht."] =
            "La page « Que voient les jeux ? » montre et modifie si les jeux voient la manette d'origine ou une manette virtuelle.\n" +
            "Le programme tourne en bas à droite, dans la zone de notification – un clic ouvre la vue d'ensemble.",
        ["Verstanden"] = "Compris",
        ["Einstellungen öffnen"] = "Ouvrir les paramètres",
        ["Willkommen"] = "Bienvenue",

        // ---------- Neues Hauptfenster (Navigation, Seiten, Zeilen) ----------
        ["Allgemein"] = "Général",
        ["Sticks & Vibration"] = "Sticks et vibration",
        ["Gyro & Maus"] = "Gyroscope et souris",
        ["Joy-Con, Wii & PlayStation"] = "Joy-Con, Wii et PlayStation",
        ["Ein"] = "Oui",
        ["Aus"] = "Non",
        ["Verbundene Controller mit Live-Anzeige. Über „Einstellungen“ an einem Controller passt du genau diesen an."] =
            "Manettes connectées avec affichage en direct. Avec « Paramètres » sur une manette, vous ajustez exactement celle-ci.",
        ["Jede Taste kann ein Gamepad-Knopf, eine Tastaturtaste, ein Mausklick, Turbo oder ein Makro sein. " +
         "Tipp: Drückst du eine Taste am Controller, wird ihre Zeile hervorgehoben."] =
            "Chaque bouton peut être un bouton de manette, une touche, un clic de souris, un turbo ou une macro. " +
            "Astuce : appuyez sur un bouton de la manette pour mettre sa ligne en surbrillance.",
        ["Profil"] = "Profil",
        ["Neu"] = "Nouveau",
        ["Umbenennen, löschen, exportieren, importieren"] = "Renommer, supprimer, exporter, importer",
        ["Ein eigenes Profil gilt automatisch, solange eines seiner Programme im Vordergrund ist – sonst „Standard“."] =
            "Un profil personnalisé s'applique automatiquement tant qu'un de ses programmes est au premier plan – sinon « Par défaut ».",
        ["Aktiv bei Programm"] = "Actif avec le programme",
        ["Programmdateien, bei denen dieses Profil gilt (mit Komma trennen)."] = "Fichiers de programme pour lesquels ce profil s'applique (séparer par des virgules).",
        ["Standard gilt für alle Programme"] = "Par défaut s'applique à tous les programmes",
        ["Wählen …"] = "Choisir …",
        ["Bearbeiten"] = "Modifier",
        ["Jeder Controller hat seine eigene Belegung."] = "Chaque manette a sa propre attribution.",
        ["Ebene"] = "Couche",
        ["Normal"] = "Normal",
        ["Shift-Ebene"] = "Couche Shift",
        ["Die Shift-Ebene gilt, solange eine Taste mit „Shift-Ebene“ gehalten wird."] = "La couche Shift s'applique tant qu'un bouton réglé sur « couche Shift » est maintenu.",
        ["Tasten"] = "Boutons",
        ["Standardwerte für alle Controller. Eigene Werte für einzelne Controller stellst du unten oder in der Übersicht ein."] =
            "Valeurs par défaut pour toutes les manettes. Définissez des valeurs propres par manette ci-dessous ou dans la vue d'ensemble.",
        ["Sticks"] = "Sticks",
        ["Totzone"] = "Zone morte",
        ["So weit lässt sich ein Stick bewegen, bevor er wirkt (gegen Abdriften)."] = "Jusqu'où un stick peut bouger avant de réagir (contre la dérive).",
        ["Kennlinie"] = "Courbe de réponse",
        ["„linear“ = gleichmäßig. Höher = feiner um die Mitte (präzises Zielen), niedriger = schneller."] =
            "« linéaire » = uniforme. Plus haut = plus fin autour du centre (visée précise), plus bas = plus rapide.",
        ["Analoge Trigger"] = "Gâchettes analogiques",
        ["So weit lässt sich ein Trigger drücken, bevor er wirkt."] = "Jusqu'où une gâchette peut être enfoncée avant de réagir.",
        ["Voll gedrückt ab"] = "Enfoncée à fond à partir de",
        ["Ab hier gilt der Trigger als ganz gedrückt (100 % = erst am Anschlag)."] = "À partir d'ici, la gâchette compte comme enfoncée à fond (100 % = seulement en butée).",
        ["Spiele dürfen den Controller vibrieren lassen."] = "Les jeux peuvent faire vibrer la manette.",
        ["Stärke"] = "Intensité",
        ["Turbo-Geschwindigkeit"] = "Vitesse du turbo",
        ["Wie oft pro Sekunde Tasten mit „Turbo“ auslösen."] = "Combien de fois par seconde les boutons « turbo » se déclenchent.",
        ["Eigene Werte je Controller"] = "Valeurs propres par manette",
        ["Werte nur für diesen Controller – ohne eigenen Wert gilt der allgemeine."] = "Valeurs pour cette manette uniquement – sans valeur propre, la valeur générale s'applique.",
        ["Bewegungssteuerung: Zielen per Gyro und den Controller als Maus nutzen."] = "Contrôle par mouvement : viser avec le gyroscope et utiliser la manette comme souris.",
        ["Gyro als rechter Stick"] = "Gyroscope comme stick droit",
        ["Modus"] = "Mode",
        ["Zum Zielen in Spielen ohne eigene Gyro-Steuerung. „Gyro-Stick“ kann auch einer Taste zugewiesen werden."] =
            "Pour viser dans les jeux sans contrôle gyro propre. « Stick gyro » peut aussi être assigné à un bouton.",
        ["Aus (nur per Taste „Gyro-Stick“)"] = "Désactivé (seulement via un bouton « stick gyro »)",
        ["Immer"] = "Toujours",
        ["Beim Zielen (solange ZL / LT gedrückt)"] = "En visant (tant que ZL / LT est maintenu)",
        ["Empfindlichkeit"] = "Sensibilité",
        ["Drehgeschwindigkeit für vollen Stick-Ausschlag – kleiner = empfindlicher."] = "Vitesse de rotation pour une déflexion complète du stick – plus bas = plus sensible.",
        ["Mindestausschlag"] = "Déflexion minimale",
        ["Überwindet die Stick-Totzone des Spiels bei kleinen Bewegungen."] = "Dépasse la zone morte du stick du jeu pour les petits mouvements.",
        ["Hoch/runter umkehren"] = "Inverser haut/bas",
        ["Links/rechts umkehren"] = "Inverser gauche/droite",
        ["Gyro-Maus"] = "Souris gyro",
        ["Geschwindigkeit"] = "Vitesse",
        ["Mauszeiger per Bewegung – über eine Taste mit „Gyro-Maus“ (Tastenbelegung)."] = "Pointeur de souris par le mouvement – via un bouton « souris gyro » (attribution des boutons).",
        ["Mausrichtung (Gyro-Maus und Joy-Con-Maus)"] = "Direction de la souris (souris gyro et souris Joy-Con)",
        ["Gyro-Funktionen einer Taste zuweisen"] = "Assigner des fonctions gyro à un bouton",
        ["Gyro-Maus oder Gyro-Stick ein/aus bzw. solange gehalten"] = "Souris gyro ou stick gyro activer/désactiver ou tant que maintenu",
        ["Joy-Con als Paar oder einzeln, Joy-Con 2 als Maus, Wii-Controller und PlayStation-Touchpad."] = "Joy-Con en paire ou seuls, Joy-Con 2 comme souris, manettes Wii et pavé tactile PlayStation.",
        ["Zu einem Controller zusammenfassen"] = "Combiner en une seule manette",
        ["Ein linker und ein rechter Joy-Con werden automatisch ein Paar."] = "Un Joy-Con gauche et un droit forment automatiquement une paire.",
        ["Gyro beim Paar vom"] = "Gyroscope de la paire depuis",
        ["Rechter Joy-Con (wie Switch)"] = "Joy-Con droit (comme sur Switch)",
        ["Linker Joy-Con"] = "Joy-Con gauche",
        ["Paar lösen oder verbinden"] = "Séparer ou réunir une paire",
        ["Einen Joy-Con quer halten und SL oder SR drücken löst ihn aus dem Paar. L am linken und R am rechten Joy-Con gleichzeitig drücken verbindet sie wieder. Die Wahl wird je Joy-Con gemerkt."] =
            "Tenir un Joy-Con à plat et appuyer sur SL ou SR le détache de la paire. Appuyer sur L à gauche et R à droite en même temps les réunit. Le choix est mémorisé par Joy-Con.",
        ["Joy-Con 2 als Maus"] = "Joy-Con 2 comme souris",
        ["Als Maus, wenn er auf dem Tisch liegt"] = "Comme souris posé sur la table",
        ["Joy-Con 2 auf die Seite legen und wie eine Maus schieben."] = "Posez le Joy-Con 2 sur le côté et faites-le glisser comme une souris.",
        ["Mausgeschwindigkeit"] = "Vitesse de la souris",
        ["Tasten im Mausmodus"] = "Boutons en mode souris",
        ["R/L = Linksklick, ZR/ZL = Rechtsklick, Stick drücken = Mittelklick, Stick hoch/runter = Scrollen."] =
            "R/L = clic gauche, ZR/ZL = clic droit, presser le stick = clic central, stick haut/bas = défilement.",
        ["Zeiger steuert die Maus"] = "Le pointeur déplace la souris",
        ["Wii-Fernbedienung auf die Sensorleiste richten, um den Mauszeiger zu bewegen."] = "Pointez la télécommande Wii vers la barre de détection pour déplacer le pointeur.",
        ["Touchpad steuert die Maus"] = "Le pavé tactile contrôle la souris",
        ["Ein Finger bewegt den Zeiger, zwei Finger scrollen, Klick = Linksklick, Klick mit zwei Fingern = Rechtsklick. Das Touchpad geht dann nicht ans Spiel."] = "Un doigt déplace le pointeur, deux doigts font défiler, clic = clic gauche, clic à deux doigts = clic droit. Le pavé tactile n'est alors plus transmis au jeu.",
        ["C (Pads für Switch 2)"] = "C (manettes pour Switch 2)",
        ["Wie Spiele die Controller sehen, Verbindung, Darstellung und Programm."] = "Comment les jeux voient les manettes, connexion, apparence et programme.",
        ["Ausgabe"] = "Sortie",
        ["Controller erscheint als"] = "La manette apparaît comme",
        ["Xbox 360 läuft mit fast allen Spielen. DualShock 4 bietet Bewegungssteuerung (Steam, Emulatoren)."] =
            "Xbox 360 fonctionne avec presque tous les jeux. DualShock 4 offre le contrôle par mouvement (Steam, émulateurs).",
        ["Xbox 360 läuft mit fast allen Spielen und Steam. DualShock 4 bietet zusätzlich Bewegungssteuerung (Steam, Emulatoren). Gilt für alle Controller ohne eigene Einstellung (Karte → Einstellungen → Tasten)."] =
            "Xbox 360 fonctionne avec presque tous les jeux et Steam. DualShock 4 ajoute le contrôle par mouvement (Steam, émulateurs). S'applique à toutes les manettes sans réglage propre (carte → Paramètres → Boutons).",
        ["Original-Controller verstecken"] = "Masquer les manettes d'origine",
        ["Controller verbinden"] = "Connecter des manettes",
        ["SYNC-Taste am Controller drücken – SKZ Connect findet und koppelt ihn selbst. Danach reicht künftig ein Tastendruck."] =
            "Appuyez sur le bouton SYNC de la manette – SKZ Connect la trouve et l'appaire tout seul. Ensuite, une pression suffit.",
        ["So kommt der Controller in den Kopplungsmodus"] = "Comment mettre la manette en mode appairage",
        ["Switch 2: Pro Controller, Joy-Con 2, GameCube"] = "Switch 2 : Pro Controller, Joy-Con 2, GameCube",
        ["Kurz die kleine SYNC-Taste drücken."] = "Appuyez brièvement sur le petit bouton SYNC.",
        ["Switch 1: Joy-Con, Pro Controller, NES/SNES/N64/Mega Drive"] = "Switch 1 : Joy-Con, Pro Controller, NES/SNES/N64/Mega Drive",
        ["SYNC-Taste drücken, bis die Lichter laufen."] = "Appuyez sur le bouton SYNC jusqu'à ce que les lumières défilent.",
        ["Batteriefach öffnen und die rote SYNC-Taste drücken."] = "Ouvrez le compartiment à piles et appuyez sur le bouton SYNC rouge.",
        ["Die SYNC-Taste auf der Unterseite drücken."] = "Appuyez sur le bouton SYNC en dessous.",
        ["PlayStation: DualShock 4, DualSense"] = "PlayStation : DualShock 4, DualSense",
        ["PS + Teilen bzw. Create halten, bis die Lichtleiste schnell blinkt."] =
            "Maintenez PS + Share/Create jusqu'à ce que la barre lumineuse clignote rapidement.",
        ["Xbox über Bluetooth: One S, Series X|S, Elite"] = "Xbox via Bluetooth : One S, Series X|S, Elite",
        ["Kopplungstaste oben halten, bis die Xbox-Taste blinkt."] = "Maintenez le bouton d'appairage du dessus jusqu'à ce que le bouton Xbox clignote.",
        ["Status"] = "État",
        ["Suche läuft …"] = "Recherche en cours …",
        ["Suche läuft – jetzt SYNC drücken …"] = "Recherche en cours – appuyez sur SYNC maintenant …",
        ["Weitere Controller? Einfach SYNC drücken."] = "D'autres manettes ? Appuyez simplement sur SYNC.",
        ["Wartet auf einen Controller im Kopplungsmodus."] = "En attente d'une manette en mode appairage.",
        ["Suche beendet"] = "Recherche terminée",
        ["Die Controller stehen in der Übersicht und verbinden sich künftig per Tastendruck."] =
            "Les manettes apparaissent dans la vue d'ensemble et se connecteront d'une pression.",
        ["Kein Controller im Kopplungsmodus gefunden. SYNC-Taste drücken und „Erneut suchen“ klicken."] =
            "Aucune manette en mode appairage trouvée. Appuyez sur SYNC et cliquez sur « Chercher à nouveau ».",
        ["Verbunden"] = "Connectée",
        ["Erneut suchen"] = "Chercher à nouveau",
        ["Fertig"] = "Terminé",
        ["Im Spiel"] = "Dans le jeu",
        ["Dreht …"] = "Rotation …",
        ["Testdrehung (360°)"] = "Rotation test (360°)",
        ["Testdrehung"] = "Rotation test",
        ["aus"] = "désactivé",
        ["Gyro-Beschleunigung"] = "Accélération gyro",
        ["Bei schneller Drehung"] = "En rotation rapide",
        ["Langsame Bewegungen bleiben fein, schnelle drehen weiter (wie JoyShockMapper). Voll ab 120 °/s, unter 20 °/s normal. Gilt für Gyro-Stick und Gyro-Maus."] =
            "Les mouvements lents restent précis, les rapides tournent plus (comme JoyShockMapper). Plein à partir de 120 °/s, normal sous 20 °/s. S'applique au stick gyro et à la souris gyro.",
        ["Flick-Stick (Spiele mit Maussteuerung)"] = "Flick stick (jeux avec contrôle souris)",
        ["Flick-Stick"] = "Flick stick",
        ["Rechten Stick in eine Richtung schieben = Kamera dreht sofort dorthin; am Rand drehen = Kamera dreht mit. Zielen dann per Gyro. Der rechte Stick geht nicht mehr ans Spiel."] =
            "Pousser le stick droit dans une direction = la caméra y tourne immédiatement ; le tourner sur le bord = la caméra suit. Viser ensuite au gyro. Le stick droit n'est plus envoyé au jeu.",
        ["Mausbewegung je Umdrehung"] = "Mouvement de souris par tour",
        ["Je Spiel einmal einstellen: „Testdrehung“ klicken, ins Spiel wechseln – nach 3 s dreht die Kamera einmal. Genau eine volle Drehung = richtig."] =
            "À régler une fois par jeu : cliquez sur « Rotation test », passez au jeu – après 3 s la caméra tourne une fois. Exactement un tour complet = correct.",
        ["Flick-Dauer"] = "Durée du flick",
        ["So lange dauert die Drehung beim Flick (0 = sofort)."] = "Durée de la rotation d'un flick (0 = instantané).",
        ["Gyro-Maus oder Gyro-Stick ein/aus bzw. solange gehalten, „Gyro anhalten“ (Ratchet: Controller zurückführen, ohne dass sich das Ziel bewegt)"] =
            "Souris gyro ou stick gyro activer/désactiver ou tant que maintenu, « suspendre le gyro » (ratchet : ramener la manette sans bouger la visée)",
        ["✋  Gyro anhalten (solange gehalten, „Ratchet“)"] = "✋  Suspendre le gyro (tant que maintenu, « ratchet »)",
        ["Spieler-LED und Lichtleiste vom Spiel"] = "LED joueur et barre lumineuse du jeu",
        ["Die Spieler-LEDs zeigen den Xbox-Platz, den Windows vergibt. Bei DualShock 4 steuert die Lichtleiste des Spiels die HOME-LED (Switch 1 Pro Controller, rechter Joy-Con)."] =
            "Les LED joueur indiquent la place Xbox attribuée par Windows. Sur DualShock 4, la barre lumineuse du jeu pilote la LED HOME (Pro Controller Switch 1, Joy-Con droit).",
        ["HidHide installieren …"] = "Installer HidHide …",
        ["Empfohlen: Steam und viele Spiele kennen Switch-1-, NSO- und USB-Controller selbst und sähen sie sonst doppelt. Läuft nach der Installation ohne Rückfrage (sonst fragt Windows nach Adminrechten)."] =
            "Recommandé : Steam et beaucoup de jeux reconnaissent eux-mêmes les manettes Switch 1, NSO et USB et les verraient sinon en double. Fonctionne sans demande après l'installation (sinon Windows demande les droits d'administrateur).",
        ["Steam und viele Spiele sehen Switch-1-, NSO- und USB-Controller sonst doppelt. Dafür wird das kostenlose HidHide gebraucht (bei der SKZ-Connect-Installation dabei, hier nachträglich)."] =
            "Sinon, Steam et beaucoup de jeux voient les manettes Switch 1, NSO et USB en double. Il faut pour cela le gratuit HidHide (inclus dans l'installation de SKZ Connect, à installer ici après coup).",
        ["Erscheint als"] = "Apparaît comme",
        ["Wie allgemein"] = "Comme dans Général",
        ["Nur für diesen Controller. Xbox 360 läuft überall; DualShock 4 bringt zusätzlich Gyro nach Steam und in Emulatoren. „Wie allgemein“ folgt der Seite „Allgemein“."] =
            "Seulement pour cette manette. Xbox 360 fonctionne partout ; DualShock 4 ajoute le gyro dans Steam et les émulateurs. « Comme dans Général » suit la page « Général ».",
        ["Der echte Xbox-Controller – Spiele sehen ihn von Windows aus direkt. Belegungen hier wirken auf Sonderaktionen (Tastatur, Makros), nicht auf den Controller selbst – außer mit „Belegung bei Xbox-Controllern im Spiel“ (Einstellungen → Allgemein)."] =
            "La vraie manette Xbox – les jeux la voient déjà directement depuis Windows. Les attributions ici agissent sur les actions spéciales (clavier, macros), pas sur la manette elle-même – sauf avec « Attribution des manettes Xbox en jeu » (Paramètres → Général).",
        ["Belegung bei Xbox-Controllern im Spiel"] = "Attribution des manettes Xbox en jeu",
        ["Tastenbelegung, Profile und Turbo wirken auch im Spiel. Spiele sehen dafür nur noch den virtuellen Controller – ohne laufendes SKZ Connect also keinen. Braucht HidHide und „Original-Controller verstecken“. Höchstens zwei Xbox-Controller gleichzeitig, ohne Vibration in den Triggern."] =
            "L'attribution des boutons, les profils et le turbo agissent aussi en jeu. Les jeux ne voient alors que la manette virtuelle – donc aucune si SKZ Connect n'est pas lancé. Nécessite HidHide et « Masquer les manettes d'origine ». Deux manettes Xbox au maximum en même temps, sans vibration dans les gâchettes.",
        ["Weitere Gamepads verwenden"] = "Utiliser d'autres manettes",
        ["Controller von 8BitDo, Google (Stadia), Logitech und vielen anderen, die sich nicht als Xbox-, PlayStation- oder Nintendo-Controller melden."] =
            "Manettes 8BitDo, Google (Stadia), Logitech et bien d'autres qui ne se présentent pas comme une manette Xbox, PlayStation ou Nintendo.",
        ["Untere Taste"] = "Bouton du bas",
        ["Rechte Taste"] = "Bouton de droite",
        ["Linke Taste"] = "Bouton de gauche",
        ["Obere Taste"] = "Bouton du haut",
        ["Die Belegung wirkt bei diesem Xbox-Controller nicht im Spiel: Windows hat nur vier Xbox-Plätze, oder der Controller lässt sich nicht eindeutig zuordnen."] =
            "L'attribution n'agit pas en jeu pour cette manette Xbox : Windows n'a que quatre emplacements Xbox, ou la manette ne peut pas être identifiée avec certitude.",
        ["Xbox-Controller nicht versteckt (Abfrage abgebrochen) – die Belegung wirkt nicht im Spiel."] =
            "Manette Xbox non masquée (demande annulée) – l'attribution n'agit pas en jeu.",
        ["Xbox-Controller nicht versteckt (Fehler, Details im Protokoll) – die Belegung wirkt nicht im Spiel."] =
            "Manette Xbox non masquée (erreur, détails dans le journal) – l'attribution n'agit pas en jeu.",
        ["Steam und manche Spiele sehen diesen Controller sonst doppelt. Abhilfe: HidHide installieren (Seite „Allgemein“ → „Original-Controller verstecken“)."] =
            "Sinon, Steam et certains jeux voient cette manette en double. Solution : installer HidHide (page « Général » → « Masquer les manettes d'origine »).",
        ["Original-Controller vor Spielen versteckt. Steam bitte einmal neu starten – danach sieht es nur noch den virtuellen Controller."] =
            "Manettes d'origine masquées aux jeux. Redémarrez Steam une fois – ensuite il ne voit que la manette virtuelle.",
        ["Original-Controller vor Spielen versteckt – Steam und Spiele sehen nur noch den virtuellen Controller."] =
            "Manettes d'origine masquées aux jeux – Steam et les jeux ne voient désormais que la manette virtuelle.",
        ["Original-Controller nicht versteckt (Abfrage abgebrochen). Nachholen: Controller → Einstellungen → Extras → „Doppelt angezeigt?“."] =
            "Manettes d'origine non masquées (demande annulée). Pour plus tard : manette → Paramètres → Extras → « Affiché en double ? ».",
        ["Original-Controller nicht versteckt (Fehler, Details im Protokoll). Nachholen: Controller → Einstellungen → Extras → „Doppelt angezeigt?“."] =
            "Manettes d'origine non masquées (erreur, détails dans le journal). Pour plus tard : manette → Paramètres → Extras → « Affiché en double ? ».",
        ["Eine ältere SKZ-Connect-Version hat das eigene virtuelle DualShock 4 vor Spielen versteckt. Freigeben hat nicht geklappt – bitte im HidHide Configuration Client den Haken beim virtuellen DualShock 4 entfernen."] =
            "Une ancienne version de SKZ Connect a masqué aux jeux sa propre DualShock 4 virtuelle. Impossible de la rendre de nouveau visible – décochez la DualShock 4 virtuelle dans HidHide Configuration Client.",
        ["Tastenanordnung A/B/X/Y"] = "Disposition des boutons A/B/X/Y",
        ["Xbox: nach Position (untere Taste = A). Nintendo: nach Beschriftung (A bleibt A)."] = "Xbox : par position (bouton du bas = A). Nintendo : par libellé (A reste A).",
        ["Verbinden"] = "Connexion",
        ["Per Tastendruck verbinden"] = "Connecter d'une pression",
        ["Gekoppelte Controller verbinden sich ohne SYNC-Taste."] = "Les manettes appairées se connectent sans le bouton SYNC.",
        ["Ohne Eingabe trennen nach"] = "Déconnecter sans action après",
        ["Spart Akku, wenn ein Controller liegen bleibt."] = "Économise la batterie quand une manette reste posée.",
        ["SKZ Connect startet unsichtbar im Infobereich."] = "SKZ Connect démarre discrètement dans la zone de notification.",
        ["Darstellung und Sprache"] = "Apparence et langue",
        ["Farbmodus"] = "Mode couleur",
        ["Mica-Effekt"] = "Effet Mica",
        ["Durchscheinende Titelleiste (ab Windows 11)."] = "Barre de titre translucide (Windows 11 et ultérieur).",
        ["Erweitert"] = "Avancé",
        ["Gyro für Emulatoren (DSU)"] = "Gyroscope pour émulateurs (DSU)",
        ["Cemuhook-Server auf Port 26760 – wirkt nach einem Neustart von SKZ Connect."] = "Serveur Cemuhook sur le port 26760 – actif après un redémarrage de SKZ Connect.",
        ["Nach Updates suchen"] = "Rechercher des mises à jour",
        ["Beim Start auf GitHub nach einer neuen Version suchen."] = "Rechercher une nouvelle version sur GitHub au démarrage.",
        ["Tastenbelegungen und Werte zurücksetzen. Gekoppelte Controller bleiben erhalten."] = "Réinitialiser les attributions et les valeurs. Les manettes appairées sont conservées.",
        ["Zurücksetzen"] = "Réinitialiser",

        // ---------- Controller-Karte ----------
        ["Einstellungen"] = "Paramètres",
        ["Tastenbelegung und Einstellungen nur für diesen Controller"] = "Attribution des boutons et paramètres pour cette manette uniquement",
        ["Feineinstellung"] = "Réglage fin",
        ["Details"] = "Détails",
        ["Gyro"] = "Gyroscope",
        ["Extras"] = "Extras",
        ["Belegung für alle Spiele (Standard) oder ein eigenes Profil."] = "Attribution pour tous les jeux (par défaut) ou un profil personnalisé.",
        ["Profile"] = "Profils",
        ["Profile anlegen, umbenennen, exportieren …"] = "Créer, renommer, exporter des profils …",
        ["Drück eine Taste am Controller – ihre Zeile leuchtet auf. ⌨ weist eine Tastaturtaste zu, ↺ setzt zurück."] =
            "Appuyez sur un bouton de la manette – sa ligne s'illumine. ⌨ assigne une touche du clavier, ↺ réinitialise.",
        ["Tastatur-Taste zuweisen: klicken und die gewünschte Taste oder Kombination drücken."] = "Assigner une touche du clavier : cliquez et appuyez sur la touche ou combinaison voulue.",
        ["Zurück auf die Standardbelegung"] = "Revenir à l'attribution par défaut",
        ["Ohne eigenen Wert gilt der allgemeine Wert der Seite „Sticks & Vibration“."] = "Sans valeur propre, la valeur générale de la page « Sticks et vibration » s'applique.",
        ["Stick-Totzone"] = "Zone morte du stick",
        ["Stick-Kennlinie"] = "Courbe du stick",
        ["Trigger-Totzone"] = "Zone morte de la gâchette",
        ["Trigger voll gedrückt ab"] = "Gâchette enfoncée à fond à partir de",
        ["Vibrationsstärke"] = "Intensité de la vibration",
        ["Gyro-Maus-Geschwindigkeit"] = "Vitesse de la souris gyro",
        ["Eigenen Wert entfernen – es gilt wieder der allgemeine Wert"] = "Supprimer la valeur propre – la valeur générale s'applique à nouveau",
        ["Kalibrieren"] = "Étalonner",
        ["Controller ruhig auf den Tisch legen und klicken: misst den Nullpunkt neu (gegen Abdriften)."] =
            "Poser la manette immobile sur la table et cliquer : mesure à nouveau le point zéro (contre la dérive).",
        ["Gyro als rechter Stick und Mausrichtung"] = "Gyroscope comme stick droit et direction de la souris",
        ["Gilt für alle Controller"] = "S'applique à toutes les manettes",
        ["Paar"] = "Paire",
        ["Joy-Con quer halten und SL oder SR drücken löst das Paar, L + R gleichzeitig verbindet es."] =
            "Tenir un Joy-Con à plat et appuyer sur SL ou SR sépare la paire ; L + R en même temps la réunit.",
        ["Haltung"] = "Orientation",
        ["Quer"] = "À plat",
        ["Hochkant"] = "À la verticale",
        ["Quer wie an der Switch oder hochkant – hochkant gilt die Belegung von „Joy-Con-Paar“."] =
            "À plat comme sur Switch ou à la verticale – à la verticale, l'attribution « paire Joy-Con » s'applique.",
        ["Mausmodus, Geschwindigkeit und Tasten"] = "Mode souris, vitesse et boutons",
        ["Lesen …"] = "Lire …",
        ["Einschalten"] = "Activer",
        ["Ausschalten"] = "Désactiver",
        ["Wird gesucht …"] = "Recherche …",
        ["Öffnen"] = "Ouvrir",
        ["Verstecken"] = "Masquer",
        ["amiibo an den NFC-Leser halten und als Datei (.bin) speichern – z. B. für Emulatoren."] =
            "Tenez un amiibo contre le lecteur NFC et enregistrez-le en fichier (.bin) – p. ex. pour les émulateurs.",
        ["Zusammendrücken = rechter Trigger, auseinanderziehen = linker Trigger. Beim Einschalten nicht berühren."] =
            "Presser = gâchette droite, écarter = gâchette gauche. Ne pas le toucher en l'activant.",
        ["Live-Bild der Infrarotkamera im rechten Joy-Con."] = "Image en direct de la caméra infrarouge du Joy-Con droit.",
        ["Wieder sichtbar machen"] =
            "Rendre à nouveau visible",
        ["Original-Controller versteckt"] =
            "Manette d’origine masquée",
        ["Andere Programme sehen nur den virtuellen Controller. Wieder sichtbar gemacht, bleibt der Original-Controller auch beim nächsten Verbinden sichtbar."] =
            "Les autres programmes ne voient que la manette virtuelle. Une fois rendue visible, la manette d’origine le reste aussi à la prochaine connexion.",
        ["Der Original-Controller bleibt versteckt (abgebrochen oder Fehler, Details im Protokoll)."] =
            "La manette d’origine reste masquée (annulé ou erreur, détails dans le journal).",
        ["Original"] =
            "Originale",
        ["lang"] =
            "long",
        ["doppelt"] =
            "double",
        ["👆  Kurz, lang, doppelt …"] =
            "👆  Court, long, double…",
        ["Kurz, lang, doppelt"] =
            "Court, long, double",
        ["Eine Taste, bis zu drei Aktionen. Ist „Doppelt tippen“ belegt, kommt die kurze Aktion einen Moment später, weil auf das zweite Tippen gewartet wird."] =
            "Un bouton, jusqu'à trois actions. Si « Double appui » est attribué, l'action courte arrive un instant plus tard, car le second appui est attendu.",
        ["Kurz drücken"] =
            "Appui court",
        ["Lang drücken (ab 0,4 Sekunden)"] =
            "Appui long (dès 0,4 seconde)",
        ["Doppelt tippen"] =
            "Double appui",
        ["Wie sonst"] =
            "Comme d'habitude",
        ["Was sehen Spiele?"] =
            "Que voient les jeux ?",
        ["Werte des Profils"] =
            "Valeurs du profil",
        ["Spiele sehen"] =
            "Les jeux voient",
        ["Nur in eigenen Profilen einstellbar. Gilt, solange eines der Programme läuft, auch wenn du kurz auf den Desktop wechselst."] =
            "Réglable uniquement dans vos propres profils. S'applique tant qu'un des programmes tourne, même si vous passez brièvement au bureau.",
        ["Zum Beispiel nur im Shooter „Beim Zielen“."] =
            "Par exemple « En visant » seulement dans un jeu de tir.",
        ["Gyro-Stick-Empfindlichkeit"] =
            "Sensibilité du stick gyroscopique",
        ["Unterstützte Controller im Original lassen"] =
            "Laisser les manettes prises en charge telles quelles",
        ["Neu: Controller, die Steam selbst kennt, können im Original bleiben. Klicken öffnet die Seite „Was sehen Spiele?“."] =
            "Nouveau : les manettes que Steam connaît déjà peuvent rester telles quelles. Cliquez pour ouvrir la page « Que voient les jeux ? ».",
        ["Dieses Programm erzeugt ebenfalls virtuelle Controller. Neben SKZ Connect erscheinen Controller dann doppelt. Am besten nur eines von beiden laufen lassen."] =
            "Ce programme crée aussi des manettes virtuelles. Avec SKZ Connect, les manettes apparaissent alors en double. Mieux vaut n'utiliser que l'un des deux.",
        ["Automatisch: Was Steam selbst kennt (Switch-1-Controller, DualShock 4, DualSense und viele andere), bleibt im Original. Switch-2- und Wii-Controller, eigene Belegungen und Werte bekommen den virtuellen Controller. Spiele ohne Steam sehen Originale oft nicht: Dafür „Virtueller Controller“ wählen oder ein Profil mit eigener Ausgabe anlegen."] =
            "Automatique : ce que Steam connaît déjà (manettes Switch 1, DualShock 4, DualSense et bien d'autres) reste d'origine. Les manettes Switch 2 et Wii ainsi que les affectations et valeurs personnalisées passent par la manette virtuelle. Les jeux sans Steam ne voient souvent pas les originales : choisissez alors « Manette virtuelle » ou créez un profil avec sa propre sortie.",
        ["Automatisch"] =
            "Automatique",
        ["Virtueller Controller"] =
            "Manette virtuelle",
        ["Beheben"] =
            "Corriger",
        ["Welche Controller Spiele und Steam gerade finden und welche sich von selbst verbinden."] =
            "Quelles manettes les jeux et Steam trouvent actuellement et lesquelles se connectent d'elles-mêmes.",
        ["Original oder virtuell"] =
            "Originale ou virtuelle",
        ["Kein Controller sichtbar"] =
            "Aucune manette visible",
        ["Das sehen Spiele gerade"] =
            "Ce que voient les jeux en ce moment",
        ["Automatisch verbinden"] =
            "Connexion automatique",
        ["Welche Controller sich von selbst verbinden"] =
            "Quelles manettes se connectent d'elles-mêmes",
        ["Gilt beim Start von Windows und SKZ Connect und bei jedem Tastendruck. Ausgeschaltete Controller warten auf „Jetzt verbinden“. Switch-2-Controller verbinden sich auch mit der SYNC-Taste."] =
            "S'applique au démarrage de Windows et de SKZ Connect et à chaque appui sur un bouton. Les manettes désactivées ici attendent « Connecter maintenant ». Les manettes Switch 2 se connectent aussi avec le bouton SYNC.",
        ["Jetzt verbinden"] =
            "Connecter maintenant",
        ["Kein ähnliches Programm läuft"] =
            "Aucun programme similaire en cours",
        ["DS4Windows, BetterJoy, reWASD und andere machen aus demselben Controller ebenfalls einen virtuellen. Dann erscheint er doppelt."] =
            "DS4Windows, BetterJoy, reWASD et d'autres transforment aussi la même manette en manette virtuelle. Elle apparaît alors en double.",
        ["Ähnliche Programme"] =
            "Programmes similaires",
        ["Vor ähnlichen Programmen warnen"] =
            "Avertir des programmes similaires",
        ["Meldung, sobald eines davon neben SKZ Connect läuft."] =
            "Notification dès que l'un d'eux tourne à côté de SKZ Connect.",
        ["Virtueller DualShock 4 von SKZ Connect."] =
            "DualShock 4 virtuelle de SKZ Connect.",
        ["Virtueller Xbox-360-Controller von SKZ Connect."] =
            "Manette Xbox 360 virtuelle de SKZ Connect.",
        ["Windows und Steam kennen diesen Controller nicht."] =
            "Windows et Steam ne connaissent pas cette manette.",
        ["Am Kabel kennt ihn nur Steam, und das nicht überall."] =
            "En filaire, seul Steam la connaît, et pas partout.",
        ["Steam ist nicht installiert, viele Spiele sähen das Original nicht."] =
            "Steam n'est pas installé, beaucoup de jeux ne verraient pas l'originale.",
        ["Eigene Belegung und Werte wirken nur so."] =
            "Les affectations et valeurs personnalisées ne fonctionnent qu'ainsi.",
        ["Original-Controller. SKZ Connect verwaltet ihn nur."] =
            "Manette d'origine. SKZ Connect ne fait que la gérer.",
        ["Doppelt: das Original zusätzlich zum virtuellen Controller."] =
            "En double : l'originale en plus de la manette virtuelle.",
        ["Virtueller Controller eines anderen Programms."] =
            "Manette virtuelle d'un autre programme.",
        ["Wird von SKZ Connect nicht verwaltet."] =
            "Non gérée par SKZ Connect.",
        ["Ein Controller erscheint doppelt"] =
            "Une manette apparaît en double",
        ["Mehrere Controller erscheinen doppelt"] =
            "Plusieurs manettes apparaissent en double",
        ["Kein Controller erscheint doppelt"] =
            "Aucune manette n'apparaît en double",
        ["Jetzt am Controller eine Taste drücken (eine Minute lang)"] =
            "Appuyez maintenant sur un bouton de la manette (pendant une minute)",
        ["Verbindet sich von selbst"] =
            "Se connecte d'elle-même",
        ["Wartet auf „Jetzt verbinden“"] =
            "Attend « Connecter maintenant »",
        ["Spiele sehen jetzt den Original-Controller."] =
            "Les jeux voient maintenant la manette d'origine.",
        ["Spiele sehen jetzt den virtuellen Controller."] =
            "Les jeux voient maintenant la manette virtuelle.",
        ["Spiele sehen jetzt den virtuellen Controller, damit eigene Belegung und Werte wirken."] =
            "Les jeux voient maintenant la manette virtuelle afin que vos affectations et valeurs s'appliquent.",
        ["Original-Controller nicht versteckt (Fehler, Details im Protokoll). Nachholen: Seite „Was sehen Spiele?“ → „Beheben“."] =
            "Manette d'origine non masquée (erreur, détails dans le journal). Pour plus tard : page « Que voient les jeux ? » → « Corriger ».",
        ["Doppelt angezeigt?"] = "Affiché en double ?",
        ["Versteckt den Original-Controller vor Steam und Spielen (HidHide) – sie sehen dann nur den virtuellen Controller."] =
            "Masque la manette d'origine à Steam et aux jeux (HidHide) – ils ne voient alors que la manette virtuelle.",
        ["bereit (auf den Tisch legen)"] = "prêt (posez-le sur la table)",
        ["amiibo-Abbild (*.bin)|*.bin"] = "Image amiibo (*.bin)|*.bin",
        ["Controller-Profil (*.ncprofile.json)|*.ncprofile.json|JSON (*.json)|*.json"] = "Profil de manette (*.ncprofile.json)|*.ncprofile.json|JSON (*.json)|*.json",
        ["Programme (*.exe)|*.exe"] = "Programmes (*.exe)|*.exe",
        ["Kein Controller verbunden\n\n" +
         "Switch-2-Controller: kurz die SYNC-Taste drücken – danach reicht ein beliebiger Tastendruck.\n" +
         "Switch-1-, NSO- und Wii-Controller: SYNC-Taste drücken, dann auf die Meldung klicken.\n" +
         "Oder hier gezielt suchen und koppeln:"] =
            "Aucune manette connectée\n\n" +
            "Manettes Switch 2 : appuyez brièvement sur le bouton SYNC – ensuite une pression suffit.\n" +
            "Manettes Switch 1, NSO et Wii : appuyez sur le bouton SYNC, puis cliquez sur la notification.\n" +
            "Ou cherchez et appairez directement ici :",
        ["Controller suchen …"] = "Chercher des manettes …",
        ["Kein Controller verbunden"] = "Aucune manette connectée",
        ["Controller von Switch 1, NSO, Wii, PlayStation und Xbox über Bluetooth suchen und koppeln."] =
            "Chercher et appairer en Bluetooth des manettes Switch 1, NSO, Wii, PlayStation et Xbox.",
        ["Controller im Hintergrund suchen"] = "Chercher des manettes en arrière-plan",
        ["Nach SYNC koppelt SKZ Connect bekannte Controller von selbst. Neue meldet es nur – ein Klick " +
         "auf die Meldung öffnet das Koppeln. Gesucht wird nur, solange niemand spielt."] =
            "Après SYNC, SKZ Connect appaire lui-même les manettes connues. Les nouvelles sont seulement signalées : un clic sur le message ouvre l'appairage. La recherche n'a lieu que lorsque personne ne joue.",
        ["Neuer Controller gefunden"] = "Nouvelle manette trouvée",
        ["Ein neuer Controller ist im Kopplungsmodus. Zum Koppeln hier klicken."] = "Une nouvelle manette est en mode appairage. Cliquez ici pour l'appairer.",
        ["Original-Controller bleiben versteckt (abgebrochen oder Fehler, Details im Protokoll). Zum Freigeben " +
         "„Original-Controller verstecken“ ein- und wieder ausschalten."] =
            "Les manettes d'origine restent masquées (annulé ou erreur, détails dans le journal). Pour les libérer, activez puis désactivez « Masquer les manettes d'origine ».",
        ["Gezielt suchen"] = "Recherche ciblée",
        ["Sucht eine Minute lang nach Controllern im Kopplungsmodus."] = "Cherche des manettes en mode appairage pendant une minute.",
        ["Controller koppeln …"] = "Appairer une manette …",
        ["Controller koppeln"] = "Appairer une manette",
        ["Linken Joy-Con umbenennen …"] = "Renommer le Joy-Con gauche …",
        ["Rechten Joy-Con umbenennen …"] = "Renommer le Joy-Con droit …",
        ["Controller umbenennen"] = "Renommer la manette",
        ["Spielerplatz"] = "Place du joueur",
        ["SKZ Connect aktualisieren"] = "Mettre à jour SKZ Connect",
        ["HidHide aktualisieren"] = "Mettre à jour HidHide",
        ["HidHide-Update verfügbar"] = "Mise à jour HidHide disponible",
        ["HidHide aktuell halten"] = "Garder HidHide à jour",
        ["Beim Start nach einer neuen HidHide-Version suchen. Installiert wird nur nach Rückfrage (geprüfter Download vom Hersteller, Neustart nötig)."] =
            "Rechercher une nouvelle version de HidHide au démarrage. Installation seulement après confirmation (téléchargement vérifié de l'éditeur, redémarrage requis).",
        ["Lizenzen Dritter"] = "Licences tierces",
        ["Open-Source-Software und übernommener Code in SKZ Connect – mit Lizenzen und Copyright-Vermerken."] =
            "Logiciels open source et code repris dans SKZ Connect – avec leurs licences et mentions de copyright.",
        ["Der Download hat nicht geklappt oder die Datei war fehlerhaft. Die Release-Seite im Browser öffnen?"] =
            "Le téléchargement a échoué ou le fichier était défectueux. Ouvrir la page de la version dans le navigateur ?",
        ["Alle Controller trennen"] = "Déconnecter toutes les manettes",
        ["Sticks kalibrieren"] = "Étalonner les sticks",
        ["Kalibrieren …"] = "Étalonner …",
        ["Gegen Drift oder zu kleinen Ausschlag: Mitte und Rand neu messen. Wird nur in SKZ Connect gespeichert, der Controller bleibt unverändert."] =
            "Contre la dérive ou une course trop courte : mesurer à nouveau le centre et le bord. Enregistré seulement dans SKZ Connect, la manette reste inchangée.",
        ["Linker Stick"] = "Stick gauche",
        ["Rechter Stick"] = "Stick droit",
        ["Stick"] = "Stick",
        ["L-Stick"] = "Stick L",
        ["R-Stick"] = "Stick R",
        ["Stick (linker Joy-Con)"] = "Stick (Joy-Con gauche)",
        ["Stick (rechter Joy-Con)"] = "Stick (Joy-Con droit)",
        ["Neu messen"] = "Mesurer à nouveau",
        ["Werkswerte"] = "Valeurs d'usine",
        ["Der Punkt zeigt, wo der Stick gerade steht. Steht er losgelassen nicht in der Mitte oder erreicht er den Kreis nicht, auf „Neu messen“ klicken."] =
            "Le point indique où se trouve le stick. S'il n'est pas centré une fois relâché ou n'atteint pas le cercle, cliquez sur « Mesurer à nouveau ».",
        ["Gilt gerade: eigene Kalibrierung."] = "Actuellement utilisé : étalonnage propre.",
        ["Gilt gerade: Werkswerte des Controllers."] = "Actuellement utilisé : valeurs d'usine de la manette.",
        ["1/2 – Stick loslassen und den Controller ruhig halten …"] = "1/2 – relâchez le stick et tenez la manette immobile …",
        ["2/2 – Stick bis zum Anschlag drücken und langsam ein- bis zweimal im Kreis drehen."] =
            "2/2 – poussez le stick à fond et tournez-le lentement en cercle une à deux fois.",
        ["Fertig. „Übernehmen“ speichert die neue Kalibrierung für diesen Controller."] = "Terminé. « Appliquer » enregistre le nouvel étalonnage pour cette manette.",
        ["Der Stick hat den Rand nicht erreicht. Bitte bis zum Anschlag drücken und erneut messen."] =
            "Le stick n'a pas atteint le bord. Poussez-le à fond et mesurez à nouveau.",
        ["Übernommen ✓ – gilt ab sofort."] = "Appliqué ✓ – actif dès maintenant.",
        ["Werkswerte des Controllers gelten wieder."] = "Les valeurs d'usine de la manette s'appliquent à nouveau.",
        ["Gyro einrichten"] = "Configurer le gyroscope",
        ["Einrichten …"] = "Configurer …",
        ["Zielen per Bewegung einrichten"] = "Configurer la visée par mouvement",
        ["Schritt für Schritt: Nullpunkt, wann der Gyro zielt, Empfindlichkeit – mit Vorschau."] =
            "Pas à pas : point zéro, quand le gyro vise, sensibilité – avec aperçu.",
        ["1  Nullpunkt"] = "1  Point zéro",
        ["Controller flach auf den Tisch legen, nicht berühren – verhindert, dass das Ziel von selbst wandert."] =
            "Posez la manette à plat sur la table sans la toucher – empêche la visée de dériver toute seule.",
        ["Nullpunkt messen"] = "Mesurer le point zéro",
        ["Der Controller hat sich bewegt – bitte flach hinlegen und erneut versuchen."] = "La manette a bougé – posez-la à plat et réessayez.",
        ["Nullpunkt gemessen ✓"] = "Point zéro mesuré ✓",
        ["2  Wann zielt der Gyro?"] = "2  Quand le gyro vise-t-il ?",
        ["Nur per Taste"] = "Bouton uniquement",
        ["Beim Zielen (ZL/LT)"] = "En visant (ZL/LT)",
        ["„Beim Zielen“: nur solange ZL (linker Trigger) gehalten wird – wie in vielen Shootern."] =
            "« En visant » : seulement tant que ZL (gâchette gauche) est maintenu – comme dans beaucoup de jeux de tir.",
        ["3  Empfindlichkeit"] = "3  Sensibilité",
        ["Voller Ausschlag ab"] = "Déflexion complète à partir de",
        ["Kleinerer Wert bei „Voller Ausschlag ab“ = empfindlicher. „Mindestausschlag“ überwindet die Totzone des Spiels."] =
            "Une valeur plus petite à « Déflexion complète à partir de » = plus sensible. « Déflexion minimale » dépasse la zone morte du jeu.",
        ["Mitte"] = "Centre",
        ["Vorschau: Fadenkreuz folgt dem Controller (unabhängig von Schritt 2)."] = "Aperçu : le réticule suit la manette (indépendamment de l'étape 2).",
        ["Keine Bewegungsdaten"] = "Aucune donnée de mouvement",
        ["Controller gekoppelt"] = "Manette appairée",
        ["Joy-Con, Pro Controller, NES/SNES/N64/Mega Drive: SYNC-Taste drücken, bis die Lichter laufen.\n" +
         "Wii-Fernbedienung: Batteriefach öffnen und die rote SYNC-Taste drücken.\n" +
         "Wii U Pro Controller: die SYNC-Taste auf der Unterseite drücken.\n" +
         "Danach verbindet sich der Controller künftig per Tastendruck."] =
            "Joy-Con, Pro Controller, NES/SNES/N64/Mega Drive : appuyez sur le bouton SYNC jusqu'à ce que les lumières défilent.\n" +
            "Télécommande Wii : ouvrez le compartiment à piles et appuyez sur le bouton SYNC rouge.\n" +
            "Wii U Pro Controller : appuyez sur le bouton SYNC en dessous.\n" +
            "Ensuite, la manette se connecte d'une pression.",
        ["Suche … SYNC-Taste drücken (Xbox: Kopplungstaste oben halten, PlayStation: PS + Teilen/Create halten)."] =
            "Recherche … appuyez sur le bouton SYNC (Xbox : maintenez le bouton d'appairage du dessus ; PlayStation : maintenez PS + Share/Create).",
        ["Kein Controller im Kopplungsmodus gefunden. SYNC-Taste drücken und erneut versuchen."] =
            "Aucune manette en mode appairage trouvée. Appuyez sur SYNC et réessayez.",
        ["Darstellung:"] = "Apparence :",
        ["Dunkel"] = "Sombre",
        ["Hell"] = "Clair",
        ["Wie Windows"] = "Comme Windows",
        ["Mica-Effekt in der Titelleiste (ab Windows 11)"] = "Effet Mica dans la barre de titre (Windows 11 et ultérieur)",

        // ---------- Fehlerfälle und Hinweise ----------
        ["Bluetooth ist ausgeschaltet."] = "Le Bluetooth est désactivé.",
        ["Dieser Bluetooth-Adapter unterstützt kein Bluetooth LE."] = "Cet adaptateur Bluetooth ne prend pas en charge Bluetooth LE.",
        ["Bluetooth-Suche konnte nicht starten."] = "La recherche Bluetooth n'a pas pu démarrer.",
        ["Bluetooth in den Windows-Einstellungen einschalten."] = "Activez le Bluetooth dans les paramètres Windows.",
        ["Controller per USB funktionieren weiterhin."] = "Les manettes en USB continuent de fonctionner.",
        ["Für Switch-2-Controller wird ein Adapter mit Bluetooth 4.0 oder neuer gebraucht."] = "Les manettes Switch 2 nécessitent un adaptateur Bluetooth 4.0 ou plus récent.",
        ["Andere Controller und USB funktionieren weiterhin."] = "Les autres manettes et l'USB continuent de fonctionner.",
        ["Bluetooth-Adapter (z. B. USB-Stick) einstecken bzw. Bluetooth in Windows aktivieren."] =
            "Branchez un adaptateur Bluetooth (p. ex. une clé USB) ou activez le Bluetooth dans Windows.",
        ["Bluetooth ist bereit – Controller können verbunden werden."] = "Le Bluetooth est prêt – des manettes peuvent être connectées.",
        ["Bluetooth-Einstellungen öffnen"] = "Ouvrir les paramètres Bluetooth",
        ["ViGEmBus-Treiber fehlt – ohne ihn kann kein virtueller Controller erzeugt werden."] =
            "Pilote ViGEmBus manquant – sans lui aucune manette virtuelle ne peut être créée.",
        ["Bitte das Setup erneut ausführen."] = "Relancez l'installation.",
        ["Das Programm schließen oder in Steam die Nintendo-Unterstützung abschalten."] =
            "Fermez ce programme ou désactivez la prise en charge Nintendo dans Steam.",
        ["Erst einen anderen trennen."] = "Déconnectez d'abord une autre manette.",
        ["Tipp: Bluetooth-Stick per Verlängerung näher an den Controller, weg von USB-3-Anschlüssen und Funkkopfhörern."] =
            "Astuce : rapprochez la clé Bluetooth de la manette avec une rallonge, loin des ports USB 3 et des casques sans fil.",
        ["Controller mit dem PC gekoppelt – ab jetzt reicht ein Tastendruck."] = "Manette appairée au PC – désormais une pression suffit.",
        ["Hinweis: Um ihn wieder an der Switch 2 zu nutzen, dort einmal kurz SYNC drücken."] =
            "Remarque : pour l'utiliser à nouveau sur Switch 2, appuyez une fois brièvement sur SYNC sur la console.",
        ["Dieser Bluetooth-Adapter unterstützt kein Bluetooth LE"] = "Cet adaptateur Bluetooth ne prend pas en charge Bluetooth LE",
        ["Erst IR-Kamera bzw. Ring-Con ausschalten (sie nutzen denselben Zusatzprozessor wie der NFC-Leser)."] =
            "Désactivez d'abord la caméra IR ou le Ring-Con (ils utilisent le même coprocesseur que le lecteur NFC).",
        ["Erst die IR-Kamera schließen (Ring-Con und IR-Kamera nutzen denselben Zusatzprozessor)."] =
            "Fermez d'abord la caméra IR (le Ring-Con et la caméra IR utilisent le même coprocesseur).",
        ["Erst den Ring-Con ausschalten (Ring-Con und IR-Kamera nutzen denselben Zusatzprozessor)."] =
            "Désactivez d'abord le Ring-Con (le Ring-Con et la caméra IR utilisent le même coprocesseur).",
        ["amiibo zu früh entfernt"] = "amiibo retiré trop tôt",
        ["MCU startet nicht"] = "le coprocesseur ne démarre pas",
        ["NFC-Modus nicht aktiv"] = "mode NFC inactif",
        ["Kopplung fehlgeschlagen – Details im Protokoll."] = "Appairage échoué – détails dans le journal.",

        // ---------- Kopplungsdaten (Switch-SD-Karte, anderer PC) ----------
        ["Kopplungsdaten"] = "Données d'appairage",
        ["Kopplungen übernehmen oder weitergeben"] = "Reprendre ou partager des appairages",
        ["Kopplungsdaten von der Switch übernehmen"] = "Reprendre les données d'appairage de la Switch",
        ["Von der Switch-SD-Karte (Bluepick_RCM/hekate) oder von einem anderen PC übernehmen, oder für einen anderen PC exportieren."] =
            "Reprendre depuis la carte SD de la Switch (Bluepick_RCM/hekate) ou d'un autre PC, ou exporter pour un autre PC.",
        ["Bei Switch-SD-Karte nachfragen"] = "Proposer lorsqu'une carte SD de Switch est insérée",
        ["Steckt eine SD-Karte der Switch im PC (Kartenleser oder hekate „USB Tools“), bietet SKZ Connect die Übernahme an. Die Karte wird nur gelesen."] =
            "Quand une carte SD de Switch est dans le PC (lecteur de carte ou hekate « USB Tools »), SKZ Connect propose la reprise. La carte est seulement lue.",
        ["Switch-SD-Karte erkannt"] = "Carte SD de Switch détectée",
        ["Kopplungsdaten der Controller gefunden – klicken, um sie anzusehen und zu übernehmen."] =
            "Données d'appairage de manettes trouvées – cliquez pour les voir et les reprendre.",
        ["Klicken, um Kopplungsdaten der Controller zu übernehmen."] = "Cliquez pour reprendre les données d'appairage des manettes.",
        ["Controller-Kopplungen von der Switch-SD-Karte oder von einem anderen PC übernehmen – oder für einen anderen PC exportieren. Es werden nur Einstellungen von SKZ Connect geändert; Windows und der Bluetooth-Adapter bleiben unverändert."] =
            "Reprenez les appairages de manettes depuis la carte SD de la Switch ou d'un autre PC – ou exportez-les pour un autre PC. Seuls les paramètres de SKZ Connect sont modifiés ; Windows et l'adaptateur Bluetooth restent inchangés.",
        ["Spieler-Reihenfolge – Spieler 1 ist für Windows, Steam und Spiele der erste Controller. Mit ‹ › umsortieren."] =
            "Ordre des joueurs – le joueur 1 est la première manette pour Windows, Steam et les jeux. Réordonnez avec ‹ ›.",
        ["Von der Switch-SD-Karte"] = "Depuis la carte SD de la Switch",
        ["Mit Bluepick_RCM oder hekate erstellte Kopplungsdaten (switchroot/joycon_mac.ini)"] =
            "Données d'appairage créées avec Bluepick_RCM ou hekate (switchroot/joycon_mac.ini)",
        ["Einlesen …"] = "Lire …",
        ["Von einem anderen PC"] = "D'un autre PC",
        ["Mit SKZ Connect exportierte Datei (*.skzpair)"] = "Fichier exporté par SKZ Connect (*.skzpair)",
        ["Datei öffnen …"] = "Ouvrir un fichier …",
        ["Inhalt"] = "Contenu",
        ["Weitergeben und sichern"] = "Partager et sauvegarder",
        ["Für einen anderen PC exportieren"] = "Exporter pour un autre PC",
        ["Bekannte Controller und Einstellungen je Controller, optional mit Passwort"] =
            "Manettes connues et paramètres par manette, éventuellement avec mot de passe",
        ["Sicherung wiederherstellen"] = "Restaurer une sauvegarde",
        ["Vor jedem „Übernehmen“ wird automatisch eine Sicherung angelegt"] = "Une sauvegarde est créée automatiquement avant chaque « Appliquer »",
        ["Wiederherstellen …"] = "Restaurer …",
        ["Bluetooth-Adapter dieses PCs"] = "Adaptateur Bluetooth de ce PC",
        ["wird ermittelt …"] = "détection …",
        ["nicht gefunden"] = "introuvable",
        ["Quelle wählen: Switch-SD-Karte (mit Bluepick_RCM oder hekate erstellte Kopplungsdaten) oder eine Datei von einem anderen PC."] =
            "Choisissez une source : carte SD de Switch (données d'appairage créées avec Bluepick_RCM ou hekate) ou un fichier d'un autre PC.",
        ["Keine Switch-SD-Karte gefunden. SD-Karte in den Kartenleser stecken oder die Switch per hekate („USB Tools“ → „SD Card“) als Laufwerk verbinden.\n\nOrdner selbst auswählen?"] =
            "Aucune carte SD de Switch trouvée. Insérez la carte SD dans un lecteur ou connectez la Switch comme lecteur via hekate (« USB Tools » → « SD Card »).\n\nChoisir le dossier vous-même ?",
        ["Stammordner der Switch-SD-Karte wählen"] = "Choisir le dossier racine de la carte SD de Switch",
        ["Switch-SD-Karte:"] = "Carte SD de Switch :",
        ["Auf der Karte liegen keine Kopplungsdaten (switchroot/joycon_mac.ini)."] = "La carte ne contient pas de données d'appairage (switchroot/joycon_mac.ini).",
        ["So erstellst du sie: Joy-Con an die Switch stecken, Bluepick_RCM starten und „Dump Joy-Con BT pairing → SD“ (oder FULL AUTO) wählen. Alternativ in hekate: Nyx → Konsole → „Dump Joy-Con BT“."] =
            "Pour les créer : connectez les Joy-Con à la Switch, lancez Bluepick_RCM et choisissez « Dump Joy-Con BT pairing → SD » (ou FULL AUTO). Sinon dans hekate : Nyx → Console → « Dump Joy-Con BT ».",
        ["Gefunden wurde eine Bluepick-Sicherung des Bluetooth-Speichers (8000000000000050.bin). Sie ist ein Switch-Speicherabbild und kann hier nicht ausgewertet werden."] =
            "Une sauvegarde Bluepick de la mémoire Bluetooth (8000000000000050.bin) a été trouvée. C'est une image mémoire de la Switch et elle ne peut pas être exploitée ici.",
        ["Bluetooth-Adresse der Switch:"] = "Adresse Bluetooth de la Switch :",
        ["Gefundene Controller:"] = "Manettes trouvées :",
        ["mit der Switch gekoppelt"] = "appairée à la Switch",
        ["zuletzt mit einem anderen Gerät gekoppelt (nicht der Switch)"] = "dernier appairage avec un autre appareil (pas la Switch)",
        ["Joy-Con (L)"] = "Joy-Con (G)",
        ["Joy-Con (R)"] = "Joy-Con (D)",
        ["HORI-Controller (links)"] = "Manette HORI (gauche)",
        ["HORI-Controller (rechts)"] = "Manette HORI (droite)",
        ["Hinweis: Pro Controller stehen nur im Bluetooth-Speicher der Switch (8000000000000050.bin); dieses Speicherabbild kann SKZ Connect nicht auswerten."] =
            "Remarque : les Pro Controller ne figurent que dans la mémoire Bluetooth de la Switch (8000000000000050.bin) ; SKZ Connect ne peut pas exploiter cette image mémoire.",
        ["Was diese Daten können – und was nicht:"] = "Ce que ces données permettent – et ce qu'elles ne permettent pas :",
        ["Die Daten zeigen, welche Controller mit deiner Switch gekoppelt sind und an welche Bluetooth-Adresse sie gebunden sind."] =
            "Les données montrent quelles manettes sont appairées à votre Switch et à quelle adresse Bluetooth elles sont liées.",
        ["Ein Switch-1-Controller verbindet sich auf Tastendruck nur mit dem Gerät, dessen Adresse er gespeichert hat – hier mit der Switch. Der Bluetooth-Adapter des PCs hat eine andere Adresse, deshalb kann Windows diese Kopplung nicht einfach weiterverwenden."] =
            "Une manette Switch 1 ne se reconnecte d'une pression qu'à l'appareil dont elle a mémorisé l'adresse – ici la Switch. L'adaptateur Bluetooth du PC a une autre adresse, Windows ne peut donc pas réutiliser cet appairage.",
        ["Die Adresse des PC-Adapters zu ändern, unterstützt SKZ Connect bewusst nicht (herstellerabhängig, riskant und nicht vorgesehen)."] =
            "SKZ Connect ne prend volontairement pas en charge le changement d'adresse de l'adaptateur du PC (dépend du fabricant, risqué et non prévu).",
        ["Windows bietet keinen offiziellen Weg, fremde Kopplungsschlüssel einzutragen: Sie liegen in einem Teil der Registrierung, auf den nur das System zugreifen darf. SKZ Connect ändert dort nichts."] =
            "Windows n'offre aucun moyen officiel d'ajouter des clés d'appairage étrangères : elles se trouvent dans une partie du registre réservée au système. SKZ Connect n'y change rien.",
        ["So klappt der Wechsel am einfachsten: am PC den Controller einmal über „Controller koppeln“ per SYNC-Taste koppeln. Zurück an der Switch die Joy-Con an die Konsole stecken bzw. den Pro Controller per USB-Kabel anschließen – dann sind sie ohne Menü wieder mit der Switch gekoppelt."] =
            "Le plus simple pour changer : sur le PC, appairez la manette une fois avec le bouton SYNC via « Appairer une manette ». De retour sur la Switch, connectez les Joy-Con à la console ou branchez le Pro Controller en USB – ils sont de nouveau appairés sans menu.",
        ["„Übernehmen“ merkt sich diese Controller in SKZ Connect (Liste bekannter Controller, Zuordnung zur Switch). Kopplungsschlüssel werden nicht gespeichert."] =
            "« Appliquer » mémorise ces manettes dans SKZ Connect (liste des manettes connues, association à la Switch). Les clés d'appairage ne sont pas enregistrées.",
        ["SKZ-Connect-Kopplungsdaten"] = "Données d'appairage SKZ Connect",
        ["Kopplungsdaten von einem anderen PC öffnen"] = "Ouvrir des données d'appairage d'un autre PC",
        ["Die Datei ist zu groß."] = "Le fichier est trop volumineux.",
        ["Keine Kopplungsdaten-Datei."] = "Pas un fichier de données d'appairage.",
        ["Die Datei stammt von einer neueren SKZ-Connect-Version."] = "Le fichier provient d'une version plus récente de SKZ-Connect.",
        ["Die Datei ist mit einem Passwort geschützt."] = "Le fichier est protégé par un mot de passe.",
        ["Falsches Passwort oder die Datei wurde verändert."] = "Mot de passe incorrect ou fichier modifié.",
        ["Die Datei ist beschädigt."] = "Le fichier est endommagé.",
        ["Datei von:"] = "Fichier de :",
        ["Bluetooth-Adapter dort:"] = "Adaptateur Bluetooth là-bas :",
        ["Bluetooth-Adapter hier:"] = "Adaptateur Bluetooth ici :",
        ["gekoppelt mit der Switch"] = "appairée à la Switch",
        ["gekoppelt mit dem anderen PC"] = "appairée à l'autre PC",
        ["Weitere Einstellungen je Controller:"] = "Autres paramètres par manette :",
        ["Was du erwarten kannst:"] = "À quoi vous attendre :",
        ["Gleiche Adapter-Adresse (z. B. derselbe USB-Bluetooth-Stick umgesteckt): Switch-2-Controller verbinden sich hier auf Tastendruck wie am anderen PC."] =
            "Même adresse d'adaptateur (p. ex. la même clé USB Bluetooth rebranchée) : les manettes Switch 2 se connectent ici d'une pression comme sur l'autre PC.",
        ["Switch-1-Controller (Pro Controller, Joy-Con) brauchen zusätzlich die Kopplung in Windows. Die kann SKZ Connect nicht übertragen – einmal per SYNC-Taste koppeln."] =
            "Les manettes Switch 1 (Pro Controller, Joy-Con) ont en plus besoin de l'appairage dans Windows. SKZ Connect ne peut pas le transférer – appairez une fois avec le bouton SYNC.",
        ["Anderer Bluetooth-Adapter: Controller verbinden sich auf Tastendruck nur mit dem Gerät, mit dem sie zuletzt gekoppelt wurden. Hier einmal SYNC drücken – danach verbinden sie sich mit diesem PC (am anderen PC dann wieder per SYNC)."] =
            "Autre adaptateur Bluetooth : les manettes ne se reconnectent d'une pression qu'à l'appareil auquel elles ont été appairées en dernier. Appuyez une fois sur SYNC ici – ensuite elles se connectent à ce PC (sur l'autre PC, utilisez SYNC à nouveau).",
        ["Tipp: Wer denselben USB-Bluetooth-Stick zwischen den PCs umsteckt, nimmt die Adresse mit – Switch-2-Controller verbinden sich dann an beiden PCs ohne SYNC."] =
            "Astuce : qui rebranche la même clé USB Bluetooth entre les PC emporte l'adresse – les manettes Switch 2 se connectent alors sur les deux PC sans SYNC.",
        ["Übernommen werden die Einstellungen je Controller (Joy-Con einzeln/hochkant, Gyro-Kalibrierung) und die Liste bekannter Controller."] =
            "Sont repris les paramètres par manette (Joy-Con seul/vertical, étalonnage du gyroscope) et la liste des manettes connues.",
        ["Die Datei enthält Kopplungsschlüssel. Windows bietet keinen offiziellen Weg, sie einzutragen – SKZ Connect übernimmt sie deshalb nicht."] =
            "Le fichier contient des clés d'appairage. Windows n'offre aucun moyen officiel de les ajouter – SKZ Connect ne les reprend donc pas.",
        ["„Übernehmen“ ergänzt die Controller-Listen und Einstellungen von SKZ Connect (nichts wird gelöscht). Vorher wird eine Sicherung angelegt."] =
            "« Appliquer » complète les listes de manettes et les paramètres de SKZ Connect (rien n'est supprimé). Une sauvegarde est créée avant.",
        ["Kopplungsdaten in SKZ Connect übernehmen? Vorher wird eine Sicherung der Einstellungen angelegt."] =
            "Reprendre les données d'appairage dans SKZ Connect ? Une sauvegarde des paramètres est créée avant.",
        ["Nichts zu ändern – diese Daten sind schon übernommen."] = "Rien à changer – ces données ont déjà été reprises.",
        ["Übernommen. Die Sicherung lässt sich hier über „Sicherung wiederherstellen“ zurückholen."] =
            "Terminé. La sauvegarde peut être restaurée ici via « Restaurer une sauvegarde ».",
        ["Sicherung der Einstellungen"] = "Sauvegarde des paramètres",
        ["Die Sicherung ist beschädigt und wurde nicht übernommen."] = "La sauvegarde est endommagée et n'a pas été appliquée.",
        ["Alle Einstellungen durch diese Sicherung ersetzen?"] = "Remplacer tous les paramètres par cette sauvegarde ?",
        ["Sicherung wiederhergestellt."] = "Sauvegarde restaurée.",
        ["Kopplungsdaten für einen anderen PC speichern"] = "Enregistrer les données d'appairage pour un autre PC",
        ["Gespeichert. Die Datei am anderen PC in SKZ Connect unter „Joy-Con, Wii & PlayStation“ → „Kopplungsdaten“ → „Von einem anderen PC“ öffnen."] =
            "Enregistré. Sur l'autre PC, ouvrez le fichier dans SKZ Connect sous « Joy-Con, Wii et PlayStation » → « Données d'appairage » → « D'un autre PC ».",
        ["Kopplungsdaten exportieren"] = "Exporter les données d'appairage",
        ["Passwort eingeben"] = "Saisir le mot de passe",
        ["Passwort (optional). Ohne Passwort steht der Inhalt lesbar in der Datei. Mit Kopplungsschlüsseln ist ein Passwort Pflicht."] =
            "Mot de passe (facultatif). Sans mot de passe, le contenu est lisible dans le fichier. Avec des clés d'appairage, le mot de passe est obligatoire.",
        ["Passwort"] = "Mot de passe",
        ["Passwort wiederholen"] = "Répéter le mot de passe",
        ["Kopplungsschlüssel der Switch-Controller mitnehmen"] = "Inclure les clés d'appairage des manettes Switch",
        ["Kopplungsschlüssel mitnehmen (erst Switch-SD-Karte einlesen)"] = "Inclure les clés d'appairage (lire d'abord une carte SD de Switch)",
        ["Die Passwörter stimmen nicht überein."] = "Les mots de passe ne correspondent pas.",
        ["Mit Schlüsseln: Passwort mit mindestens 8 Zeichen."] = "Avec les clés : mot de passe d'au moins 8 caractères.",
        ["Mindestens 8 Zeichen."] = "Au moins 8 caractères.",
        ["Ohne Passwort."] = "Sans mot de passe.",
    };

    /// <summary>Meldungen mit Platzhaltern (Französisch).</summary>
    private static readonly (Regex Pattern, Func<Match, string> Replace)[] PatternsFr =
    [
        (Re(@"^Allgemeiner Wert \((?<v>.+)\) – Regler verschieben für einen eigenen$"), m => $"Valeur générale ({m.Groups["v"]}) – déplacez le curseur pour une valeur propre"),
        (Re(@"^Eigener Wert · allgemein: (?<v>.+)$"), m => $"Valeur propre · générale : {m.Groups["v"]}"),
        (Re(@"^Spieler (?<n>\d+)  ·  (?<k>.+?)(?<rest>(  ·  .*)?)$"), m => $"Joueur {m.Groups["n"]}  ·  {N(m, "k")}{T(m.Groups["rest"].Value)}"),
        (Re(@"^  ·  Gyro-Maus(?<r>.*)$"), m => "  ·  Souris gyro" + T(m.Groups["r"].Value)),
        (Re(@"^  ·  Gyro-Stick$"), _ => "  ·  Stick gyro"),
        (Re(@"^Spieler (?<n>\d+) · (?<k>.+?) (?<b>\d+ %.*)?$"), m => $"Joueur {m.Groups["n"]} · {N(m, "k")} {m.Groups["b"]}"),
        (Re(@"^(?<k>.+) verbunden \(Spieler (?<n>\d+)\)$"), m => $"{N(m, "k")} connectée (joueur {m.Groups["n"]})"),
        (Re(@"^Spieler (?<n>\d+) – tauschen mit (?<k>.+)$"), m => $"Joueur {m.Groups["n"]} – échanger avec {N(m, "k")}"),
        (Re(@"^Spieler (?<n>\d+) – frei$"), m => $"Joueur {m.Groups["n"]} – libre"),
        (Re(@"^Spieler (?<n>\d+)$"), m => $"Joueur {m.Groups["n"]}"),
        (Re(@"^Xbox 360 · Platz (?<n>\d+)$"), m => $"Xbox 360 · place {m.Groups["n"]}"),
        (Re(@"^Xbox · Platz (?<n>\d+) · nativ$"), m => $"Xbox · place {m.Groups["n"]} · natif"),
        (Re(@"^noch (?<n>\d+) s$"), m => $"encore {m.Groups["n"]} s"),
        (Re(@"^Fertig – (?<n>\d+) Controller verbunden$"), m => $"Terminé – {m.Groups["n"]} manette(s) connectée(s)"),
        (Re(@"^✓ (?<k>.+) verbunden – Spieler (?<n>\d+)$"), m => $"✓ {N(m, "k")} connectée – joueur {m.Groups["n"]}"),
        (Re(@"^Spieler (?<n>\d+)  ·  (?<v>.+)$"), m => $"Joueur {m.Groups["n"]}  ·  {m.Groups["v"]}"),
        (Re(@"^Gekoppelt: (?<k>.+) – verbindet gleich …$"), m => $"Appairée : {m.Groups["k"]} – connexion …"),
        (Re(@"^Ins Spiel wechseln … (?<n>\d+)$"), m => $"Passez au jeu … {m.Groups["n"]}"),
        (Re(@"^(?<k>.+) ist jetzt Spieler (?<n>\d+)$"), m => $"{N(m, "k")} est maintenant le joueur {m.Groups["n"]}"),
        (Re(@"^Spieler (?<a>\d+) und (?<b>\d+) getauscht$"), m => $"Joueurs {m.Groups["a"]} et {m.Groups["b"]} échangés"),
        (Re(@"^Name für (?<k>.+) \(leer = Standardname\):$"), m => $"Nom pour {N(m, "k")} (vide = nom par défaut) :"),
        (Re(@"^(?<k>.+) \(Joy-Con-Paar\)$"), m => $"{m.Groups["k"]} (paire Joy-Con)"),
        (Re(@"^Mitte (?<x>\d+) / (?<y>\d+) · Abweichung vom Kreis: vorher (?<a>\d+) %, neu (?<b>\d+) %$"),
            m => $"Centre {m.Groups["x"]} / {m.Groups["y"]} · écart par rapport au cercle : avant {m.Groups["a"]} %, maintenant {m.Groups["b"]} %"),
        (Re(@"^Joy-Con zusammengefasst \(Spieler (?<n>\d+)\)$"), m => $"Joy-Con combinés (joueur {m.Groups["n"]})"),
        (Re(@"^Joy-Con getrennt – (?<k>.+) ist jetzt Spieler (?<n>\d+)$"), m => $"Joy-Con séparé – {N(m, "k")} est maintenant le joueur {m.Groups["n"]}"),
        (Re(@"^Spieler (?<n>\d+): Akku (?<k>.+) fast leer \((?<p>\d+) %\) – bitte aufladen$"),
            m => $"Joueur {m.Groups["n"]} : batterie de {N(m, "k")} presque vide ({m.Groups["p"]} %) – chargez-la"),
        (Re(@"^Spieler (?<n>\d+): nach (?<m>\d+) min ohne Eingabe getrennt$"),
            m => $"Joueur {m.Groups["n"]} : déconnecté après {m.Groups["m"]} min sans action"),
        (Re(@"^Profil „(?<p>.+)“ aktiv$"), m => $"Profil « {ProfileName(m.Groups["p"].Value)} » actif"),
        (Re(@"^Profil: (?<p>.+)$"), m => $"Profil : {ProfileName(m.Groups["p"].Value)}"),
        (Re(@"^Profil „(?<p>.+)“ löschen\?$"), m => $"Supprimer le profil « {m.Groups["p"]} » ?"),
        (Re(@"^Profil „(?<p>.+)“ importiert(?<r>.*)$"), m => $"Profil « {m.Groups["p"]} » importé" + m.Groups["r"].Value.Replace("aktiv bei:", "actif avec :")),
        (Re(@"^⬇ Neue Version (?<v>.+) herunterladen …$"), m => $"⬇ Télécharger la nouvelle version {m.Groups["v"]} …"),
        (Re(@"^Version (?<v>.+) ist erschienen \(installiert: (?<i>.+)\)\. Klicken zum Herunterladen\.$"),
            m => $"La version {m.Groups["v"]} est disponible (installée : {m.Groups["i"]}). Cliquez pour télécharger."),
        (Re(@"^Version (?<v>.+) ist erschienen \(installiert: (?<i>.+)\)\. Klicken zum Installieren\.$"),
            m => $"La version {m.Groups["v"]} est disponible (installée : {m.Groups["i"]}). Cliquez pour installer."),
        (Re(@"^⬇ Auf Version (?<v>.+) aktualisieren …$"), m => $"⬇ Mettre à jour vers la version {m.Groups["v"]} …"),
        (Re(@"^Lade Version (?<v>.+) herunter …$"), m => $"Téléchargement de la version {m.Groups["v"]} …"),
        (Re(@"^HidHide (?<v>.+) ist erschienen \(installiert: (?<i>.+)\)\. Klicken zum Installieren\.$"),
            m => $"HidHide {m.Groups["v"]} est disponible (installée : {m.Groups["i"]}). Cliquez pour installer."),
        (Re(@"^Lade HidHide (?<v>.+) herunter …$"), m => $"Téléchargement de HidHide {m.Groups["v"]} …"),
        (Re(@"^HidHide (?<v>.+) herunterladen und installieren\? Das HidHide-Setup entfernt zuerst die alte Version und verlangt einen Neustart von Windows – bitte seinen Anweisungen folgen\. Windows fragt dabei nach Administratorrechten\. Danach versteckt SKZ Connect die Controller automatisch neu\.$"),
            m => $"Télécharger et installer HidHide {m.Groups["v"]} ? Le programme d'installation de HidHide supprime d'abord l'ancienne version et exige un redémarrage de Windows – suivez ses instructions. Windows demandera des droits d'administrateur. Ensuite, SKZ Connect masque à nouveau les manettes automatiquement."),
        (Re(@"^Version (?<v>.+) herunterladen und installieren\? SKZ Connect wird dafür kurz beendet und danach wieder gestartet\.(?<a> Windows fragt dabei nach Administratorrechten\.)?$"),
            m => $"Télécharger et installer la version {m.Groups["v"]} ? SKZ Connect se ferme brièvement puis redémarre." +
                 (m.Groups["a"].Success ? " Windows demandera des droits d'administrateur." : "")),
        (Re(@"^(?<t>.+) · (?<r>\d+) Berichte/s$"), m => $"{T(m.Groups["t"].Value)} · {m.Groups["r"]} rapports/s"),
        (Re(@"^(?<p>\d+ %)(?<v>  \(.*\))?  ⚡ lädt$"), m => $"{m.Groups["p"]}{m.Groups["v"]}  ⚡ en charge"),
        (Re(@"^Speichern fehlgeschlagen: (?<e>.*)$"), m => $"Échec de l'enregistrement : {m.Groups["e"]}"),
        (Re(@"^Lesen fehlgeschlagen: (?<e>.*)$"), m => $"Échec de la lecture : {m.Groups["e"]}"),
        (Re(@"^amiibo konnte nicht gelesen werden: (?<e>.*)$"), m => $"Impossible de lire l'amiibo : {T(m.Groups["e"].Value)}"),
        (Re(@"^Gekoppelt: (?<k>.+)\nDer Controller erscheint gleich in der Übersicht\.$"),
            m => $"Appairée : {m.Groups["k"]}\nLa manette apparaîtra bientôt dans la vue d'ensemble."),
        (Re(@"^Gekoppelt: (?<k>.+)$"), m => $"Appairée : {m.Groups["k"]}"),
        (Re(@"^Gefunden: (?<k>.+) – kopple …$"), m => $"Trouvée : {m.Groups["k"]} – appairage …"),
        (Re(@"^amiibo erkannt \((?<u>.+)\) – lese …$"), m => $"amiibo détecté ({m.Groups["u"]}) – lecture …"),
        (Re(@"^(?<w>\d+) × (?<h>\d+) · (?<f>[\d.,]+) Bilder/s$"), m => $"{m.Groups["w"]} × {m.Groups["h"]} · {m.Groups["f"]} images/s"),
        (Re(@"^(?<n>\d+) Minuten$"), m => $"{m.Groups["n"]} minutes"),
        (Re(@"^✓ (?<n>\d+) Schritte, Dauer (?<ms>\d+) ms$"), m => $"✓ {m.Groups["n"]} étapes, {m.Groups["ms"]} ms au total"),
        (Re(@"^Controller-Taste „(?<b>.+)“:\nJetzt die gewünschte Taste oder Tastenkombination drücken\.$"),
            m => $"Bouton de la manette « {T(m.Groups["b"].Value)} » :\nAppuyez maintenant sur la touche ou combinaison voulue."),
        (Re(@"^Solange „(?<b>.+)“ gehalten wird, wird diese Taste schnell wiederholt gedrückt\.\nGeschwindigkeit: Seite „Sticks & Vibration“\.$"),
            m => $"Tant que « {T(m.Groups["b"].Value)} » est maintenu, ce bouton se répète rapidement.\nVitesse : page « {T("Sticks & Vibration")} »."),
        (Re(@"^Beim Drücken von „(?<b>.+?)“ wird diese Folge einmal abgespielt\.(?<r>.*)$", RegexOptions.Singleline),
            m => $"Appuyer sur « {T(m.Groups["b"].Value)} » joue cette séquence une fois. Séparez les étapes par des virgules ; pour chaque étape, ce qui est maintenu " +
                 "et combien de temps (ms). Manette : A B X Y LB RB LT RT Up Down Left Right LS RS Start Back Guide, plusieurs à la fois avec +. " +
                 "Clavier : Key:Ctrl+C. Attente : Pause.\nExemples :  « A 80, Pause 60, A 80 » (double appui)  ·  « Down+B 150 »  ·  « Key:Ctrl+S 50 »"),
        (Re(@"^Ring-Con: (?<e>.*)$"), m => $"Ring-Con : {T(m.Groups["e"].Value)}"),
        (Re(@"^⌨  Taste: (?<k>.+)$"), m => $"⌨  Touche : {m.Groups["k"]}"),
        (Re(@"^🔁  Turbo: Taste (?<k>.+)$"), m => $"🔁  Turbo : touche {m.Groups["k"]}"),
        (Re(@"^🔁  Turbo: (?<k>.+)$"), m => $"🔁  Turbo : {T(m.Groups["k"].Value)}"),
        (Re(@"^⏯  Makro: (?<k>.+)$"), m => $"⏯  Macro : {m.Groups["k"]}"),
        (Re(@"^Tastatur: (?<k>.+)$"), m => $"Clavier : {m.Groups["k"]}"),
        (Re(@"^Gamepad: (?<k>.+)$"), m => $"Manette : {m.Groups["k"]}"),
        (Re(@"^(?<k>.+)  \(verbunden\)$"), m => $"{N(m, "k")}  (connectée)"),
        // Tooltip „P1 Pro 2 57 %“: Namen bleiben, wie sie sind.
        (Re(@"^P(?<n>\d+) (?<k>.+)$"), m => m.Value),
        (Re(@"^Bluetooth nicht verfügbar: (?<e>.*)$"), m => $"Bluetooth indisponible : {m.Groups["e"]}"),
        (Re(@"^SKZ Connect: (?<p>.+)$"), m => $"SKZ Connect : {T(m.Groups["p"].Value)}"),
        (Re(@"^(?<k>.+) per USB ist von einem anderen Programm belegt \(z\. B\. Steam\)\.$"),
            m => $"{N(m, "k")} en USB est utilisé par un autre programme (p. ex. Steam)."),
        (Re(@"^Schon (?<n>\d+) Controller verbunden – (?<k>.+) wird nicht verwendet\.$"),
            m => $"{m.Groups["n"]} manettes déjà connectées – {N(m, "k")} n'est pas utilisée."),
        (Re(@"^(?<k>.+): schwache Bluetooth-Verbindung \((?<r>\d+) statt 33–60 Berichte/s\)\.$"),
            m => $"{N(m, "k")} : connexion Bluetooth faible ({m.Groups["r"]} au lieu de 33–60 rapports/s)."),
        (Re(@"^(?<k>.+) getrennt$"), m => $"{N(m, "k")} déconnectée"),
    ];
}
