#if UNITY_ANDROID && !UNITY_EDITOR
using System.Collections.Generic;
using TeamCherry.NestedFadeGroup;
using UnityEngine;
using UnityEngine.UI;
using TmpText = TMProOld.TextMeshPro;
using TmpAlign = TMProOld.TextAlignmentOptions;

public sealed class DsMenuLayout
{
    const float Left = -4.45f;
    const float Right = 12.55f;
    const float ToolButton = 3.3f;
    const float Bottom = -14.55f;
    const float NextLine = 0.78f;
    const float InFront = -4f;
    const float NameUnderTab = -2.24f;

    readonly Transform _menu;
    readonly Vector3 _origin;

    public bool HealthInCorner { get; }

    public DsMenuPrompt ShowCompleted { get; private set; }
    public DsMenuPrompt ChangeCrest { get; private set; }
    public DsMenuPrompt SelectCrest { get; private set; }
    public DsMenuPrompt CancelCrest { get; private set; }
    public DsMenuPrompt Reload { get; private set; }
    public DsMenuPrompt CustomToggle { get; private set; }
    public DsMenuPrompt Markers { get; private set; }
    public DsMenuPrompt ZoomOut { get; private set; }
    public DsMenuPrompt Reset { get; private set; }
    public DsMenuPrompt CancelMarkers { get; private set; }
    public DsMenuPrompt Key { get; private set; }
    public GameObject MapKey { get; private set; }
    public DsMapArrows MapArrows { get; private set; }
    public TmpText CrestTitle { get; private set; }
    public TmpText CrestName { get; private set; }
    public readonly List<DsMenuPrompt> Prompts = new List<DsMenuPrompt>();
    readonly List<DsMenuText> _texts = new List<DsMenuText>();

    public DsMenuLayout(Transform menu, bool healthInCorner)
    {
        _menu = menu;
        _origin = menu.position;
        HealthInCorner = healthInCorner;
        Frame();
        Inventory();
        Tools();
        Quests();
        Journal();
        Map();
    }

    public void Fit()
    {
        foreach (var prompt in Prompts) prompt.Fit();
        foreach (var text in _texts) text.Fit();
    }

    void Frame()
    {
        At("Border/Inv_Border_TopLeft", 1.97f, -1.88f, -4.5f);
        At("Border/Inv_Border_TopRight", 12.44f, -0.83f, -4.5f);
        At("Border/Inv_Border_BottomLeft", -4.25f, -13.84f, -4.5f);
        At("Border/Inv_Border_BottomRight", 6.45f, -13.33f, -4.5f);
        At("Border/Pane Name", -0.81f, -1.26f, -5f);
        At("Border/PaneListDisplay", 6.75f, 0.36f, 0f).localScale = new Vector3(1.17f, 1.17f, 1f);
        if (HealthInCorner) MakeRoomForHealth();
        else EndLineBeforeTabs();
        Off("Border/Arrows", "Border/PaneListDisplay/Arrows", "Border/Menu_Border_Black", "Border/border left",
            "Border/border bottom", "Border/border top", "Border/backboard", "Border/Inventory ScreenPlane");
    }

    void MakeRoomForHealth()
    {
        Off("Border/Inv_Border_TopLeft", "Border/border right");
        Find("Border/Pane Name").GetComponent<TmpText>().alignment = TmpAlign.Top;
    }

    public void PutNameUnder(float x)
    {
        var name = Find("Border/Pane Name");
        name.localPosition = new Vector3(x - _menu.position.x, NameUnderTab, name.localPosition.z);
    }

    void EndLineBeforeTabs()
    {
        var cover = At("Border/border right", 5.6f, 1.18f, -7f);
        cover.localScale = new Vector3(64f, 14f, 1f);
        cover.localEulerAngles = new Vector3(0f, 0f, -4.4f);
        cover.GetComponent<SpriteRenderer>().sortingOrder =
            Find("Border/Inv_Border_TopLeft").GetComponent<Renderer>().sortingOrder;
    }

    void Inventory()
    {
        At("Inv/Inv_Items", 3.6f, 0f, -1f);
        At("Inv/Divider L", 2.1f, -6.2f, -4.26f);
        At("Inv/Description Pane", 5.95f, -10.15f, 0f);
        At("Inv/Button Prompts", 11.2f, -14.35f, -3.3f);
        Off("Inv/Divider R");
        Window("Inv", "Inv/Equipment", 3.4f, -2.2f, -9.3f);
        At("Inv/Arrow Down", 6.5f, -9.35f, -2f);
        Text("Inv/Description Pane/Text Desc", 3.5f);
        Extras("Inv", "Inv", 0.6f, -2.3f, 0.8f);
    }

    void Quests()
    {
        const string pane = "Quests/Description Pane";
        At(pane, 4.9f, -11f, 0f);
        Off(pane + "/Spacer (1)");
        Text(pane + "/Text Desc", 2.3f);
        Find(pane + "/Bottom Section").GetComponent<LayoutElement>().ignoreLayout = true;
        At(pane + "/Bottom Section", 6.3f, -3.4f, -2.3f).localScale = new Vector3(0.8f, 0.8f, 1f);
        Off("Quests/Divider");
        Window("Quests", "Quests/Quest List", 4.9f, -2f, -9.9f);
        At("Quests/Arrow Down", 3.85f, -10.6f, -2f);
        ShowCompleted = Prompt("Quests/Toggle Completed Action", Left, Bottom, false);
    }

    void Journal()
    {
        At("Journal/Enemy List Parent", 3.4f, 0f, 0f);
        At("Journal/Enemy Sprite", 7.6f, -4.4f, -2.3f);
        At("Journal/Light", 7.6f, -4.4f, -2.27f);
        At("Journal/Text Name", 7.5f, -7.9f, -3.3f);
        At("Journal/Text Desc", 7.3f, -14.1f, -3.3f);
        At("Journal/Notes Desc", 7.6f, -12.6f, -3.3f);
        Text("Journal/Text Desc", 2.9f);
        Off("Journal/divider", "Journal/divider (1)", "Journal/Next Action", "Journal/Return Action");
        var list = Find("Journal/Enemy List Parent").GetComponentInChildren<ScrollView>(true).transform;
        Window("Journal", Path(list), list.localPosition.x, -2.5f, -12.9f);
        At("Journal/Arrow Up", -1.9f, -1.9f, -3f);
        At("Journal/Arrow Down", -1.9f, -13.2f, -3f);
    }

    void Tools()
    {
        Window("Tools/Tool Group", "Tools/Tool Group/Tool List", 2.6f, -2.05f, -8.5f);
        At("Tools/Tool Group/Arrow Up", 8.4f, -0.9f, -3f);
        At("Tools/Tool Group/Arrow Down", 8.4f, -8.75f, -3f);
        At("Tools/Crest List", -0.75f, -7.6f, -1.5f);

        const string panel = "Tools/Tool Group/Tool Description Panel";
        const string stack = panel + "/Layout Stack";
        At(panel, 0f, 0f, 0f);
        var divider = At(panel + "/Divider", 8.6f, -9.3f, -4.26f);
        divider.localEulerAngles = Vector3.zero;
        divider.localScale = new Vector3(5f, 1.37f, 1.37f);
        Object.DestroyImmediate(Find(stack).GetComponent<VerticalLayoutGroup>());
        Object.DestroyImmediate(Find(stack).GetComponent<ContentSizeFitter>());
        At(stack, 0f, 0f, 0f);
        At(stack + "/Icon Spacer", 4.55f, -10.3f, 0f);
        var name = At(stack + "/Text Name", 6.3f, -10f, -3.3f);
        Size(name, 6.6f, 0.81f);
        name.GetComponent<TmpText>().alignment = TmpAlign.TopLeft;
        Size(At(stack + "/Text Desc", 6.3f, -10.9f, -3.3f), 6.6f, 9f);
        Text(stack + "/Text Desc", 3.4f);
        Extras("Tools", panel, 2.4f, -3.27f, 0.7f);

        const string unlock = panel + "/Socket Unlock Desc Extra";
        At(unlock, 0f, 0f, 1.5f * InFront);
        At(unlock + "/Slot Icon", 5.9f, -11.8f, -1.5f);
        At(unlock + "/Button Prompt", 10f, -11.25f, -1f);
        At(unlock + "/Crest Socket Unlocker", 10f, -13.25f, 2f);
        At(panel + "/Unlocker Item Break Flash", 10f, -13.25f, InFront);

        UseHint(panel);
        ExtraSlots();

        var button = Find("Tools/Change Crest Prompt/Change Crest Button/Change Crest Action");
        At("Tools/Change Crest Prompt", -3.9f, Bottom + 0.71f, -30.13f);
        ChangeCrest = Prompt(Path(button), Left + 1.15f, Bottom, false);
        SelectCrest = Prompt("Tools/Select Crest Action", Left, Bottom, false);
        CancelCrest = Prompt("Tools/Cancel Action", Right, Bottom, true);

        Object.DestroyImmediate(Find("Tools/Prompts BR").GetComponent<VerticalLayoutGroup>());
        Object.DestroyImmediate(Find("Tools/Prompts BR").GetComponent<ContentSizeFitter>());
        Off("Tools/Prompts BR/Equip Action/ActionButtonIcon", "Tools/Prompts BR/Equip Action/Text");
        Reload = Prompt("Tools/Prompts BR/Reload Action", ToolButton, Bottom, true);
        CustomToggle = Prompt("Tools/Prompts BR/Custom Toggle Action", ToolButton, Bottom, true);

        CrestHeader();
    }

    void UseHint(string panel)
    {
        var tools = Find("Tools").GetComponent<InventoryItemToolManager>();
        var hint = new Vector2(4.55f, -13.35f);
        var cost = new Vector2(2.8f, -12.95f);
        foreach (Transform part in At(panel + "/Button Prompt", hint.x, hint.y, 0f))
            part.localPosition += new Vector3(0f, 0f, -3.3f);
        At(panel + "/Currency Counters", cost.x, cost.y, -2.3f);
        DsPrivate.Set(tools, "buttonPromptCurrencyAltPos", hint);
        DsPrivate.Set(tools, "currencyPromptAltPos", cost);
    }

    void ExtraSlots()
    {
        const string path = "Tools/Tool Group/Floating Slots";
        var at = At(path, 1.45f, -2.6f, -1.6f);
        at.localScale = new Vector3(1.05f, 1.05f, 1f);
        at.localEulerAngles = new Vector3(0f, 0f, 90f);
        foreach (var slot in at.GetComponentsInChildren<InventoryToolCrestSlot>(true))
            slot.transform.localEulerAngles = new Vector3(0f, 0f, -90f);
        foreach (object config in DsPrivate.Get<System.Array>(at.GetComponent<InventoryFloatingToolSlots>(), "configs"))
        {
            var offset = DsPrivate.Get<Vector2>(config, "PositionOffset");
            DsPrivate.Set(config, "PositionOffset", new Vector2(-offset.y, offset.x));
        }
    }

    void CrestHeader()
    {
        var source = Find("Tools/Crest Group/Crest Name");
        var group = Find("Tools/Tool Group");
        CrestTitle = Header(source, group, "Crest Title", -1.93f, 4.6f);
        CrestName = Header(source, group, "Crest Heading", -2.62f, 7.6f);
    }

    static TmpText Header(Transform source, Transform group, string name, float y, float size)
    {
        var copy = Object.Instantiate(source.gameObject, group);
        copy.name = name;
        copy.transform.localPosition = new Vector3(-4.26f, y, -3.3f);
        var rect = copy.GetComponent<RectTransform>();
        rect.pivot = new Vector2(0f, 0.5f);
        rect.sizeDelta = new Vector2(8f, 1f);
        var text = copy.GetComponent<TmpText>();
        text.alignment = TmpAlign.Left;
        text.fontSize = size;
        text.enableWordWrapping = false;
        return text;
    }

    void Map()
    {
        var picker = Find("Map/World Map/Map Markers");
        picker.SetParent(Find("Map"), false);
        picker.localPosition = new Vector3(0f, -0.53f, -30f);
        Off("Map/Map Markers/Pane R", "Map/Map Markers/Pane L");
        var arrows = Find("Map/World Map/Pan Arrows");
        arrows.SetParent(Find("Map"), false);
        MapArrows = new DsMapArrows(arrows, new Vector2(4.05f, -7f), Rect.MinMaxRect(-4.55f, -13.4f, 12.7f, -1.7f));
        Off("Map/World Map", "Map/Map Key", "Map/No_Map_symbol");
        var source = Find("Map/Marker Change Action");
        Markers = Words(source, "Markers", "CTRL_MARKERS", Left, Bottom, false);
        ZoomOut = Words(source, "Zoom Out", "CTRL_ZOOM_OUT", Right, Bottom, true);
        Key = Words(source, "Key", null, Right, Bottom + NextLine, true);
        Reset = Words(source, "Reset", null, Left, Bottom + NextLine, false);
        CancelMarkers = Words(source, "Cancel", "CTRL_CANCEL", Right, Bottom, true);
        Off("Map/Marker Change Action");
        MapKey = At("Map/Map Key", -4.5f, HealthInCorner ? -7.95f : -7.5f, 0f).gameObject;
    }

    DsMenuPrompt Words(Transform source, string name, string key, float x, float y, bool right)
    {
        var copy = Object.Instantiate(source.gameObject, Find("Map"));
        copy.name = name;
        foreach (var behaviour in copy.GetComponents<MonoBehaviour>()) Object.DestroyImmediate(behaviour);
        var text = copy.transform.Find("Text");
        var words = text.GetComponent<SetTextMeshProGameText>();
        if (key != null) words.Text = new TeamCherry.Localization.LocalisedString("UI", key);
        else
        {
            Object.DestroyImmediate(words);
            text.GetComponent<TmpText>().text = name;
        }
        copy.SetActive(true);
        return Prompt("Map/" + name, x, y, right);
    }

    DsMenuPrompt Prompt(string path, float x, float y, bool right)
    {
        var root = Find(path);
        foreach (string part in new[] { "ActionButtonIcon", "Backboard" })
        {
            var extra = root.Find(part);
            if (extra != null) extra.gameObject.SetActive(false);
        }
        var prompt = new DsMenuPrompt(root, root.Find("Text").GetComponent<TmpText>(), (Vector2)_origin + new Vector2(x, y), right);
        Prompts.Add(prompt);
        return prompt;
    }

    void Window(string pane, string path, float x, float top, float bottom)
    {
        var list = Find(path);
        var view = list.GetComponent<ScrollView>();
        var bounds = DsPrivate.Get<Bounds>(view, "viewBounds");
        float up = top - bounds.max.y, down = bottom - bounds.min.y, across = x - list.localPosition.x;

        foreach (var mask in Find(pane).GetComponentsInChildren<MaskByYPos>(true))
        {
            DsPrivate.Set(mask, "aboveYPos", DsPrivate.Get<float>(mask, "aboveYPos") + up);
            DsPrivate.Set(mask, "belowYPos", DsPrivate.Get<float>(mask, "belowYPos") + down);
        }
        Move(DsPrivate.Get<NestedFadeGroupBase>(view, "topGradient"), across, up);
        Move(Arrow(view, "upArrow"), across, up);
        Move(DsPrivate.Get<NestedFadeGroupBase>(view, "bottomGradient"), across, down);
        Move(Arrow(view, "downArrow"), across, down);

        bounds.center += new Vector3(across, 0f, 0f);
        bounds.SetMinMax(new Vector3(bounds.min.x, bottom, bounds.min.z), new Vector3(bounds.max.x, top, bounds.max.z));
        DsPrivate.Set(view, "viewBounds", bounds);
        list.localPosition = new Vector3(x, list.localPosition.y, list.localPosition.z);
    }

    static Component Arrow(ScrollView view, string name)
    {
        var arrow = DsPrivate.Get<InvAnimateUpAndDown>(view, name);
        return arrow != null ? arrow.transform.parent : null;
    }

    static void Move(Component part, float x, float y)
    {
        if (part != null) part.transform.localPosition += new Vector3(x, y, 0f);
    }

    void Text(string path, float height)
    {
        _texts.Add(new DsMenuText(Find(path).GetComponent<TmpText>(), height));
    }

    void Extras(string pane, string parent, float x, float y, float scale)
    {
        var place = new GameObject("DsExtras").transform;
        place.SetParent(Find(parent), false);
        place.localPosition = new Vector3(x, y, InFront);
        place.localScale = new Vector3(scale, scale, 1f);
        foreach (var item in Find(pane).GetComponentsInChildren<InventoryItemExtraDescription>(true))
            DsPrivate.Set(item, "descSectionParent", place);
    }

    static void Size(Transform text, float width, float height)
    {
        text.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height);
    }

    Transform At(string path, float x, float y, float z)
    {
        var at = Find(path);
        at.localPosition = new Vector3(x, y, z);
        return at;
    }

    void Off(params string[] paths)
    {
        foreach (string path in paths) Find(path).gameObject.SetActive(false);
    }

    public Transform Find(string path)
    {
        var found = _menu.Find(path);
        if (found == null) throw new MissingReferenceException("Menu has no '" + path + "'");
        return found;
    }

    string Path(Transform at)
    {
        string path = at.name;
        for (var up = at.parent; up != _menu; up = up.parent) path = up.name + "/" + path;
        return path;
    }
}
#endif
