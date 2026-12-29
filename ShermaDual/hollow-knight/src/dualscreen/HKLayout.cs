using System;
using UnityEngine;

// Live-tunable config for the dual-screen runtime (HKDualScreen). Loaded from persistentDataPath/hkds_layout.json by
// JsonUtility and HOT-RELOADED on mtime (adb-push a new file -> applies within ~1/3 s).
//
// JSON CONTRACT: JsonUtility is NAME-keyed and FLAT. Never rename a field or nest them (the user's existing JSON keys
// would be silently dropped and fall back to these defaults); DELETING a field is safe (its JSON key becomes an inert
// unknown key — HKDualScreen logs `HKDS cfg unknown keys` so stale keys can be pruned). Field ORDER is irrelevant to
// JsonUtility, so the class is sectioned by owning module purely for readability.
[Serializable]
class HKLayout
{
    // ==== MAIN — top-screen tweaks, HUD mirror framing, native blit, input bridge ====================================
    public float haloAlpha = -1.0f, haloScale = 1.0f;   // hero-light halo (haloAlpha < 0 = leave HK's light untouched)
    public int haloSolid = 0;        // 1 = replace HK's hero light with a soft radial gradient
    public int killIdleGlow = 0;     // 1 = disable the "Idle Glow" around the standing Knight
    public int killDarkness = 0;     // 1 = disable HK's "Darkness Camera" (dark-room lit bubble)
    public int killDonut = 1;        // 1 = disable the Knight's "white_light_donut" ring light
    public int routeHudFx = 1;       // 1 = route the focus-heal "HP Up Particles" to the bottom HUD
    public float healOffX = 4.3f;      // focus-heal particle placement nudge on the bottom (world X)
    public float healOffY = 0.0f;      // ... world Y
    public float healScale = 1.0f;     // ... scale (1 = native)
    public int invBtn = 11;          // Joystick1Button that toggles the inventory (-1 = off). HK's own
                                     // openInventory binding doesn't reach the Thor pad and isn't rebindable.
    public int companion = 1;        // 0 = off, 1 = bottom-screen companion (Map/Inventory/Charms) on. Also L3+R3 at runtime.
    public int dualScreen = 1;       // 1 = dual-screen on (HUD/companion on the bottom); 0 = OFF -> HUD back to the top screen, bottom blank
    public int compHudSync = 1;      // 1 = hide the whole companion when HK fades the HUD (lore tablets/cutscenes); 0 = always show

    // ==== B1 LAYERING — the companion's viewport box on the bottom panel ==============================================
    public int compDimSync = 1;          // 1 = mirror the MAIN screen's fade (room transitions, death, cutscenes) onto the bottom, dusklight-style; 2 = force 55% (render test)
    public float compDimOutRate = 10.0f;   // bottom fade-OUT speed, alpha/second (10 = fully black in 0.1s — the main snaps fast on room crossings; raise if the bottom trails)
    public float compDimInRate = 4.0f;     // bottom fade-IN speed, alpha/second (~0.25s back to clear, matching the main's fade-in feel)

    // ==== B2 FRAME / TABS — context-box chrome, tab row, fleurs, separators, per-tab camera ============================
    // Full-width horizontal separators: #5 (credits) between HUD and context box, #6 (game_over) between box and tabs.

    // ==== B4 INVENTORY TAB ============================================================================================
    public float compFocusDY = 1.0f;    // Inventory: move the Focus spell + its 3 surrounding spells UP by this (world units) so the bottom spell no longer clips the nail-arts row below
    public float compFocusDYGod = 0.3f;  // Focus-cluster lift when the GOD TUNER is owned (Godhome saves): the soul gauge slides above the spells, so the full lift would clip it

    // ==== DEBUG — leave all 0 / -1 in the shipped JSON ================================================================
    public int debug = 0;            // 1 = verbose HKDS logging (field triage; also enables the sim-tap harness below)
}
