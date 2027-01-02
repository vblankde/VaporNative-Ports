import hashlib
import importlib.util
import json
import os
import re
import tempfile
import unittest
import zipfile
from pathlib import Path
from unittest import mock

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
        self.write("NOTICE.md", "notices")
        self.write("games/new-game/port.json", self.port())
        self.write("games/new-game/CHANGELOG.md", "## 1.0.0\n\n- First\n")
        self.write("games/new-game/src/Game.cs", "game")
        self.write("games/new-game/tests/Test.cs", "test")
        self.write("shared/src/Port/Shared.cs", "shared")
        cache = Path(self.work.name) / "cache"
        environment = mock.patch.dict(os.environ, {"VAPORNATIVE_CACHE": str(cache)})
        environment.start()
        self.addCleanup(environment.stop)
        self.converter = cache / "converters/Converter-1.0.0.zip"
        self.converter.parent.mkdir(parents=True)
        with zipfile.ZipFile(self.converter, "w") as archive:
            archive.writestr("converter.json", "about")
            archive.writestr("code/game.h", "code")
        self.write("converters.json", json.dumps({"1.0.0": hashlib.sha256(self.converter.read_bytes()).hexdigest()}))

    def port(self, version='"currentGameVersion": "1.0", "steamManifest": "17"', engine="6000.0.61f1"):
        return '{"id": "new", "displayName": "New Game", "steamAppId": 42, "launcher": 1, "converter": "1.0.0", "unityVersion": "6000.0.61f1", "unity": {"unityVersion": "%s"}, %s}' % (engine, version)

    def write(self, name, text):
        path = self.root / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(text)

    def packed(self, folder="out"):
        output = Path(self.work.name) / folder
        pack.pack_all(self.root, output)
        return output

    def own(self, archive):
        return [name for name in archive.namelist() if not name.startswith("converter/")]

    def test_a_port_brings_the_converter_it_names(self):
        with zipfile.ZipFile(self.packed() / "NewGame-1.0.0.vapor") as archive:
            self.assertEqual("about", archive.read("converter/converter.json").decode())
            self.assertEqual("code", archive.read("converter/code/game.h").decode())

    def test_a_converter_that_is_not_the_known_one_is_refused(self):
        self.converter.write_bytes(self.converter.read_bytes() + b" ")
        with self.assertRaisesRegex(SystemExit, "is not the converter"):
            self.packed()

    def test_a_port_without_a_known_converter_is_refused(self):
        for version in ("", '"converter": "9.9.9", '):
            self.write("games/new-game/port.json", self.port().replace('"converter": "1.0.0", ', version))
            with self.assertRaisesRegex(SystemExit, "needs the version of its converter"):
                self.packed()

    def test_a_port_carries_its_own_code_the_shared_code_and_the_licence(self):
        with zipfile.ZipFile(self.packed() / "NewGame-1.0.0.vapor") as archive:
            self.assertEqual(["LICENSE", "NOTICE.md", "port.json", "src/Game.cs", "src/shared/Port/Shared.cs"], self.own(archive))

    def test_a_port_can_choose_the_shared_files_it_needs(self):
        self.write("shared/src/Port/Other.cs", "other")
        self.write("games/new-game/shared.txt", "Port/Shared.cs\n")
        with zipfile.ZipFile(self.packed() / "NewGame-1.0.0.vapor") as archive:
            self.assertEqual(["LICENSE", "NOTICE.md", "port.json", "src/Game.cs", "src/shared/Port/Shared.cs"], self.own(archive))
        self.write("games/new-game/shared.txt", "Port/Missing.cs\n")
        self.assertRaises(SystemExit, self.packed)

    def test_every_start_method_of_a_game_is_packed_with_it(self):
        root = SCRIPT.parents[1]
        for entries in root.glob("games/*/entrypoints.json"):
            code = "\n".join(path.read_text() for name, path in pack.files(root, entries.parent).items() if name.endswith(".cs"))
            for entry in json.loads(entries.read_text())["entryPoints"]:
                with self.subTest(game=entries.parent.name, start=entry["className"]):
                    self.assertIsNotNone(re.search(rf"\bclass {re.escape(entry['className'])}\b", code), "not packed")

    def test_settings_are_checked_and_packed(self):
        setting = '{"id": "health", "name": "Health", "default": "top", "choices": [{"value": "%s", "name": "Top"}]}'
        self.write("games/new-game/settings.json", f"[{setting % 'top'}]")
        with zipfile.ZipFile(self.packed() / "NewGame-1.0.0.vapor") as archive:
            self.assertIn("settings.json", archive.namelist())
        for wrong in (setting % "bottom", f"{setting % 'top'}, {setting % 'top'}"):
            self.write("games/new-game/settings.json", f"[{wrong}]")
            self.assertRaises(SystemExit, self.packed)

    def test_fixes_are_checked_and_packed(self):
        fix = '[{"assembly": "Game.dll", "replace": "Game.Save", "with": "Fix.Save"}]'
        self.write("games/new-game/fixes.json", fix)
        self.assertRaises(SystemExit, self.packed)
        self.write("games/new-game/fixes/Fix.cs", "fix")
        with zipfile.ZipFile(self.packed() / "NewGame-1.0.0.vapor") as archive:
            self.assertEqual("fix", archive.read("fixes/Fix.cs").decode())
            self.assertEqual(fix, archive.read("fixes.json").decode())
        self.write("games/new-game/fixes.json", '[{"assembly": "Game.dll"}]')
        self.assertRaises(SystemExit, self.packed)

    def test_libraries_are_checked_and_packed(self):
        library = '[{"url": "https://voice", "archive": "voice.aar", "sha256": "1", "library": "libvoice.so", "usedBy": "Voice.dll", "startedBy": "Voice"}]'
        self.write("games/new-game/libraries.json", library)
        with zipfile.ZipFile(self.packed() / "NewGame-1.0.0.vapor") as archive:
            self.assertEqual(library, archive.read("libraries.json").decode())
        self.write("games/new-game/libraries.json", '[{"url": "https://voice"}]')
        self.assertRaises(SystemExit, self.packed)

    def test_a_library_can_do_without_java(self):
        self.write("games/new-game/libraries.json", '[{"url": "https://voice", "archive": "voice.aar", "sha256": "1", "library": "libvoice.so"}]')
        with zipfile.ZipFile(self.packed() / "NewGame-1.0.0.vapor") as archive:
            self.assertIn("libraries.json", archive.namelist())

    def test_code_for_a_translated_game_is_packed_with_its_recipe(self):
        self.write("games/new-game/code/own.cpp", "own")
        self.assertRaises(SystemExit, self.packed)
        self.write("games/new-game/code.json", "{}")
        with zipfile.ZipFile(self.packed() / "NewGame-1.0.0.vapor") as archive:
            self.assertEqual("own", archive.read("code/own.cpp").decode())
            self.assertIn("code.json", archive.namelist())

    def test_a_page_for_the_bottom_screen_is_packed(self):
        self.write("games/new-game/companion/index.html", "page")
        with zipfile.ZipFile(self.packed() / "NewGame-1.0.0.vapor") as archive:
            self.assertEqual("page", archive.read("companion/index.html").decode())

    def test_a_port_without_an_exact_game_version_is_refused(self):
        for version in ('"currentGameVersion": "1.0"', '"steamManifest": "17"', '"currentGameVersion": "1.0", "steamManifest": "newest"'):
            self.write("games/new-game/port.json", self.port(version))
            self.assertRaises(SystemExit, self.packed)

    def test_a_port_without_its_own_engine_is_refused(self):
        self.write("games/new-game/port.json", self.port(engine="6000.0.52f1"))
        self.assertRaises(SystemExit, self.packed)

    def test_the_list_names_the_exact_file(self):
        output = self.packed()
        listing = json.loads((output / "ports.json").read_text())
        self.assertEqual(1, listing["format"])
        port, = listing["ports"]
        data = (output / "NewGame-1.0.0.vapor").read_bytes()
        self.assertEqual(hashlib.sha256(data).hexdigest(), port["sha256"])
        self.assertTrue(port["url"].endswith("/new-game-1.0.0/NewGame-1.0.0.vapor"))
        about = {"id": "new", "name": "New Game", "steamAppId": 42, "launcher": 1, "version": "1.0.0"}
        self.assertEqual(about, {name: value for name, value in port.items() if name not in ("url", "sha256")})

    def test_the_same_source_packs_to_the_same_bytes(self):
        first = (self.packed("one") / "NewGame-1.0.0.vapor").read_bytes()
        (self.root / "games/new-game/src/Game.cs").touch()
        self.assertEqual(first, (self.packed("two") / "NewGame-1.0.0.vapor").read_bytes())

    def ports(self, folder="out"):
        return pack.pack_all(self.root, Path(self.work.name) / folder)

    def add_another_game(self):
        self.write("games/other-game/port.json", self.port().replace('"new"', '"other"').replace("New Game", "Other Game"))
        self.write("games/other-game/CHANGELOG.md", "## 2.0.0\n\n- Other\n")

    def test_every_game_gets_its_own_release(self):
        self.add_another_game()
        first, second = pack.releases(self.root, self.ports(), [])
        self.assertEqual({"tag": "new-game-1.0.0", "title": "New Game 1.0.0", "file": "NewGame-1.0.0.vapor", "notes": "- First\n"}, first)
        self.assertEqual({"tag": "other-game-2.0.0", "title": "Other Game 2.0.0", "file": "OtherGame-2.0.0.vapor", "notes": "- Other\n"}, second)

    def test_only_a_game_with_a_new_version_is_released_and_the_list_keeps_the_others(self):
        self.add_another_game()
        first = self.ports()
        self.write("games/new-game/CHANGELOG.md", "## 1.0.1\n\n- Second\n\n## 1.0.0\n\n- First\n")
        second = self.ports()
        self.assertEqual(["new-game-1.0.1"], [release["tag"] for release in pack.releases(self.root, second, first)])
        self.assertEqual(first[1], second[1])

    def test_the_notes_have_every_version_since_the_last_release(self):
        first = self.ports()
        self.write("games/new-game/CHANGELOG.md", "## 1.0.2\n\n- Third\n\n## 1.0.1\n\n- Second\n\n## 1.0.0\n\n- First\n")
        release, = pack.releases(self.root, self.ports(), first)
        self.assertEqual("## 1.0.2\n\n- Third\n\n## 1.0.1\n\n- Second\n", release["notes"])

    def test_a_list_with_whole_descriptions_is_known(self):
        first = self.ports()
        earlier = [{"url": first[0]["url"], "sha256": first[0]["sha256"], "version": "0.9.0", "port": {"id": "new", "displayName": "New Game"}}]
        self.assertEqual("- First\n", pack.releases(self.root, first, earlier)[0]["notes"])
        with self.assertRaisesRegex(SystemExit, "No port has a new version"):
            pack.releases(self.root, first, [{**earlier[0], "version": "1.0.0"}])

    def test_a_new_version_alone_leaves_the_checksum(self):
        first = self.ports()
        self.write("games/new-game/CHANGELOG.md", "## 1.0.1\n\n- Second\n")
        self.assertEqual(first[0]["sha256"], self.ports()[0]["sha256"])

    def test_changed_code_needs_a_new_version(self):
        first = self.ports()
        self.write("shared/src/Port/Shared.cs", "changed")
        with self.assertRaisesRegex(SystemExit, "New Game changed but is still 1.0.0"):
            pack.releases(self.root, self.ports(), first)

    def test_nothing_new_is_not_a_release(self):
        first = self.ports()
        with self.assertRaisesRegex(SystemExit, "No port has a new version"):
            pack.releases(self.root, first, first)

    def test_the_readme_shows_every_port_and_its_version(self):
        readme = (pack.ROOT / "README.md").read_text(encoding="utf-8")
        for description in pack.ROOT.glob("games/*/port.json"):
            name = json.loads(description.read_text(encoding="utf-8"))["displayName"]
            self.assertIn(f"| **{name}** | [{pack.changes(description.parent)[0][0]}](games/{description.parent.name}/CHANGELOG.md) |", readme)


if __name__ == "__main__":
    unittest.main()
