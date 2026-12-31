#if UNITY_ANDROID && !UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

public static class DrHold
{
    public static SerializableGrid Grid => GameManager.Instance.SaveData.GetGridByKey(GridKey.INVENTORY);

    static bool IsFree(GameManager game) =>
        !game.GridManager.IsCurrentlyHoldingObject() && !game.GridManager.IsInRepairMode && !game.UI.IsHarvesting && !game.UI.IsShowingQuestGrid &&
        !game.UI.IsInCutscene && !game.DialogueRunner.IsDialogueRunning && !game.IsPaused && TakesCargoInput(game.Input.GetActiveActionLayer());

    static bool TakesCargoInput(ActionLayer layer) => layer == ActionLayer.BASE || layer == ActionLayer.DOCKED || layer == ActionLayer.UI_WINDOW;

    public static bool CanMove(SpatialItemInstance item) =>
        IsFree(GameManager.Instance) && Grid.spatialItems.Contains(item) && item.GetItemData<SpatialItemData>().GetCanBeMoved();

    public static bool CanDiscard(SpatialItemInstance item)
    {
        GameManager game = GameManager.Instance;
        var data = item.GetItemData<SpatialItemData>();
        return IsFree(game) && Grid.spatialItems.Contains(item) && data.canBeDiscardedByPlayer && !data.hasSpecialDiscardAction &&
            (data.itemType != ItemType.EQUIPMENT || game.QuestManager.IsIntroQuestCompleted());
    }

    public static List<GridCellData> Cells(SpatialItemInstance item, Vector3Int place) =>
        Grid.GetCellsAffectedByObjectAtPosition(item.GetItemData<SpatialItemData>().dimensions, place);

    public static bool Fits(SpatialItemInstance item, Vector3Int place)
    {
        var data = item.GetItemData<SpatialItemData>();
        var cells = Cells(item, place);
        return cells.Count == data.GetSize() && cells.TrueForAll(cell =>
            !cell.IsHidden && (cell.spatialItemInstance == null || cell.spatialItemInstance == item) &&
            cell.DoesCellAcceptItem(data) && (data.ignoreDamageWhenPlacing || !IsDamaged(cell)));
    }

    static bool IsDamaged(GridCellData cell) =>
        cell.underlaySpatialItemInstance != null &&
        cell.underlaySpatialItemInstance.GetItemData<SpatialItemData>().itemType == ItemType.DAMAGE;

    public static bool Move(SpatialItemInstance item, Vector3Int place)
    {
        if (place == item.GetPosition() || !CanMove(item) || !Fits(item, place)) return false;
        SerializableGrid hold = Grid;
        if (item.GetItemData<SpatialItemData>().itemType == ItemType.EQUIPMENT) item.SetIsOnDamagedCell(false);
        try
        {
            hold.RemoveObjectFromGridData(item, true);
        }
        finally
        {
            hold.AddObjectToGridData(item, place, true);
        }
        return true;
    }

    public static void Discard(SpatialItemInstance item)
    {
        if (!CanDiscard(item)) return;
        var data = item.GetItemData<SpatialItemData>();
        if (data.itemSubtype == ItemSubtype.FISH) GameManager.Instance.SaveData.FishDiscardCount++;
        Grid.RemoveObjectFromGridData(item, true);
        GameEvents.Instance.TriggerItemDestroyed(data, true);
    }
}
#endif
