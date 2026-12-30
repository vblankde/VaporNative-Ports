#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

public static class DsMarkers
{
    const int Everywhere = 9;
    const int OnIsland = 3;

    public static List<Vector2> Placed(int type, out int left)
    {
        var map = GameManager.instance.gameMap;
        GameMapIsolatedSceneGroup island;
        bool isolated = map.IsOnIslandMap(out island);
        string group = isolated ? island.name : null;
        var all = PlayerData.instance.GetPlacedMarkers(group);
        int types = Enum.GetValues(typeof(MapMarkerMenu.MarkerTypes)).Length;
        if (all == null || all.Length < types)
        {
            Array.Resize(ref all, types);
            PlayerData.instance.SetPlacedMarkers(group, all);
        }
        if (all[type] == null) all[type] = new WrappedVector2List();
        var list = all[type].List;
        left = Mathf.Max(0, (isolated ? OnIsland : Everywhere) - list.Count);
        return list;
    }
}
#endif
