import json
import re
import unittest
from pathlib import Path

GAMES = Path(__file__).resolve().parents[2] / "games"


class SavesTest(unittest.TestCase):
    def saves(self, game):
        return json.loads((GAMES / game / "port.json").read_text())["saves"]

    def check(self, game, saves, others):
        layout = self.saves(game)
        for name, (key, main) in saves.items():
            with self.subTest(name):
                self.assertRegex(name, "^(?:" + layout["synced"] + ")$")
                group, found = next(
                    (g, m) for g in layout["groups"] if (m := re.fullmatch(g["files"], name)))
                self.assertEqual(key, next(part for part in found.groups() if part))
                self.assertEqual(main, bool(re.fullmatch(group["main"], name)))
                folder = name.rpartition("/")[0]
                while folder:
                    self.assertRegex(folder, "^(?:" + layout["folders"] + ")$")
                    folder = folder.rpartition("/")[0]
        for name in others:
            with self.subTest(name):
                self.assertIsNone(re.fullmatch(layout["synced"], name))

    def test_valheims_worlds_and_characters_are_told_apart(self):
        self.check("valheim", {
            "characters/astrid.fch": ("astrid", True),
            "characters/old friend.fch": ("old friend", True),
            "worlds/Midgard/_main.4.ok": ("Midgard", True),
            "worlds/Midgard/_main.4.db2": ("Midgard", False),
            "worlds/Midgard/_main.4.fwl2": ("Midgard", False),
            "worlds/Midgard/_main.4.chunks": ("Midgard", False),
            "worlds/My World/1e_1e__1_4.chunk": ("My World", False),
            "worlds/Midgard.fwl": ("Midgard", True),
            "worlds/Midgard.db": ("Midgard", False),
        }, [
            "characters/astrid.fch.old", "characters/astrid.fch.part", "characters/astrid_backup_auto-20261231-004619.fch",
            "worlds/Midgard/_main.4.ok.part", "worlds/Midgard_backup_auto-20261231-004619/_main.4.ok",
            "worlds/Midgard.fwl.old", "worlds_local/Midgard/_main.4.ok", "launcher.log",
        ])

    def test_dredges_slots_go_without_their_backups(self):
        self.check("dredge", {
            "saves/dredge-save0.bin": ("dredge-save0", True),
        }, [
            "saves/dredge-save0.bin.bak", "backup-saves/dredge-save0.bin.bak_1", "dredge-settings.bin", "saves/dredge-save0.bin.part",
        ])

    def test_cat_mail_cos_saves_go_with_their_backups(self):
        self.check("cat-mail-co", {
            "GameSaves/GameSave_20261231_213523_Cat-Mail-Co.bin": ("GameSave_20261231_213523_Cat-Mail-Co", True),
            "GameSaves/GameSave_20261231_213523_Cat-Mail-Co_backup.bin": ("GameSave_20261231_213523_Cat-Mail-Co", False),
        }, ["Settings.db", "GameSaves/old/GameSave_1.bin", "GameSaves/GameSave_1.bin.part"])


if __name__ == "__main__":
    unittest.main()
