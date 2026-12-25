"""install.sh/uninstall.sh mit simulierten Befehlen und Ordnern durchspielen (kein systemd, kein Netz, kein root)."""
import hashlib
import os
import re
from pathlib import Path
import shutil
import subprocess
import tarfile
import tempfile
import unittest

STEAMOS = Path(__file__).resolve().parents[1] / "steamos"


# Unter Windows nicht: „bash“ ist dort je nach Suchpfad WSL (andere Pfade) oder Git-Bash (Minuten statt Sekunden).
BASH = shutil.which("bash") if os.name != "nt" else None
STUBS = """
id() { echo 0; }
systemctl() { echo "systemctl $*" >> calls.txt; }
modprobe() { :; }
curl() {
    echo "curl $*" >> calls.txt
    case "$*" in
        *api.github.com*) cat releases.json ;;
        *) cp "$(basename "$2")" "$4" ;;
    esac
}
"""


@unittest.skipUnless(BASH, "nur unter Linux")
class SteamOsScriptTests(unittest.TestCase):
    def setUp(self):
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.root = Path(temporary.name)
        for folder in ("etc/systemd/system", "etc/modules-load.d", "dev"):
            (self.root / folder).mkdir(parents=True)
        (self.root / "dev/uinput").write_text("")
        self.data = self.root / "data"
        for name in ("install.sh", "uninstall.sh"):
            self.write(name, self.simulated(name))
        self.releases("0.4.12", "0.4.11", "0.4.11")

    def write(self, name, text):
        (self.root / name).write_bytes(text.encode("utf-8"))

    def simulated(self, name):
        text = (STEAMOS / name).read_text(encoding="utf-8")
        for real, fake in (("/var/lib/skzconnect", "data"), ("/etc/", "etc/"), ("/dev/uinput", "dev/uinput")):
            text = text.replace(real, fake)
        return text.replace("set -euo pipefail\n", "set -euo pipefail\n" + STUBS, 1)

    def program(self, version):
        return f"#!/usr/bin/env bash\necho {version}\n"

    def releases(self, *versions):
        lines = []
        for number, version in enumerate(versions):
            name = f"SKZ-Connect-Linux-{version}-x86_64.tar.gz"
            lines.append("")  # Prüfsumme, siehe unten
            lines.append(f'"browser_download_url": "https://github.com/DevCatSKZ/SKZ-Connect/releases/download/v{number}/{name}"')
            package = self.root / "package"
            package.mkdir(exist_ok=True)
            (package / "skzconnect").write_bytes(self.program(version).encode())
            shutil.copy(STEAMOS / "skzconnect.service", package)
            shutil.copy(STEAMOS / "uninstall.sh", package)
            with tarfile.open(self.root / name, "w:gz") as tar:
                for file in package.iterdir():
                    tar.add(file, file.name)
        # Erst jetzt: Gleichnamige Pakete zweier Releases liegen hier in derselben Datei.
        for i in range(0, len(lines), 2):
            name = lines[i + 1].rstrip('"').rsplit("/", 1)[1]
            digest = hashlib.sha256((self.root / name).read_bytes()).hexdigest()
            lines[i] = f'"digest": "sha256:{digest}",'
        self.write("releases.json", "\n".join(lines) + "\n")

    def run_script(self, name, *args):
        return subprocess.run([BASH, name, *args], cwd=self.root, capture_output=True, encoding="utf-8", timeout=60)

    def installed(self):
        return (self.data / "skzconnect").read_text().split()[-1]

    def test_only_script_downloads_latest_and_keeps_uninstaller(self):
        result = self.run_script("install.sh")
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertEqual(self.installed(), "0.4.12")
        self.assertIn("SKZ Connect 0.4.12", result.stdout)
        self.assertTrue((self.data / "uninstall.sh").is_file())
        self.assertTrue((self.root / "etc/systemd/system/skzconnect.service").is_file())

    def test_wrong_checksum_installs_nothing(self):
        text = (self.root / "releases.json").read_text()
        self.write("releases.json", re.sub("sha256:[0-9a-f]{64}", "sha256:" + "0" * 64, text, count=1))
        result = self.run_script("install.sh")
        self.assertEqual(result.returncode, 1)
        self.assertIn("Prüfsumme", result.stderr)
        self.assertFalse(self.data.exists())

    def test_missing_checksum_is_only_noted(self):
        # Die Prüfsumme der Datei davor darf nicht versehentlich gelten.
        text = (self.root / "releases.json").read_text()
        text = '"digest": "sha256:' + "0" * 64 + '",\n"browser_download_url": "https://example.invalid/x"\n' \
            + re.sub('"sha256:[0-9a-f]{64}"', "null", text)
        self.write("releases.json", text)
        result = self.run_script("install.sh")
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertIn("keine Prüfsumme", result.stderr)
        self.assertEqual(self.installed(), "0.4.12")

    def test_version_option_wins_over_adjacent_program(self):
        self.write("skzconnect", self.program("0.4.10"))
        # 0.4.11 hängt an zwei Releases – es darf trotzdem nur eine Adresse übrig bleiben
        result = self.run_script("install.sh", "--version", "0.4.11")
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertEqual(self.installed(), "0.4.11")

    def test_adjacent_program_is_used_without_download(self):
        self.write("skzconnect", self.program("0.4.10"))
        shutil.copy(STEAMOS / "skzconnect.service", self.root)
        result = self.run_script("install.sh")
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertEqual(self.installed(), "0.4.10")
        self.assertNotIn("curl", (self.root / "calls.txt").read_text())

    def test_missing_package_is_reported(self):
        self.write("releases.json", "[]\n")
        for args in ((), ("--version", "9.9.9")):
            result = self.run_script("install.sh", *args)
            self.assertEqual(result.returncode, 1)
            self.assertIn("Kein Linux-Paket", result.stderr)
        self.assertFalse(self.data.exists())

    def test_uninstall_keeps_settings_unless_all(self):
        self.assertEqual(self.run_script("install.sh").returncode, 0)
        (self.data / "settings.json").write_text("{}")
        self.assertEqual(self.run_script("uninstall.sh").returncode, 0)
        self.assertFalse((self.data / "skzconnect").exists())
        self.assertTrue((self.data / "settings.json").exists())
        self.assertEqual(self.run_script("uninstall.sh", "--all").returncode, 0)
        self.assertFalse(self.data.exists())


if __name__ == "__main__":
    unittest.main()
