#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;

public static class DsPrivate
{
    const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Static |
                                  BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    static readonly Dictionary<string, FieldInfo> Fields = new Dictionary<string, FieldInfo>();
    static readonly Dictionary<string, MethodInfo> Methods = new Dictionary<string, MethodInfo>();

    public static T Get<T>(object target, string name) => (T)Field(target.GetType(), name).GetValue(target);
    public static void Set(object target, string name, object value) => Field(target.GetType(), name).SetValue(target, value);
    public static T Static<T>(Type type, string name) => (T)Field(type, name).GetValue(null);
    public static void SetStatic(Type type, string name, object value) => Field(type, name).SetValue(null, value);
    public static object Call(object target, string name, params object[] args) =>
        Method(target.GetType(), name, args.Length).Invoke(target, args);

    static FieldInfo Field(Type type, string name)
    {
        string key = type.FullName + "." + name;
        FieldInfo found;
        if (Fields.TryGetValue(key, out found)) return found;
        for (Type at = type; at != null && found == null; at = at.BaseType) found = at.GetField(name, Declared);
        if (found == null) throw new MissingFieldException(type.FullName, name);
        return Fields[key] = found;
    }

    static MethodInfo Method(Type type, string name, int count)
    {
        string key = type.FullName + "." + name + "/" + count;
        MethodInfo found;
        if (Methods.TryGetValue(key, out found)) return found;
        for (Type at = type; at != null && found == null; at = at.BaseType)
            found = Array.Find(at.GetMethods(Declared), m => m.Name == name && m.GetParameters().Length == count);
        if (found == null) throw new MissingMethodException(type.FullName, name);
        return Methods[key] = found;
    }
}
#endif
