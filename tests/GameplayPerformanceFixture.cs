using System;
using System.Collections.Generic;
using System.Text.Json;
using UnityEngine;

namespace UnityEngine
{
    class Object
    {
        public bool Retired;
        public static bool operator ==(Object a, Object b) =>
            (ReferenceEquals(a, null) || a.Retired) ? ReferenceEquals(b, null) || b.Retired : ReferenceEquals(a, b);
        public static bool operator !=(Object a, Object b) => !(a == b);
        public override bool Equals(object other) => ReferenceEquals(this, other);
        public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
    }
    class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public T[] GetComponentsInChildren<T>(bool include) where T : Component => gameObject.GetComponentsInChildren<T>();
    }
    class Transform : Component
    {
        public Vector3 localScale = new(1, 1, 1), position;
        public readonly List<Transform> Children = new();
        public int childCount => Children.Count;
        public Transform GetChild(int index) => Children[index];
    }
    class GameObject : Object
    {
        public string name;
        public int layer;
        public readonly Transform transform;
        readonly List<Component> components = new();
        public static readonly List<GameObject> Resident = new();
        public static int Finds;
        public GameObject(string name) { this.name = name; transform = new Transform { gameObject = this }; components.Add(transform); Resident.Add(this); }
        public T AddComponent<T>() where T : Component, new() { var c = new T { gameObject = this }; components.Add(c); return c; }
        public T[] GetComponentsInChildren<T>() where T : Component
        {
            var values = new List<T>();
            foreach (var c in components) if (c is T match) values.Add(match);
            foreach (var child in transform.Children) values.AddRange(child.gameObject.GetComponentsInChildren<T>());
            return values.ToArray();
        }
        public static GameObject Find(string name) { Finds++; foreach (var go in Resident) if (go != null && go.name == name) return go; return null; }
    }
    struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator *(Vector3 a, float b) => new(a.x * b, a.y * b, a.z * b);
    }
    enum ParticleSystemSimulationSpace { World, Local }
    class ParticleSystem : Component
    {
        ParticleSystemSimulationSpace space;
        public int Clears, Plays;
        public MainModule main => new(this);
        public struct MainModule
        {
            readonly ParticleSystem owner;
            public MainModule(ParticleSystem owner) { this.owner = owner; }
            public ParticleSystemSimulationSpace simulationSpace { get => owner.space; set => owner.space = value; }
        }
        public void Clear(bool children) { Clears++; }
        public void Play(bool children) { Plays++; }
    }
}
class Config { public int routeHudFx = 1; public float healOffX = 2, healOffY = 3, healScale = 1; }
partial class HKDualScreen
{
    readonly Config cfg = new();
    const int effectsLayer = 7;
    bool ShowTopHud;
    readonly Dictionary<Transform, int> routedLayers = new();
    readonly Dictionary<Transform, Vector3> healBase = new();
    readonly List<Transform> healDead = new();
    int healFind;
    void Dbg(string message) { }
    static void Check(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }

    public static Dictionary<string, string> RunCases()
    {
        var results = new Dictionary<string, string>();
        void Run(string id, Action<HKDualScreen> test)
        {
            GameObject.Resident.Clear();
            try { test(new HKDualScreen()); results[id] = "PASS"; }
            catch (Exception error) { results[id] = "FAIL: " + error.Message; }
        }
        Run("heal_splash_follows_the_health_to_the_bottom", h =>
        {
            var first = new GameObject("HP Up Particles(Clone)"); first.transform.position = new Vector3(10, 20, 0); var p = first.AddComponent<ParticleSystem>();
            h.RouteHealParticles();
            Check(first.name == "HP Up Particles(HKDS)" && first.layer == 7 && p.main.simulationSpace == ParticleSystemSimulationSpace.Local, "heal routing/rename/local emission changed");
            var second = new GameObject("HP Up Particles(Clone)"); second.AddComponent<ParticleSystem>();
            int scans = GameObject.Finds;
            for (int i = 0; i < 5; i++)
            {
                first.transform.position = new Vector3(999, 999, 0); h.RouteHealParticles();
                Check(first.transform.position.x == 12 && first.transform.position.y == 23, "tracked clone not pinned every frame");
            }
            Check(GameObject.Finds == scans, "heal fallback no longer six frames"); h.RouteHealParticles();
            Check(second.layer == 7 && h.healBase.Count == 2 && p.Clears == 1 && p.Plays == 1, "renamed first clone blocked new clone or emission was repeated");
            first.transform.Retired = true; h.RouteHealParticles(); Check(h.healBase.Count == 1, "dead heal clone not pruned");
            h.RestoreRoutedLayers(); Check(second.layer == 0, "heal splash not handed back");
        });
        Run("heal_splash_stays_on_top_with_the_health", h =>
        {
            h.ShowTopHud = true;
            var splash = new GameObject("HP Up Particles(Clone)") { layer = 5 };
            h.RouteHealParticles();
            Check(splash.layer == 5 && splash.name == "HP Up Particles(Clone)", "heal splash taken off the top screen");
        });
        return results;
    }
}
class Program
{
    static int Main()
    {
        var results = HKDualScreen.RunCases();
        Console.WriteLine(JsonSerializer.Serialize(results));
        foreach (var outcome in results.Values) if (outcome != "PASS") return 1;
        return 0;
    }
}
