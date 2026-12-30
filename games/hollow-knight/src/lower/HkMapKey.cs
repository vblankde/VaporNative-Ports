#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;

namespace HollowKnightPatches.Lower
{
    sealed class HkMapKey
    {
        const float RowHeight = 0.825f, FirstRow = -2.9f, BackboardTop = 2.5f;

        static readonly string[,] Rows =
        {
            { "hasPinBench", "Bench" }, { "hasPinCocoon", "Cocoon" }, { "hasPinShop", "Vendor" },
            { "hasPinDreamPlant", "Dream Plant" }, { "hasPinSpa", "Spa" }, { "hasPinStag", "Key Stag" },
            { "hasPinTram", "Tram" }, { "hasPinGhost", "Ghost" }, { "hasPinGrub", "Grub" },
            { "hasPinGuardian", "Dreamer" }, { "hasPinBlackEgg", "Black Egg" },
        };
        static readonly string[] NextLabels = { "CTRL_HIDE_KEY", "CTRL_HIDE_PINS", "CTRL_SHOW_PINS_KEY" };

        readonly PlayerData _player = PlayerData.instance;
        readonly Transform _root, _backboard;
        readonly GameObject[] _rows = new GameObject[Rows.GetLength(0)];

        public HkMapKey(HkMenuCopy copy)
        {
            _root = copy.At("Map Key", -5f, 0.92f);
            _backboard = copy.Find("Map Key/Backboard Key");
            copy.Off("Map Key", "Map Key/Action");
            for (int i = 0; i < _rows.Length; i++)
            {
                string path = "Map Key/Keys/" + Rows[i, 1];
                _rows[i] = copy.Find(path).gameObject;
                var native = copy.Native.Find(path + "/Text").GetComponent<SetTextMeshProGameText>();
                copy.Text(path + "/Text").text = HkText.Get(native.convName, native.sheetName);
            }
        }

        public bool Any => _player.hasPin;
        public bool PinsShown => _player.mapKeyPref != 2;
        public string NextLabel => HkText.Get(NextLabels[_player.mapKeyPref]);

        public void Next() { _player.mapKeyPref = (_player.mapKeyPref + 1) % NextLabels.Length; }

        public void Show(bool shown)
        {
            shown &= _player.mapKeyPref == 0;
            _root.gameObject.SetActive(shown);
            if (!shown) return;
            int row = 0;
            for (int i = 0; i < _rows.Length; i++)
            {
                bool owned = _player.GetBool(Rows[i, 0]);
                _rows[i].SetActive(owned);
                if (owned) Place(_rows[i].transform, FirstRow - RowHeight * row++);
            }
            Place(_backboard, BackboardTop - RowHeight * row);
        }

        static void Place(Transform at, float y)
        {
            at.localPosition = new Vector3(at.localPosition.x, y, at.localPosition.z);
        }
    }
}
#endif
