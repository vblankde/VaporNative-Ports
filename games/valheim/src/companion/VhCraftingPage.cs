#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class VhCraftingPage : VhPage
{
    sealed class Row
    {
        public RectTransform Place;
        public Image Icon;
        public TMP_Text Name, Quality;
        public GameObject Selected;
        public VhBar Durability;
    }

    sealed class Need
    {
        public GameObject Icon, Name;
        public Image Picture;
        public TMP_Text Words, Amount;
    }

    const float RowScale = 2.24f, Spacing = 76f, NeedScale = 2.1f;
    const string Element = "<InterfaceElement>k__BackingField", Upgraded = "<ItemData>k__BackingField", Chosen = "<Recipe>k__BackingField";

    readonly Transform _root;
    readonly InventoryGui _game;
    readonly int _layer;
    readonly VhList _list;
    readonly RectTransform _craftTab, _upgradeTab, _repair, _variant, _craft, _progress;
    readonly GameObject _stationLevel, _stationNeeded;
    readonly TMP_Text _station, _stationLevelWords, _stationNeededWords, _name, _text, _first, _second, _kind, _craftWords;
    readonly Image _stationIcon, _icon, _glow;
    readonly VhBar _done;
    readonly Color _canCraft, _cannotCraft;
    readonly List<Row> _rows = new List<Row>();
    readonly List<GameObject> _recipes = new List<GameObject>();
    readonly Need[] _needs;
    ChangeCheck _check;
    float _worked;

    public VhCraftingPage(InventoryGui game, Transform root, Rect place, int layer) : base("Crafting", root, place)
    {
        _root = root;
        _game = game;
        _layer = layer;
        Transform panel = game.m_crafting;
        VhParts.Place(VhParts.Copy(panel.Find("Bkg"), Page), new Rect(17f, 6f, place.width - 34f, place.height - 16f));
        _station = VhParts.Words(game.m_craftingStationName, Page, new Rect(140f, 20f, place.width - 280f, 66f), 58f, TextAlignmentOptions.Center);
        _stationIcon = VhParts.Picture("Station", Page, new Rect(34f, 10f, 86f, 86f));
        var level = VhParts.Scaled(VhParts.Copy(game.m_craftingStationLevelRoot, Page), new Vector2(place.width - 122f, 10f), 1.34f);
        _stationLevel = level.gameObject;
        _stationLevelWords = level.GetComponentInChildren<TMP_Text>(true);

        _craftTab = VhScreen.Button(game.m_tabCraft, Page, new Rect(44f, 98f, 230f, 62f), "$menu_craft_tab");
        _upgradeTab = VhScreen.Button(game.m_tabUpgrade, Page, new Rect(288f, 98f, 230f, 62f), "$menu_upgrade_tab");
        VhParts.Place(VhParts.Copy(panel.Find("TabsButtons/TabBorder"), Page), new Rect(38f, 159f, place.width - 76f, 3f));
        _repair = VhParts.Copy(game.m_repairButton, Page);
        VhParts.Scaled(_repair, new Vector2(place.width - 128f, 94f), 0.98f);
        _glow = _repair.Find("Glow").GetComponent<Image>();

        float height = place.height - 198f;
        VhParts.Shade(panel.Find("RecipeList/Recipes").GetComponent<Image>(), Page, new Rect(38f, 168f, 430f, height));
        VhParts.Shade(panel.Find("Decription").GetComponent<Image>(), Page, new Rect(480f, 168f, place.width - 518f, height));
        _list = new VhList(Page, new Rect(43f, 173f, 420f, height - 10f));

        _icon = VhParts.Picture("Icon", Page, new Rect(498f, 184f, 118f, 118f));
        _name = VhParts.Words(game.m_recipeName, Page, new Rect(636f, 184f, 550f, 62f), 50f, TextAlignmentOptions.Left);
        _variant = VhScreen.Button(game.m_variantButton, Page, new Rect(636f, 250f, 170f, 52f), "$inventory_style");
        _text = VhParts.Words(game.m_recipeDecription, Page, new Rect(498f, 312f, 688f, 104f), 30f, TextAlignmentOptions.TopLeft);
        _first = VhParts.Words(game.m_recipeDecription, Page, new Rect(498f, 424f, 338f, 220f), 28f, TextAlignmentOptions.TopLeft);
        _second = VhParts.Words(game.m_recipeDecription, Page, new Rect(848f, 424f, 338f, 220f), 28f, TextAlignmentOptions.TopLeft);
        _kind = VhParts.Words(game.m_itemCraftType, Page, new Rect(498f, 646f, 688f, 42f), 32f, TextAlignmentOptions.Center);

        Transform originals = game.m_recipeRequirementList[0].transform.parent;
        var station = VhParts.Copy(originals.Find("level"), Page);
        VhParts.Scaled(station, new Vector2(496f, 700f), NeedScale);
        _stationNeeded = station.Find("MinLevel").gameObject;
        _stationNeededWords = _stationNeeded.GetComponentInChildren<TMP_Text>(true);
        _needs = Array.ConvertAll(game.m_recipeRequirementList, original => NewNeed(original));
        for (int i = 0; i < _needs.Length; i++)
            VhParts.Scaled((RectTransform)_needs[i].Icon.transform.parent, new Vector2(638f + i * 138f, 700f), NeedScale);

        _craft = VhParts.Copy(game.m_craftButton, Page);
        VhParts.Place(_craft, new Rect(496f, 850f, 690f, 92f));
        _craftWords = _craft.GetComponentInChildren<TMP_Text>(true);
        var colours = game.m_craftButton.GetComponent<ButtonTextColor>();
        _canCraft = DsPrivate.Get<Color>(colours, "m_defaultColor");
        _cannotCraft = colours.m_disabledColor;
        _craftWords.enableAutoSizing = true;
        _craftWords.fontSizeMin = 20f;
        _craftWords.fontSizeMax = 48f;
        _progress = VhParts.Copy(game.m_craftProgressPanel, Page);
        VhParts.Scaled(_progress, new Vector2(505f, 853f), 2.1f);
        _done = new VhBar(_progress.GetComponentInChildren<GuiBar>(true));
        foreach (var words in _progress.GetComponentsInChildren<TMP_Text>(true))
            words.text = Localization.instance.Localize("$inventory_craftingprog");
    }

    float Timer => DsPrivate.Get<float>(_game, "m_craftTimer");

    public override void Show(bool shown)
    {
        base.Show(shown);
        _check.Forget();
        if (!shown) Cancel();
    }

    public override void Dispose() => Cancel();

    public override void Step(float seconds)
    {
        _list.Step(seconds);
        _worked += Time.deltaTime;
    }

    public override void Touch(DsGesture gesture, Vector2 point, Player player)
    {
        _list.Touch(gesture, _root, point);
        if (gesture.Type != DsGestureType.Tap || !VhScreen.CanAct(_game, player)) return;
        if (_list.Holds(_root, point)) { Choose(point); return; }
        if (Pressed(_craftTab, point)) Behind(_game.OnTabCraftPressed);
        else if (Pressed(_upgradeTab, point)) Behind(_game.OnTabUpgradePressed);
        else if (Pressed(_repair, point)) Behind(() => DsPrivate.Call(_game, "OnRepairPressed"));
        else if (Pressed(_variant, point)) NextVariant();
        else if (Pressed(_craft, point)) Behind(() => DsPrivate.Call(_game, "OnCraftPressed"));
        else if (VhParts.Contains(_progress, _root, point)) DsPrivate.Call(_game, "OnCraftCancelPressed");
        else return;
        _worked = 0f;
        _check.Forget();
    }

    public override void Refresh(Player player)
    {
        float worked = _worked;
        _worked = 0f;
        if (!InventoryGui.IsVisible()) Run(player, worked);
        ShowList();
        ShowStation(player);
        ShowRecipe(player);
    }

    void Run(Player player, float seconds)
    {
        bool working = Timer >= 0f;
        if (working && !VhScreen.CanAct(_game, player)) Cancel();
        if (SomethingChanged(player))
        {
            Behind(() => DsPrivate.Call(_game, "UpdateCraftingPanel", false));
            DsPrivate.Call(_game, "UpdateRecipe", player, 0f);
        }
        if (working) DsPrivate.Call(_game, "UpdateRecipe", player, seconds);
    }

    bool SomethingChanged(Player player)
    {
        foreach (var item in player.GetInventory().GetAllItems())
        {
            _check.Add(item);
            _check.Add(item.m_stack);
            _check.Add(item.m_quality);
        }
        _check.Add(DsPrivate.Get<HashSet<string>>(player, "m_knownRecipes").Count);
        _check.Add(player.GetCurrentCraftingStation());
        _check.Add(ZInput.GetButton("AltPlace") || ZInput.GetButton("JoyLStick"));
        _check.Add(Pages > 1 ? (int)Time.fixedTime % Pages : 0);
        _check.Add(Timer >= 0f);
        return _check.Changed();
    }

    int Pages => (DsPrivate.Get<List<Piece.Requirement>>(_game, "m_reqList").Count + _needs.Length - 1) / _needs.Length;

    void Cancel()
    {
        if (!InventoryGui.IsVisible()) DsPrivate.Set(_game, "m_craftTimer", -1f);
    }

    void Behind(Action act)
    {
        if (InventoryGui.IsVisible()) { act(); return; }
        int group = _game.ActiveGroup;
        act();
        DsPrivate.Set(_game, "m_activeGroup", group);
        var groups = DsPrivate.Get<UIGroupHandler[]>(_game, "m_uiGroups");
        for (int i = 0; i < groups.Length; i++) groups[i].SetActive(i == group);
    }

    void Choose(Vector2 point)
    {
        for (int i = 0; i < _recipes.Count; i++)
        {
            if (!VhParts.Contains(_rows[i].Place, _root, point)) continue;
            DsPrivate.Call(_game, "SetRecipe", i, false);
            _check.Forget();
            return;
        }
    }

    void NextVariant()
    {
        var recipe = Picked<Recipe>(Chosen);
        if (recipe == null) return;
        var shared = recipe.m_item.m_itemData.m_shared;
        int next = DsPrivate.Get<int>(_game, "m_selectedVariant") + 1;
        DsPrivate.Set(_game, "m_selectedVariant", next % Mathf.Min(shared.m_variants, shared.m_icons.Length));
    }

    T Picked<T>(string field) => DsPrivate.Get<T>(DsPrivate.Get<object>(_game, "m_selectedRecipe"), field);

    void ShowList()
    {
        var available = DsPrivate.Get<IList>(_game, "m_availableRecipes");
        bool same = available.Count == _recipes.Count;
        for (int i = 0; same && i < available.Count; i++)
            same = _recipes[i] != null && _recipes[i] == DsPrivate.Get<GameObject>(available[i], Element);
        if (!same)
        {
            _recipes.Clear();
            foreach (object recipe in available) _recipes.Add(DsPrivate.Get<GameObject>(recipe, Element));
            while (_rows.Count < _recipes.Count) _rows.Add(NewRow(_rows.Count));
            for (int i = 0; i < _rows.Count; i++)
            {
                VhParts.Show(_rows[i].Place.gameObject, i < _recipes.Count);
                if (i < _recipes.Count) Fill(_rows[i], _recipes[i].transform, DsPrivate.Get<ItemDrop.ItemData>(available[i], Upgraded));
            }
            _list.Fit(_recipes.Count * Spacing);
        }
        for (int i = 0; i < _recipes.Count; i++)
            VhParts.Show(_rows[i].Selected, _recipes[i].transform.Find("selected").gameObject.activeSelf);
    }

    static void Fill(Row row, Transform original, ItemDrop.ItemData item)
    {
        var icon = original.Find("icon").GetComponent<Image>();
        var name = original.Find("name").GetComponent<TMP_Text>();
        var quality = original.Find("QualityLevel").GetComponent<TMP_Text>();
        bool worn = original.Find("Durability").gameObject.activeSelf;
        VhParts.Face(row.Icon, icon.sprite);
        VhParts.Tint(row.Icon, icon.color);
        VhParts.Say(row.Name, name.text);
        VhParts.Tint(row.Name, name.color);
        VhParts.Show(row.Quality.gameObject, quality.gameObject.activeSelf);
        VhParts.Say(row.Quality, quality.text);
        VhParts.Show(row.Durability.Whole, worn);
        if (worn) row.Durability.Set(item.GetDurabilityPercentage());
    }

    void ShowStation(Player player)
    {
        VhParts.Say(_station, _game.m_craftingStationName.text);
        VhParts.Show(_stationIcon.gameObject, _game.m_craftingStationIcon.gameObject.activeSelf);
        VhParts.Face(_stationIcon, _game.m_craftingStationIcon.sprite);
        VhParts.Show(_stationLevel, _game.m_craftingStationLevelRoot.gameObject.activeSelf);
        VhParts.Say(_stationLevelWords, _game.m_craftingStationLevel.text);
        Follow(_craftTab, _game.m_tabCraft);
        Follow(_upgradeTab, _game.m_tabUpgrade);
        bool repairs = player.GetCurrentCraftingStation() != null && _game.m_repairButton.gameObject.activeSelf;
        VhParts.Show(_repair.gameObject, repairs);
        if (!repairs) return;
        VhParts.Enable(_repair.GetComponent<Button>(), _game.m_repairButton.interactable);
        VhParts.Show(_glow.gameObject, _game.m_repairButtonGlow.gameObject.activeSelf);
    }

    static void Follow(RectTransform copy, Button original)
    {
        VhParts.Show(copy.gameObject, original.gameObject.activeSelf);
        VhParts.Enable(copy.GetComponent<Button>(), original.interactable);
    }

    void ShowRecipe(Player player)
    {
        var recipe = Picked<Recipe>(Chosen);
        bool any = recipe != null;
        VhParts.Show(_icon.gameObject, any);
        VhParts.Show(_name.gameObject, any);
        VhParts.Show(_text.gameObject, any);
        VhParts.Show(_first.gameObject, any);
        VhParts.Show(_second.gameObject, any);
        VhParts.Show(_kind.gameObject, any && _game.m_itemCraftType.gameObject.activeSelf);
        VhParts.Show(_variant.gameObject, any && _game.m_variantButton.gameObject.activeSelf);
        VhParts.Show(_stationNeeded, any && _game.m_minStationLevelIcon.gameObject.activeSelf);
        ShowNeeds(player, recipe);

        bool working = Timer >= 0f;
        VhParts.Show(_craft.gameObject, !working);
        VhParts.Show(_progress.gameObject, working);
        VhParts.Enable(_craft.GetComponent<Button>(), _game.m_craftButton.interactable);
        VhParts.Say(_craftWords, _game.m_craftButton.GetComponentInChildren<TMP_Text>(true).text);
        VhParts.Tint(_craftWords, _game.m_craftButton.interactable ? _canCraft : _cannotCraft);
        if (working) _done.Set(Timer / DsPrivate.Get<float>(_game.m_craftProgressBar, "m_maxValue"));
        if (!any) return;

        VhParts.Face(_icon, _game.m_recipeIcon.sprite);
        VhParts.Say(_name, _game.m_recipeName.text);
        var text = ItemText.Split(_game.m_recipeDecription.text);
        VhParts.Say(_text, text.Description);
        if (_first.text != text.First || _second.text != text.Second)
        {
            VhParts.Say(_first, text.First);
            VhParts.Say(_second, text.Second);
            VhParts.SameSize(_first, _second);
        }
        VhParts.Say(_kind, _game.m_itemCraftType.text);
        if (!_stationNeeded.activeSelf) return;
        VhParts.Say(_stationNeededWords, _game.m_minStationLevelText.text);
        var station = player.GetCurrentCraftingStation();
        bool low = int.TryParse(_game.m_minStationLevelText.text, out int least) && (station == null || station.GetLevel() < least);
        VhParts.Tint(_stationNeededWords, low && VhParts.Flash ? Color.red : DsPrivate.Get<Color>(_game, "m_minStationLevelBasecolor"));
    }

    void ShowNeeds(Player player, Recipe recipe)
    {
        for (int i = 0; i < _needs.Length; i++)
        {
            Transform original = _game.m_recipeRequirementList[i].transform;
            var picture = original.Find("res_icon").GetComponent<Image>();
            bool shown = recipe != null && picture.gameObject.activeSelf;
            VhParts.Show(_needs[i].Icon, shown);
            VhParts.Show(_needs[i].Name, shown);
            VhParts.Show(_needs[i].Amount.gameObject, shown);
            if (!shown) continue;
            var amount = original.Find("res_amount").GetComponent<TMP_Text>();
            VhParts.Face(_needs[i].Picture, picture.sprite);
            VhParts.Say(_needs[i].Words, original.Find("res_name").GetComponent<TMP_Text>().text);
            VhParts.Say(_needs[i].Amount, amount.text);
            VhParts.Tint(_needs[i].Amount, Missing(player, picture.sprite, amount.text) && VhParts.Flash ? Color.red : Color.white);
        }
    }

    bool Missing(Player player, Sprite icon, string amount)
    {
        if (ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoCraftCost)) return false;
        foreach (var need in DsPrivate.Get<List<Piece.Requirement>>(_game, "m_reqList"))
        {
            var item = need.m_resItem.m_itemData;
            if (item.GetIcon() == icon) return player.GetInventory().CountItems(item.m_shared.m_name) < int.Parse(amount);
        }
        return false;
    }

    bool Pressed(RectTransform button, Vector2 point) =>
        VhParts.Contains(button, _root, point) && button.GetComponent<Button>().interactable;

    Row NewRow(int index)
    {
        var place = VhParts.Copy(_game.m_recipeElementPrefab.transform, _list.Contents);
        VhParts.Scaled(place, new Vector2(0f, index * Spacing), RowScale);
        VhParts.OnLayer(place, _layer);
        return new Row
        {
            Place = place,
            Icon = place.Find("icon").GetComponent<Image>(),
            Name = place.Find("name").GetComponent<TMP_Text>(),
            Quality = place.Find("QualityLevel").GetComponent<TMP_Text>(),
            Selected = place.Find("selected").gameObject,
            Durability = new VhBar(place.Find("Durability").GetComponent<GuiBar>()),
        };
    }

    Need NewNeed(GameObject original)
    {
        var place = VhParts.Copy(original.transform, Page);
        return new Need
        {
            Icon = place.Find("res_icon").gameObject,
            Name = place.Find("res_name").gameObject,
            Picture = place.Find("res_icon").GetComponent<Image>(),
            Words = place.Find("res_name").GetComponent<TMP_Text>(),
            Amount = place.Find("res_amount").GetComponent<TMP_Text>(),
        };
    }
}
#endif
