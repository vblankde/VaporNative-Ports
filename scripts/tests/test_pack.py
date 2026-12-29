import hashlib
import importlib.util
import json
import tempfile
import unittest
import zipfile
from pathlib import Path

SCRIPT = Path(__file__).resolve().parents[1] / "pack.py"
spec = importlib.util.spec_from_file_location("pack", SCRIPT)
pack = importlib.util.module_from_spec(spec)
spec.loader.exec_module(pack)


class PackTest(unittest.TestCase):
    def setUp(self):
        self.work = tempfile.TemporaryDirectory()
        self.addCleanup(self.work.cleanup)
        self.root = Path(self.work.name) / "repo"
        self.write("LICENSE", "licence")
        self.write("new-game/port.json", '{"id": "new-game", "displayName": "New Game", "launcher": 1}')
        self.write("new-game/CHANGELOG.md", "## 1.0.0\n\n- First\n")
        self.write("new-game/src/Game.cs", "game")
        self.write("new-game/tests/Test.cs", "test")
        self.write("shared/src/Port/Shared.cs", "shared")

    def write(self, name, text):
        path = self.root / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(text)

    def packed(self, folder="out", tag="2026.12.29"):
        output = Path(self.work.name) / folder
        pack.pack_all(self.root, output, tag)
        return output

    def test_a_port_carries_its_own_code_the_shared_code_and_the_licence(self):
        with zipfile.ZipFile(self.packed() / "VaporNative-NewGame-1.0.0.zip") as archive:
            self.assertEqual(["LICENSE", "port.json", "src/Game.cs", "src/shared/Port/Shared.cs"], archive.namelist())

    def test_the_list_names_the_exact_file(self):
        output = self.packed()
        listing = json.loads((output / "ports.json").read_text())
        self.assertEqual(1, listing["format"])
        port, = listing["ports"]
        data = (output / "VaporNative-NewGame-1.0.0.zip").read_bytes()
        self.assertEqual(hashlib.sha256(data).hexdigest(), port["sha256"])
        self.assertTrue(port["url"].endswith("/2026.12.29/VaporNative-NewGame-1.0.0.zip"))
        self.assertEqual(("new-game", "1.0.0"), (port["port"]["id"], port["version"]))

    def test_the_same_source_packs_to_the_same_bytes(self):
        first = (self.packed("one") / "VaporNative-NewGame-1.0.0.zip").read_bytes()
        (self.root / "new-game/src/Game.cs").touch()
        self.assertEqual(first, (self.packed("two") / "VaporNative-NewGame-1.0.0.zip").read_bytes())

    def ports(self, folder="out"):
        return pack.pack_all(self.root, Path(self.work.name) / folder, "2026.12.29")

    def test_the_notes_list_every_version_since_the_last_release(self):
        first = self.ports()
        self.assertEqual("## New Game 1.0.0\n\n- First\n", pack.notes(self.root, first, []))
        self.write("new-game/CHANGELOG.md", "## 1.0.2\n\n- Third\n\n## 1.0.1\n\n- Second\n\n## 1.0.0\n\n- First\n")
        self.assertEqual("## New Game 1.0.2\n\n- Third\n\n## New Game 1.0.1\n\n- Second\n", pack.notes(self.root, self.ports(), first))

    def test_a_new_version_alone_leaves_the_checksum(self):
        first = self.ports()
        self.write("new-game/CHANGELOG.md", "## 1.0.1\n\n- Second\n")
        self.assertEqual(first[0]["sha256"], self.ports()[0]["sha256"])

    def test_changed_code_needs_a_new_version(self):
        first = self.ports()
        self.write("shared/src/Port/Shared.cs", "changed")
        with self.assertRaisesRegex(SystemExit, "New Game changed but is still 1.0.0"):
            pack.notes(self.root, self.ports(), first)

    def test_nothing_new_is_not_a_release(self):
        first = self.ports()
        with self.assertRaisesRegex(SystemExit, "No port has a new version"):
            pack.notes(self.root, first, first)

    def test_the_readme_shows_every_port_and_its_version(self):
        readme = (pack.ROOT / "README.md").read_text(encoding="utf-8")
        for description in pack.ROOT.glob("*/port.json"):
            name = json.loads(description.read_text(encoding="utf-8"))["displayName"]
            self.assertIn(f"| **{name}** | [{pack.changes(description.parent)[0][0]}]({description.parent.name}/CHANGELOG.md) |", readme)


if __name__ == "__main__":
    unittest.main()
