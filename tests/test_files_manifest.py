import hashlib
import json
import unittest
from collections import Counter
from pathlib import Path

PORT = Path(__file__).resolve().parents[1] / "ShermaDual/hollow-knight"


class FilesManifestTest(unittest.TestCase):
    def setUp(self):
        self.manifest = json.loads((PORT / "files.json").read_text(encoding="utf-8"))
        self.port = json.loads((PORT / "port.json").read_text(encoding="utf-8"))

    def test_the_manifest_is_for_the_port(self):
        self.assertEqual(self.port["id"], self.manifest["profileId"])
        self.assertEqual(self.port["currentGameVersion"], self.manifest["gameVersion"])
        self.assertEqual(self.port["unityVersion"], self.manifest["unityVersion"])

    def test_every_file_has_one_action(self):
        actions = Counter(file["action"] for file in self.manifest["requiredFiles"])
        self.assertEqual({"transform": 1005, "copy": 737, "exclude": 4, "replaceAtAssembly": 2}, actions)

    def test_the_manifest_matches_its_checksum(self):
        manifest = self.manifest
        names = {"replaceAtAssembly": "REPLACE_AT_ASSEMBLY"}
        head = [manifest[key] for key in ("schemaVersion", "profileId", "gameVersion", "unityVersion", "platform", "converterReportSchema")]
        lines = [f"{value}\n" for value in head]
        for file in sorted(manifest["requiredFiles"], key=lambda file: (file["relativePath"].lower(), file["relativePath"])):
            action = names.get(file["action"], file["action"].upper())
            lines.append("\0".join([file["relativePath"], str(file["size"]), file["sha256"], action, file.get("ownerRelativePath") or ""]) + "\n")
        self.assertEqual(manifest["manifestSha256"], hashlib.sha256("".join(lines).encode()).hexdigest())


if __name__ == "__main__":
    unittest.main()
