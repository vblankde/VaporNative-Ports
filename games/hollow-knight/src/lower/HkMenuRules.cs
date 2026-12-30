#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using HutongGames.PlayMaker;
using UnityEngine;

namespace HollowKnightPatches.Lower
{
    static class HkMenuRules
    {
        public static T Find<T>(Transform menu, string path, string fsmName, string state, int which = 0)
            where T : UnityEngine.Object
        {
            foreach (var part in menu.Find(path).GetComponents<PlayMakerFSM>())
            {
                if (part.FsmName != fsmName) continue;
                part.Fsm.InitData();
                var found = Array.Find(part.Fsm.States, s => s.Name == state);
                if (found == null) continue;
                int seen = 0;
                foreach (var action in found.Actions)
                foreach (var field in action.GetType().GetFields())
                {
                    object value = field.GetValue(action);
                    var held = value as FsmObject;
                    var thing = value as FsmGameObject;
                    var asset = (held != null ? held.Value : thing != null ? thing.Value : value) as T;
                    if (asset != null && seen++ == which) return asset;
                }
            }
            throw new MissingReferenceException("Menu rule '" + state + "' has no " + typeof(T).Name + " in " + path);
        }
    }
}
#endif
