#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class DsMenuShared
{
    readonly IDictionary[] _live =
    {
        DsPrivate.Static<IDictionary>(typeof(InventoryItemExtraDescription), "_spawnedExtraDescriptions"),
        DsPrivate.Static<IDictionary>(typeof(InventoryItemCollectable), "_spawnedCustomDisplays"),
    };
    readonly List<DictionaryEntry>[] _other = { new List<DictionaryEntry>(), new List<DictionaryEntry>() };

    public bool Ours { get; private set; }

    public void Take() { if (!Ours) Swap(); }
    public void GiveBack() { if (Ours) Swap(); }

    void Swap()
    {
        for (int i = 0; i < _live.Length; i++)
        {
            var current = new List<DictionaryEntry>();
            foreach (DictionaryEntry entry in _live[i]) current.Add(entry);
            _live[i].Clear();
            foreach (var entry in _other[i]) _live[i][entry.Key] = entry.Value;
            _other[i] = current;
        }
        Ours = !Ours;
    }

    public static void KeepUpgradeJump(Action action)
    {
        var upgrade = InventoryCollectableItemSelectionHelper.LastSelectionUpdate;
        try { action(); }
        finally { DsPrivate.SetStatic(typeof(InventoryCollectableItemSelectionHelper), "lastSelectionUpdate", upgrade); }
    }

    public static void WithoutNewItemJump(Action action)
    {
        var item = ManagerSingleton<CollectableItemManager>.Instance;
        var tool = ManagerSingleton<ToolItemManager>.Instance;
        var collected = DsPrivate.Get<object>(item, "collectedItem");
        var unlocked = DsPrivate.Get<object>(tool, "unlockedTool");
        var quest = QuestManager.UpdatedQuest;
        var record = EnemyJournalManager.UpdatedRecord;
        var upgrade = InventoryCollectableItemSelectionHelper.LastSelectionUpdate;
        DsPrivate.Set(item, "collectedItem", null);
        DsPrivate.Set(tool, "unlockedTool", null);
        QuestManager.UpdatedQuest = null;
        EnemyJournalManager.UpdatedRecord = null;
        InventoryCollectableItemSelectionHelper.LastSelectionUpdate = InventoryCollectableItemSelectionHelper.SelectionType.None;
        try { action(); }
        finally
        {
            DsPrivate.Set(item, "collectedItem", collected);
            DsPrivate.Set(tool, "unlockedTool", unlocked);
            QuestManager.UpdatedQuest = quest;
            EnemyJournalManager.UpdatedRecord = record;
            DsPrivate.SetStatic(typeof(InventoryCollectableItemSelectionHelper), "lastSelectionUpdate", upgrade);
        }
    }
}
#endif
