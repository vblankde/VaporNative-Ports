using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

// [U] Shared helpers used across the partial files: hierarchy find and layers.
public partial class HKDualScreen
{
    // Once-per-site warning for swallowed exceptions on PER-FRAME paths. A bare `catch { }` there hides a PERMANENT
    // failure (a renamed HK object, a missing FSM) forever; this logs the first hit per site (always, not just debug=1)
    // and stays silent after — costs nothing steady-state, but the failure is visible in logcat.
    static readonly HashSet<string> _warned = new HashSet<string>();
    static void WarnOnce(string site, Exception e)
    {
        if (!_warned.Add(site)) return;
        Debug.Log($"HKDS {site} err (first occurrence, further ones suppressed): {e.GetType().Name}: {e.Message}");
    }

    static bool IsTextMeshProGraphic(Component component)
    {
        if (component == null) return false;
        var type = component.GetType();
        bool knownNamespace = type.Namespace == "TMProOld" || type.Namespace == "TMPro";
        return knownNamespace && (type.Name == "TextMeshPro" || type.Name == "TextMeshProUGUI");
    }

    static Component TmpOn(Transform t)
    {
        if (t == null) return null;
        foreach (var c in t.GetComponents<Component>())
            if (IsTextMeshProGraphic(c)) return c;
        return null;
    }

    // fix(1.0.2) [user: "explore deep all that been moved to bottom screen and should be back to main
    // screen if the settings is off"]: routing a game object to our private layers makes it visible ONLY to
    // the bottom cameras, because StripPrivateLayers removes those layers from every other camera. So simply
    // disabling the bottom cameras when dual-screen is off does not hand anything back to the top — it makes
    // it disappear. Remember each object's ORIGINAL layer the first time we move it, so it can be put back.
    readonly Dictionary<Transform, int> routedLayers = new Dictionary<Transform, int>();

    void RouteToLayer(Transform t, int layer)
    {
        if (t == null) return;
        if (!routedLayers.ContainsKey(t)) routedLayers[t] = t.gameObject.layer;
        SetLayerRecursive(t, layer);
    }

    // Put every routed game object back where HK had it. Called when dual-screen is switched off.
    void RestoreRoutedLayers()
    {
        foreach (var kv in routedLayers)
            if (kv.Key != null) SetLayerRecursive(kv.Key, kv.Value);
        routedLayers.Clear();
    }

    // Recursive find-by-name (includes inactive children) for reaching inventory ornaments.
    static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++) { var r = FindDeep(root.GetChild(i), name); if (r != null) return r; }
        return null;
    }

    void Dbg(string m) { if (cfg.debug == 1) Debug.Log(m); }

    static void SetLayerRecursive(Transform t, int layer)
    {
        t.gameObject.layer = layer;
        for (int i = 0; i < t.childCount; i++) SetLayerRecursive(t.GetChild(i), layer);
    }
}
