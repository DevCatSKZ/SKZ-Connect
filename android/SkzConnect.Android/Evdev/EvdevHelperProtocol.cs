using System.Buffers.Binary;

namespace SkzConnect.Android.Evdev;

/// <summary>
/// Sprache zwischen App und <c>EvdevHelper.java</c>. Die App schreibt je Eingabegerät eine Zeile, der Helfer antwortet mit
/// festen Blöcken von <see cref="RecordSize"/> Byte. Ohne Android-Abhängigkeiten (testbar in android/SkzConnect.Android.Tests).
/// </summary>
public static class EvdevHelperProtocol
{
    public const int RecordSize = 8;
    /// <summary>Statt einer Ereignisart: Meldung des Helfers, <see cref="EvdevRecord.Code"/> sagt welche.</summary>
    public const int StatusType = 0xFF;
    public const int StatusOpened = 1, StatusGrabbed = 2, StatusGone = 3, StatusOpenFailed = 4, StatusGrabFailed = 5;

    /// <summary>
    /// Gerät öffnen. <paramref name="grab"/>: allein lesen – aber erst, wenn die gerade gedrückten Tasten losgelassen sind,
    /// sonst blieben sie für Android hängen.
    /// </summary>
    public static string Open(int index, string path, bool grab, IEnumerable<int> pressed)
    {
        string keys = string.Join(',', pressed);
        return $"{index} {(grab ? 'g' : 'r')} {(keys.Length > 0 ? keys : "-")} {path}\n";
    }

    /// <summary>Block des Helfers: Gerät (1 Byte), Ereignisart (1), Nummer (2), Wert (4), jeweils Little Endian.</summary>
    public static EvdevRecord Read(ReadOnlySpan<byte> block) => new(block[0], block[1],
        BinaryPrimitives.ReadUInt16LittleEndian(block[2..]), BinaryPrimitives.ReadInt32LittleEndian(block[4..]));

    /// <summary>
    /// Befehlszeile für den Helfer: Er steckt in der APK und läuft in einem eigenen Prozess mit den Rechten der Shell –
    /// die App selbst darf Eingabegeräte nicht öffnen.
    /// </summary>
    public static string[] Command(string apkPath) =>
        ["sh", "-c", $"CLASSPATH='{apkPath.Replace("'", "'\\''")}' exec app_process /system/bin com.devcatskz.skzconnect.EvdevHelper"];
}

public readonly record struct EvdevRecord(int Device, int Type, int Code, int Value);
