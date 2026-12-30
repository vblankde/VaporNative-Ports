#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
using VaporNative.Controllers;
using EquipStates = InventoryItemToolManager.EquipStates;

public sealed class DsMenuTouch
{
    const float HoldDelay = 0.15f;
    const float Slack = 0.35f;
    const float SwipePixels = 60f;

    readonly DsMenuCopy _copy;
    readonly TwoTap _taps = new TwoTap();
    InventoryItemSelectable _down;
    ScrollView _scroll;
    Vector2 _start;
    float _speed;
    float _holdAt;
    bool _holding, _reloading, _spent;
    string _crestBefore;

    public DsMenuTouch(DsMenuCopy copy) { _copy = copy; }

    static bool HeroFree => HeroController.instance.CanOpenInventory();

    public void Cancel()
    {
        LetGo();
        _taps.Clear();
        _down = null;
        _scroll = null;
        _speed = 0f;
        if (_copy.Unsettled) _copy.ResetPane();
    }

    public void OnGesture(DsGesture g, Vector2 world, float unitsPerPixel)
    {
        switch (g.Type)
        {
            case DsGestureType.Down: Down(g.Position, world); break;
            case DsGestureType.Drag: Drag(g, unitsPerPixel); break;
            case DsGestureType.Up: LetGo(); break;
            case DsGestureType.Fling: Fling(g, unitsPerPixel); break;
            case DsGestureType.Tap: Tap(world); break;
        }
    }

    void Down(Vector2 at, Vector2 world)
    {
        _start = at;
        _speed = 0f;
        _spent = false;
        _holdAt = 0f;
        _scroll = _copy.Pane.GetComponentInChildren<ScrollView>();
        if (_scroll != null && !Inside(_scroll, world, 1f)) _scroll = null;
        _down = ItemAt(world);
        _taps.Press(_copy.Pane, _down);
        if (_copy.Index == DsMenuCopy.Crest && _copy.Layout.Reload.Hit(world) && HeroFree)
        {
            _copy.Touch();
            _reloading = _copy.Manager.ExtraButtonSelected();
            _spent = true;
        }
        else if (_down != null && _down == _copy.Manager.CurrentSelected && Holdable(_down))
            _holdAt = Time.unscaledTime + HoldDelay;
    }

    void Drag(DsGesture g, float unitsPerPixel)
    {
        if ((g.Position - _start).sqrMagnitude > 34f * 34f) LetGo();
        if (_scroll == null || _holding || _copy.SwitchingCrest) return;
        _scroll.transform.localPosition += new Vector3(0f, g.Delta.y * unitsPerPixel, 0f);
    }

    void Fling(DsGesture g, float unitsPerPixel)
    {
        if (_copy.SwitchingCrest)
        {
            if (Mathf.Abs(g.Delta.x) > Mathf.Abs(g.Delta.y) && Mathf.Abs(g.Position.x - _start.x) > SwipePixels)
                Turn(g.Delta.x < 0f ? 1 : -1);
        }
        else if (_scroll != null) _speed = g.Delta.y * unitsPerPixel;
    }

    void LetGo()
    {
        _holdAt = 0f;
        if (_holding)
        {
            _copy.Touch();
            _copy.Manager.SubmitButtonReleaseSelected();
        }
        if (_reloading)
        {
            _copy.Touch();
            _copy.Manager.ExtraButtonReleaseSelected();
        }
        _holding = _reloading = false;
    }

    public void Tick(float dt)
    {
        if (_holding || _reloading)
        {
            if (HeroFree) _copy.Touch();
            else LetGo();
        }
        else if (_holdAt > 0f && Time.unscaledTime >= _holdAt)
        {
            _holdAt = 0f;
            _spent = true;
            if (HeroFree && !Blocked)
            {
                _copy.Touch();
                _holding = _copy.Manager.SubmitButtonSelected();
            }
        }
        if (_speed != 0f && _scroll != null)
        {
            _scroll.transform.localPosition += new Vector3(0f, _speed * dt, 0f);
            _speed *= Mathf.Exp(-5f * dt);
            if (Mathf.Abs(_speed) < 0.3f) _speed = 0f;
        }
        if (_copy.SwitchingCrest && PlayerData.instance.CurrentCrestID != _crestBefore) _copy.ResetPane();
    }

    bool Blocked => _copy.Manager.IsActionsBlocked;

    static bool Holdable(InventoryItemSelectable item)
    {
        var thing = item as InventoryItemCollectable;
        if (thing != null) return thing.Item != null && thing.Item.IsConsumable();
        var slot = item as InventoryToolCrestSlot;
        return slot != null && slot.IsLocked;
    }

    void Tap(Vector2 world)
    {
        if (_spent) { _taps.Clear(); return; }
        if (CloseMessage()) { _taps.Clear(); return; }
        if (_copy.Index == DsMenuCopy.Tasks && _copy.Layout.ShowCompleted.Hit(world)) { ToggleCompleted(); return; }
        if (_copy.Index == DsMenuCopy.Crest && CrestTap(world)) { _taps.Clear(); return; }

        var item = ItemAt(world);
        var result = _taps.Release(_copy.Pane, item, _copy.Manager.CurrentSelected);
        if (result == TwoTap.Result.Select) _copy.Select(item);
        else if (result == TwoTap.Result.Confirm && !Holdable(item)) Submit();
    }

    void Submit()
    {
        if (!HeroFree || Blocked) return;
        _copy.Touch();
        _copy.Manager.SubmitButtonSelected();
        _copy.Manager.SubmitButtonReleaseSelected();
        _taps.Clear();
    }

    bool CloseMessage()
    {
        var items = _copy.Manager as InventoryItemCollectableManager;
        if (items != null && items.ShowingMemoryUseMsg)
        {
            items.HideMemoryUseMsg();
            return true;
        }
        var tools = _copy.Tools;
        if (!tools.ShowingToolMsg && !tools.ShowingCrestMsg && !tools.ShowingCursedMsg) return false;
        tools.HideEquipMsgs(true);
        return true;
    }

    void ToggleCompleted()
    {
        _taps.Clear();
        _copy.Touch();
        var quests = _copy.Manager;
        bool shown = !DsPrivate.Get<bool>(quests, "isCompletedQuestsVisible");
        DsPrivate.Set(quests, "isCompletedQuestsVisible", shown);
        DsPrivate.Call(quests, "UpdateList");
        _copy.LabelCompleted(shown);
        if (quests.CurrentSelected == null || !quests.CurrentSelected.isActiveAndEnabled)
            DsMenuShared.WithoutNewItemJump(() => quests.SetSelected(InventoryItemManager.SelectedActionType.Default));
    }

    bool CrestTap(Vector2 world)
    {
        var layout = _copy.Layout;
        var tools = _copy.Tools;
        if (tools.EquipState == EquipStates.SwitchCrest)
        {
            if (layout.CancelCrest.Hit(world)) CancelCrest();
            else if (layout.SelectCrest.Hit(world)) ApplyCrest();
            else
            {
                float off = world.x - _copy.Crests.transform.position.x;
                if (Mathf.Abs(off) < 2.6f) ApplyCrest();
                else Turn(off > 0f ? 1 : -1);
            }
            return true;
        }
        if (tools.EquipState != EquipStates.None)
        {
            var item = ItemAt(world);
            if (!HeroFree) { _copy.ResetPane(); return true; }
            _copy.Touch();
            if (Fits(item))
            {
                _copy.Select(item);
                Submit();
            }
            else tools.CancelButtonSelected();
            return true;
        }
        if (layout.CustomToggle.Hit(world))
        {
            if (!HeroFree) return true;
            _copy.Touch();
            _copy.Manager.ExtraButtonSelected();
            _copy.Manager.ExtraButtonReleaseSelected();
            return true;
        }
        if (layout.ChangeCrest.Hit(world) || ItemAt(world) is InventoryItemSelectableButtonEvent)
        {
            ChangeCrest();
            return true;
        }
        return false;
    }

    bool Fits(InventoryItemSelectable item)
    {
        var tools = _copy.Tools;
        var slot = item as InventoryToolCrestSlot;
        if (tools.EquipState == EquipStates.PlaceTool)
            return slot != null && !slot.IsLocked && slot.Type == tools.PickedUpTool.Type;
        var tool = item as InventoryItemTool;
        return tool != null && tool.ToolType == tools.SelectedSlot.Type;
    }

    void ChangeCrest()
    {
        var crests = _copy.Crests;
        if (!HeroFree || !crests.CanChangeCrests()) return;
        if (crests.CurrentCrest.IsHidden)
        {
            _copy.Tools.ShowCursedMsg(true, ToolItemType.Red);
            return;
        }
        _copy.Touch();
        _crestBefore = PlayerData.instance.CurrentCrestID;
        if (_copy.Tools.BeginSwitchingCrest()) DsPrivate.Call(crests, "StartSwitchingCrests");
    }

    void Turn(int direction)
    {
        _copy.Touch();
        DsPrivate.Call(_copy.Crests, "SwitchSelectedCrest", direction);
    }

    void CancelCrest()
    {
        if (!HeroFree) { _copy.ResetPane(); return; }
        _copy.Touch();
        if (_copy.Tools.EndSwitchingCrest()) _copy.Crests.StopSwitchingCrests(false);
    }

    void ApplyCrest()
    {
        var crests = _copy.Crests;
        if (!HeroFree) { _copy.ResetPane(); return; }
        if (DsPrivate.Get<Coroutine>(crests, "crestSwitchSequenceRoutine") != null ||
            DsPrivate.Get<bool>(crests, "isWaitingForApply")) return;
        _copy.Touch();
        if (!(bool)DsPrivate.Call(crests, "CanApplyCrest")) return;
        DsPrivate.Set(crests, "isWaitingForApply", true);
        bool changed = crests.CurrentCrest != DsPrivate.Get<InventoryToolCrest>(crests, "previousEquippedCrest");
        if (changed) crests.CurrentCrest.DoEquip(() => Applied(crests));
        else Applied(crests);
    }

    void Applied(InventoryToolCrestList crests)
    {
        if (!crests.IsSwitchingCrests) return;
        _copy.Touch();
        DsPrivate.Call(crests, "ApplyCurrentCrest");
        _crestBefore = PlayerData.instance.CurrentCrestID;
        _copy.Forget();
    }

    public static bool Inside(ScrollView view, Vector2 world, float slack = 0f)
    {
        Bounds bounds = view.ViewBounds;
        float y = world.y - view.transform.parent.position.y;
        return y > bounds.min.y - slack && y < bounds.max.y + slack;
    }

    InventoryItemSelectable ItemAt(Vector2 world)
    {
        Physics2D.SyncTransforms();
        InventoryItemSelectable best = null;
        float nearest = Slack;
        foreach (var item in _copy.Pane.GetComponentsInChildren<InventoryItemSelectable>())
        {
            var shape = item.GetComponent<Collider2D>();
            if (shape == null || !shape.isActiveAndEnabled) continue;
            var list = item.GetComponentInParent<ScrollView>();
            if (list != null && !Inside(list, world)) continue;
            float off = shape.OverlapPoint(world) ? 0f : Vector2.Distance(shape.ClosestPoint(world), world);
            if (off >= nearest && !(off == 0f && best == null)) continue;
            nearest = off;
            best = item;
            if (off == 0f) break;
        }
        return best;
    }
}
#endif
