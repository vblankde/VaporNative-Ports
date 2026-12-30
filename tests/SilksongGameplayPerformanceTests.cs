using SsShellContracts;
using SsShellContracts.Engine;
using Xunit;
namespace SharedPatches.Tests;

[Collection("SS production shell")]
public partial class SilksongGameplayPerformanceTests
{
    [Fact]
    public void Healthy_inventory_is_reused_and_visibility_is_live()
    {
        var hud = new GameObject("hud").AddComponent<DsHudView>();
        hud.Build(new GameObject("host").AddComponent<RectTransform>(), 900, 230,1);
        var collect = FixtureAccess.Delegate(hud, "CollectRenderers");
        collect(); int queries = Component.InventoryQueries;
        int targets = FixtureAccess.Field<List<GameObject>>(hud, "_targets").Count;
        for (int i = 0; i < 20; i++) { Time.frameCount++; collect(); }
        Assert.Equal(queries, Component.InventoryQueries);
        var native = hud.NativeTargets[0]; native.GetComponent<Renderer>().enabled = false; collect();
        Assert.Equal(targets - 1, FixtureAccess.Field<List<GameObject>>(hud, "_targets").Count);
        native.GetComponent<Renderer>().enabled = true; collect();
        Assert.Equal(targets, FixtureAccess.Field<List<GameObject>>(hud, "_targets").Count);
        hud.Stop();
    }
    [Fact]
    public void Inventory_recovers_structural_addition_and_component_only_fallback()
    {
        var hud = new GameObject("hud").AddComponent<DsHudView>();
        hud.Build(new GameObject("host").AddComponent<RectTransform>(), 900, 230,1);
        var collect = FixtureAccess.Delegate(hud, "CollectRenderers"); collect();
        int targets = FixtureAccess.Field<List<GameObject>>(hud, "_targets").Count;
        var child = new GameObject("late-art") { layer = 5 };
        child.transform.SetParent(hud.NativeTargets[0].transform); child.AddComponent<Renderer>();
        Time.frameCount++; collect(); Assert.Equal(targets + 1, FixtureAccess.Field<List<GameObject>>(hud, "_targets").Count);
        var empty = new GameObject("empty") { layer = 5 }; empty.transform.SetParent(child.transform);
        Time.frameCount++; collect(); empty.AddComponent<Renderer>();
        Time.frameCount += 31; collect(); Assert.Equal(targets + 2, FixtureAccess.Field<List<GameObject>>(hud, "_targets").Count);
        hud.SetVisible(false); int queries = Component.InventoryQueries;
        Time.frameCount++; collect(); Assert.True(Component.InventoryQueries > queries);
        hud.Stop();
    }
}
