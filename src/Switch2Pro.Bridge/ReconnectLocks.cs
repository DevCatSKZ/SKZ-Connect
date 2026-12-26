using System.Collections.Concurrent;

namespace Switch2Pro.Bridge;

/// <summary>
/// Von Hand getrennte Controller, die Windows weiter als angeschlossen meldet (Kabel, XInput, Bluetooth-HID): gesperrt,
/// bis der Controller wirklich weg war. Jeder Suchlauf hebt nur die Sperren seiner eigenen Anschlussart auf – was er
/// nicht kennt, ist für ihn immer „weg“ (die USB-Suche sieht z. B. keine Xbox-Controller).
/// </summary>
internal sealed class ReconnectLocks
{
    internal enum Source
    {
        /// <summary>Switch-2-Controller am Kabel (Geräteinstanz des USB-Verbundgeräts).</summary>
        Usb,
        /// <summary>Xbox-Controller (XInput-Platz).</summary>
        XInput,
        /// <summary>HID-Pfad am Kabel (Sony, Switch 1, HORI …).</summary>
        HidCable,
        /// <summary>HID-Pfad über klassisches Bluetooth (Sony, Switch 1, Wii).</summary>
        HidBluetooth,
    }

    private readonly ConcurrentDictionary<string, (Source Source, string? BluetoothAddress)> _locks = new(StringComparer.OrdinalIgnoreCase);

    /// <param name="bluetoothAddress">Nur bei Bluetooth-HID: Adresse, um das Ende der Verbindung zu erkennen.</param>
    public void Add(string id, Source source, string? bluetoothAddress = null) => _locks[id] = (source, bluetoothAddress);

    /// <summary>Sperre aufheben: Der Benutzer möchte ausdrücklich wieder verbinden.</summary>
    public void Remove(string id) => _locks.TryRemove(id, out _);

    public bool Contains(string id) => _locks.ContainsKey(id);

    /// <summary>Sperren einer Anschlussart aufheben, deren Gerät nicht mehr da ist.</summary>
    public void Release(Source source, Func<string, bool> isPresent)
    {
        foreach (var (id, entry) in _locks)
            if (entry.Source == source && !isPresent(id))
                _locks.TryRemove(id, out _);
    }

    /// <summary>
    /// HID-Sperren prüfen. Am Kabel endet die Sperre, wenn der Pfad verschwindet. Ein gekoppelter Bluetooth-Controller
    /// behält seinen HID-Pfad dagegen oft auch ausgeschaltet – dort zählt, ob die Bluetooth-Verbindung noch steht. Ist das
    /// nicht feststellbar, wird freigegeben: Ein Controller darf nie dauerhaft ausgesperrt bleiben.
    /// </summary>
    /// <param name="paths">Alle HID-Pfade; leer = Abfrage fehlgeschlagen (es gibt immer HID-Geräte), dann nichts ändern.</param>
    /// <param name="isConnected">Steht die Bluetooth-Verbindung zu dieser Adresse? null = unbekannt.</param>
    public void ReleaseHid(IReadOnlyCollection<string> paths, Func<string, bool?> isConnected)
    {
        if (paths.Count == 0 || _locks.IsEmpty)
            return;
        var present = paths.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var (id, entry) in _locks)
        {
            if (entry.Source is not (Source.HidCable or Source.HidBluetooth))
                continue;
            bool keep = present.Contains(id)
                && (entry.Source == Source.HidCable || entry.BluetoothAddress is { } address && isConnected(address) == true);
            if (!keep)
                _locks.TryRemove(id, out _);
        }
    }
}
