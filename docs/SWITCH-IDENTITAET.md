# Bluetooth-Speicher der Switch

`SwitchBtSave` liest das System-Save `8000000000000050.bin` mit den gekoppelten
Bluetooth-Geräten der Switch. Das Diagnosewerkzeug `Switch2Pro.BtIdentityProbe`
zeigt damit die Kopplungsdaten einer SD-Karte an (Schlüssel maskiert) und liest
oder setzt die Adresse eines Bluetooth-Adapters. SKZ Connect selbst verwendet
beides nicht. Aufbau der Einträge: Kommentar in `SwitchBtSave.cs`.

Die Tests verwenden synthetische Daten. Kopplungsdaten enthalten private
Schlüssel und Bluetooth-Adressen. Echte Gerätedaten und Sicherungen gehören
nicht ins Repository.
