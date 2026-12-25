namespace SkzConnect.Android.Output;

/// <summary>Befehlszeile für <c>su -c</c> – ohne Android-Abhängigkeiten (testbar in android/SkzConnect.Android.Tests).</summary>
internal static class ShellCommand
{
    /// <summary>
    /// Argumente so verbinden, dass die Shell sie wieder genau so trennt. Ohne Anführungszeichen würde aus
    /// <c>sh -c "mkdir -p x &amp;&amp; …"</c> ein <c>sh -c mkdir</c> ohne Argumente.
    /// </summary>
    public static string Join(params string[] arguments) => string.Join(' ', arguments.Select(Quote));

    private static string Quote(string argument) =>
        argument.Length > 0 && argument.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.' or '/')
            ? argument
            : "'" + argument.Replace("'", "'\\''") + "'";
}
