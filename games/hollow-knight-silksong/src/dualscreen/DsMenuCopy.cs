#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using GlobalEnums;
using TeamCherry.NestedFadeGroup;
using UnityEngine;

public sealed class DsMenuCopy : IDsMenuCopy
{
    public const int Inv = 0, Crest = 1, Tasks = 2, Journal = 3, Map = 4;
    public static readonly string[] Ids = { "inventory", "tools", "tasks", "journal", "map" };

    static readonly Vector3 Inside = new Vector3(-4.05f, 7.37f, 2.30f);
    const int SettleFrames = 4;
    const float SharedSeconds = 1f;

    readonly GameObject _holder;
    readonly InventoryPaneList _list;
    readonly InventoryPaneList _native;
    readonly DsMenuShared _shared = new DsMenuShared();
    readonly PlayerData _player;
    InventoryPane _pane;
    int _frames;
    float _sharedUntil;
    float _nextCheck;
    long _seen;
    bool _cursorHidden;

    public DsMenuLayout Layout { get; private set; }
    public InventoryWideMap WideMapPrefab { get; private set; }
    public DsMarkerPicker Picker { get; private set; }
    public DsPinView Pins { get; private set; }
    public int Index { get; private set; } = -1;
    public InventoryPane Pane => _pane;
    public InventoryItemManager Manager { get; private set; }
    public InventoryItemToolManager Tools { get; private set; }
    public InventoryToolCrestList Crests { get; private set; }
    public Transform Menu => _list.transform;
    public bool Ready => _frames >= SettleFrames;
    public bool Stale => _holder == null || _native == null || !PlayerData.HasInstance ||
                         !ReferenceEquals(_player, PlayerData.instance);
    public bool NativeOpen => _player.isInventoryOpen;
    public bool SwitchingCrest => Crests.IsSwitchingCrests;

    public static DsMenuCopy TryCreate(bool healthInCorner)
    {
        var native = DsPrivate.Static<InventoryPaneList>(typeof(InventoryPaneList), "_instance");
        if (native == null) return null;
        InventoryPaneList template = null;
        foreach (var list in Resources.FindObjectsOfTypeAll<InventoryPaneList>())
            if (!list.gameObject.scene.IsValid()) template = list;
        return template != null ? new DsMenuCopy(template, native, healthInCorner) : null;
    }

    DsMenuCopy(InventoryPaneList template, InventoryPaneList native, bool healthInCorner)
    {
        _native = native;
        _player = PlayerData.instance;
        _holder = new GameObject("DsMenuCopy");
        _holder.SetActive(false);
        UnityEngine.Object.DontDestroyOnLoad(_holder);
        _holder.transform.position = DsGameMenu.Place;
        try
        {
            var menu = UnityEngine.Object.Instantiate(template.gameObject, _holder.transform);
            menu.transform.localPosition = Inside;
            _list = menu.GetComponent<InventoryPaneList>();
            Detach(menu);
            Layout = new DsMenuLayout(menu.transform, healthInCorner);
            Tools = menu.GetComponentInChildren<InventoryItemToolManager>(true);
            Crests = menu.GetComponentInChildren<InventoryToolCrestList>(true);
            CentreCrestMode();
            _native.OpeningInventory += Release;
            Touch();
            WithNativeInstance(() => _holder.SetActive(true));
            LabelCompleted(false);
        }
        catch
        {
            Destroy();
            throw;
        }
    }

    void Detach(GameObject menu)
    {
        var map = menu.GetComponentInChildren<InventoryMapManager>(true);
        WideMapPrefab = DsPrivate.Get<InventoryWideMap>(map, "wideMapPrefab");
        Picker = new DsMarkerPicker(menu.GetComponentInChildren<MapMarkerMenu>(true));
        Pins = new DsPinView(map);
        map.gameObject.AddComponent<DsMapAvailable>();
        UnityEngine.Object.DestroyImmediate(map);
        Counters(menu);
        Remove<PlayMakerFSM>(menu);
        Remove<EventRegister>(menu);
        Remove<InventoryPaneInput>(menu);
        Remove<MapMarkerMenu>(menu);
        foreach (var pane in menu.GetComponentsInChildren<InventoryPane>(true))
            DsPrivate.Set(pane, "hasNewPDBool", "");
        menu.GetComponentInChildren<InventoryItemQuestManager>(true).enabled = false;
    }

    static void Counters(GameObject menu)
    {
        foreach (var counter in menu.GetComponentsInChildren<CurrencyCounter>(true))
        {
            var limit = DsPrivate.Get<TextBridge>(counter, "limitTextMesh");
            if (limit != null) limit.Text = string.Format(limit.Text, GlobalSettings.Gameplay.GetCurrencyCap(
                DsPrivate.Get<CurrencyType>(counter, "currencyType")));
            foreach (string change in new[] { "addTextMesh", "subTextMesh" })
            {
                var words = DsPrivate.Get<TextBridge>(counter, change);
                if (words != null) words.gameObject.SetActive(false);
            }
        }
        Remove<CurrencyCounter>(menu);
        Remove<CurrencyCounterIcon>(menu);
    }

    void Amounts()
    {
        foreach (var amount in _list.GetPane(Inv).GetComponentsInChildren<DisplayItemAmount>(true))
        {
            DsPrivate.Set(amount, "playerData", _player);
            DsPrivate.Call(amount, "Refresh");
            foreach (var fitter in amount.GetComponentsInChildren<TextMeshProContainerFitter>(true)) fitter.SetLayoutAll();
        }
    }

    public void LabelCompleted(bool shown)
    {
        var quests = _list.GetComponentInChildren<InventoryItemQuestManager>(true);
        var words = DsPrivate.Get<TeamCherry.Localization.LocalisedString>(
            quests, shown ? "toggleCompletedOffText" : "toggleCompletedOnText");
        DsPrivate.Call(quests, "SetToggleCompletedText", (string)words);
    }

    static void Remove<T>(GameObject menu) where T : Component
    {
        foreach (var part in menu.GetComponentsInChildren<T>(true)) UnityEngine.Object.DestroyImmediate(part);
    }

    void CentreCrestMode()
    {
        Vector2 home = Crests.transform.localPosition;
        DsPrivate.Set(Crests, "crestModeSwitchOffset", new Vector2(4.26f, -7f) - home);
    }

    void WithNativeInstance(Action action)
    {
        try { action(); }
        finally { DsPrivate.SetStatic(typeof(InventoryPaneList), "_instance", _native); }
    }

    public void Touch()
    {
        _shared.Take();
        _sharedUntil = Time.unscaledTime + SharedSeconds;
    }

    public event Action Yielding;

    public void Release()
    {
        if (!_shared.Ours && !Unsettled) return;
        Yielding?.Invoke();
        DsPrivate.Get<InventoryItemToolTween>(Tools, "tweenTool").Cancel();
        _shared.GiveBack();
    }

    public void Destroy()
    {
        if (_native != null) _native.OpeningInventory -= Release;
        if (_holder != null)
        {
            _shared.Take();
            DsMenuShared.KeepUpgradeJump(() =>
                WithNativeInstance(() => UnityEngine.Object.DestroyImmediate(_holder)));
        }
        _shared.GiveBack();
    }

    public bool Available(int index)
    {
        var pane = _list.GetPane(index);
        return pane.IsAvailable && !CheatManager.IsInventoryPaneHidden((InventoryPaneList.PaneTypes)index);
    }

    public int FirstAvailable(int index)
    {
        for (int i = 0; i < Ids.Length; i++)
        {
            int at = (index + i) % Ids.Length;
            if (Available(at)) return at;
        }
        return -1;
    }

    public void Open(int index)
    {
        index = FirstAvailable(index);
        if (index < 0 || index == Index) return;
        Touch();
        var old = _pane;
        var next = _list.GetPane(index);
        next.gameObject.SetActive(true);
        Manager = next.GetComponent<InventoryItemManager>();
        DsMenuShared.WithoutNewItemJump(() =>
        {
            _pane = _list.SetCurrentPane(index, old);
            Index = index;
            Fade(_pane.transform);
            Fade(Layout.Find("Border"));
            Fade(Layout.Find("Border/PaneListDisplay"));
            if (Manager != null) Manager.SetSelected(InventoryItemManager.SelectedActionType.Default);
        });
        if (old != null && old != _pane) old.gameObject.SetActive(false);
        ShowCursor();
        _seen = Signature();
    }

    static void Fade(Transform group) { group.GetComponent<NestedFadeGroupBase>().AlphaSelf = 1f; }

    void ShowCursor()
    {
        if (Manager == null || Manager.CurrentSelected == null) return;
        DsPrivate.Get<InventoryCursor>(Manager, "cursor").ActivateIfNotActive();
    }

    public bool Unsettled => Index == Crest && (Busy || SwitchingCrest);

    public bool Busy => Tools.EquipState != InventoryItemToolManager.EquipStates.None ||
                        Tools.ShowingToolMsg || Tools.ShowingCrestMsg || Tools.ShowingCursedMsg;

    public void Refresh()
    {
        if (!Available(Index))
        {
            int from = Index;
            Index = -1;
            Open(from);
            return;
        }
        Touch();
        if (Index == Inv) Amounts();
        var view = _pane.GetComponentInChildren<ScrollView>();
        Vector3 scrolled = view != null ? view.transform.localPosition : Vector3.zero;
        DsMenuShared.WithoutNewItemJump(() =>
        {
            _list.SetCurrentPane(Index, null);
            if (Manager != null) Manager.SetSelected(InventoryItemManager.SelectedActionType.Previous);
        });
        if (view != null) view.transform.localPosition = scrolled;
        ShowCursor();
        _seen = Signature();
    }

    public void ResetPane()
    {
        Touch();
        _pane.PaneEnd();
        Refresh();
    }

    public void Select(InventoryItemSelectable item)
    {
        Touch();
        Manager.SetSelected(item, null);
        ShowCursor();
    }

    public void Tick()
    {
        _frames++;
        if (!Ready) return;
        if (_shared.Ours && Time.unscaledTime >= _sharedUntil) _shared.GiveBack();
        Layout.Fit();
        if (Index < 0 || NativeOpen) return;
        if (Layout.HealthInCorner) NameUnderTab();
        if (Index == Crest) TickCrest();
        HideScrolledCursor();
        if (Time.unscaledTime < _nextCheck || (Index == Crest && Busy)) return;
        _nextCheck = Time.unscaledTime + 0.25f;
        if (Signature() != _seen) Refresh();
    }

    void HideScrolledCursor()
    {
        if (Manager == null || Manager.CurrentSelected == null) return;
        var list = Manager.CurrentSelected.GetComponentInParent<ScrollView>();
        bool seen = list == null || DsMenuTouch.Inside(list, Manager.CurrentSelected.transform.position, 0.5f);
        if (seen && !_cursorHidden) return;
        DsPrivate.Get<InventoryCursor>(Manager, "cursor").GetComponent<NestedFadeGroupBase>().AlphaSelf = seen ? 1f : 0f;
        _cursorHidden = !seen;
    }

    void TickCrest()
    {
        bool named = Crests.CurrentCrest.CrestData.DisplayName.Exists;
        Layout.CrestTitle.text = named ? _pane.DisplayName : "";
        Layout.CrestName.text = named ? Crests.CurrentCrest.DisplayName.ToUpper() : "";
        var group = DsPrivate.Get<NestedFadeGroupBase>(Tools, "toolGroup");
        var cursor = DsPrivate.Get<InventoryCursor>(Manager, "cursor");
        if (SwitchingCrest || group.AlphaSelf < 1f || cursor.gameObject.activeSelf) return;
        var slot = Manager.CurrentSelected as InventoryToolCrestSlot;
        bool gone = slot != null && !Crests.CurrentCrest.HasSlot(slot);
        Touch();
        DsMenuShared.WithoutNewItemJump(() => Manager.SetSelected(
            gone ? InventoryItemManager.SelectedActionType.LeftMost : InventoryItemManager.SelectedActionType.Previous));
        ShowCursor();
    }

    public void Forget() { _seen = 0; }

    long Signature()
    {
        var player = _player;
        long sum = 17;
        void Add(long value) { unchecked { sum = sum * 31 + value; } }
        Add(CollectableItemManager.Version);
        Add(ToolItemManager.Version);
        Add(QuestManager.Version);
        Add(player.atBench ? 1 : 0);
        Add(player.CurrentCrestID != null ? player.CurrentCrestID.GetHashCode() : 0);
        Add(player.geo);
        Add(player.ShellShards);
        Add(player.heartPieces);
        Add(player.silkSpoolParts);
        Add(player.nailUpgrades);
        for (int i = 0; i < Ids.Length; i++) Add(Available(i) ? 1 : 0);
        if (Index != Journal) return sum;
        foreach (var kill in player.EnemyJournalKillData.Dictionary) Add(kill.Value.Kills);
        return sum;
    }

    List<InventoryPaneListItem> Tabs => DsPrivate.Get<List<InventoryPaneListItem>>(
        DsPrivate.Get<InventoryPaneListDisplay>(_list, "paneListDisplay"), "items");

    int PageOf(InventoryPaneListItem tab) => _list.GetPaneIndex(DsPrivate.Get<InventoryPane>(tab, "currentPane"));

    void NameUnderTab()
    {
        foreach (var tab in Tabs)
            if (tab.gameObject.activeInHierarchy && PageOf(tab) == Index) Layout.PutNameUnder(tab.transform.position.x);
    }

    public int TabAt(Vector2 world)
    {
        int best = -1;
        float nearest = 1.1f;
        foreach (var item in Tabs)
        {
            if (!item.gameObject.activeInHierarchy) continue;
            Vector2 off = (Vector2)item.transform.position - world;
            if (Mathf.Abs(off.y) > 1.3f || Mathf.Abs(off.x) > nearest) continue;
            nearest = Mathf.Abs(off.x);
            best = PageOf(item);
        }
        return best;
    }
}

public sealed class DsMapAvailable : MonoBehaviour, IInventoryPaneAvailabilityProvider
{
    public bool IsAvailable() => PlayerData.instance.HasAnyMap;
}
#endif
