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
        self.write("Group/game/port.json", '{"id": "game", "launcher": 1}')
        self.write("Group/game/src/Game.cs", "game")
        self.write("Group/game/tests/Test.cs", "test")
        self.write("shared/src/Port/Shared.cs", "shared")

    def write(self, name, text):
        path = self.root / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(text)

    def packed(self, folder="out", number=7):
        output = Path(self.work.name) / folder
        pack.pack_all(self.root, output, number)
        return output

    def test_a_port_carries_its_own_code_the_shared_code_and_the_licence(self):
        with zipfile.ZipFile(self.packed() / "game.zip") as archive:
            self.assertEqual(["LICENSE", "port.json", "src/Game.cs", "src/shared/Port/Shared.cs"], archive.namelist())

    def test_the_list_names_the_exact_file(self):
        output = self.packed()
        listing = json.loads((output / "ports.json").read_text())
        self.assertEqual((1, 7), (listing["format"], listing["number"]))
        port, = listing["ports"]
        data = (output / "game.zip").read_bytes()
        self.assertEqual(len(data), port["bytes"])
        self.assertEqual(hashlib.sha256(data).hexdigest(), port["sha256"])
        self.assertTrue(port["url"].endswith("/v7/game.zip"))
        self.assertEqual("game", port["port"]["id"])

    def test_the_same_source_packs_to_the_same_bytes(self):
        first = (self.packed("one") / "game.zip").read_bytes()
        (self.root / "Group/game/src/Game.cs").touch()
        self.assertEqual(first, (self.packed("two") / "game.zip").read_bytes())


if __name__ == "__main__":
    unittest.main()
