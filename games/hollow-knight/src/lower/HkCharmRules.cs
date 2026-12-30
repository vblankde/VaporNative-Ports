#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;

namespace HollowKnightPatches.Lower
{
    static class HkCharmRules
    {
        public const int Count = 40;
        const int OvercharmAttempts = 5;

        public enum Outcome { Refused, NoBench, NoNotches, Strained, Equipped, Overcharmed, Unequipped }

        public static bool Got(PlayerData player, int charm) { return player.GetBool("gotCharm_" + charm); }
        public static bool Worn(PlayerData player, int charm) { return player.GetBool("equippedCharm_" + charm); }
        public static int Cost(PlayerData player, int charm) { return player.GetInt("charmCost_" + charm); }

        public static string Variant(PlayerData player, int charm)
        {
            switch (charm)
            {
                case 23: return player.brokenCharm_23 ? "_BRK" : player.fragileHealth_unbreakable ? "_G" : "";
                case 24: return player.brokenCharm_24 ? "_BRK" : player.fragileGreed_unbreakable ? "_G" : "";
                case 25: return player.brokenCharm_25 ? "_BRK" : player.fragileStrength_unbreakable ? "_G" : "";
                case 36: return player.royalCharmState > 3 ? "_C" : player.royalCharmState == 3 ? "_B" : "_A";
                case 40: return player.grimmChildLevel == 5 ? "_N" : "";
                default: return "";
            }
        }

        public static string Text(PlayerData player, string kind, int charm)
        {
            string found = HkText.Get("CHARM_" + kind + "_" + charm + Variant(player, charm));
            return found.Length > 0 ? found : HkText.Get("CHARM_" + kind + "_" + charm);
        }

        public static bool Usable(PlayerData player, int charm)
        {
            if (charm == 23 && player.brokenCharm_23 || charm == 24 && player.brokenCharm_24 ||
                charm == 25 && player.brokenCharm_25) return false;
            if (charm != 36) return true;
            return player.royalCharmState >= 3 && !(player.royalCharmState == 4 && Worn(player, 36));
        }

        static bool Playing(GameManager game)
        {
            return game.gameState == GlobalEnums.GameState.PLAYING && !game.IsInSceneTransition &&
                   game.inventoryFSM.ActiveStateName == "Closed" && !BossSequenceController.BoundCharms;
        }

        public static Outcome Toggle(int charm, ref int attempts)
        {
            var game = GameManager.instance;
            var player = PlayerData.instance;
            if (!Playing(game) || !Got(player, charm) || !Usable(player, charm)) return Outcome.Refused;
            if (!player.atBench) return Outcome.NoBench;

            bool worn = Worn(player, charm);
            if (worn != player.equippedCharms.Contains(charm)) return Outcome.Refused;
            bool over = false;
            if (!worn)
            {
                if (player.charmSlotsFilled >= player.charmSlots) return Outcome.NoNotches;
                over = player.charmSlotsFilled + Cost(player, charm) > player.charmSlots;
                if (over && !player.canOvercharm)
                {
                    if (++attempts < OvercharmAttempts) return Outcome.Strained;
                    player.canOvercharm = true;
                }
            }

            attempts = 0;
            player.SetBool("equippedCharm_" + charm, !worn);
            if (worn) player.UnequipCharm(charm);
            else player.EquipCharm(charm);
            player.CalculateNotchesUsed();
            game.RefreshOvercharm();
            HeroController.instance.CharmUpdate();
            PlayMakerFSM.BroadcastEvent("CHARM INDICATOR CHECK");
            PlayMakerFSM.BroadcastEvent("UPDATE BLUE HEALTH");
            return worn ? Outcome.Unequipped : over ? Outcome.Overcharmed : Outcome.Equipped;
        }
    }
}
#endif
