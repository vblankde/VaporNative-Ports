using System;
using System.Reflection;
using UnityEngine;

public static class WithoutNewCode
{
    const string Library = "Sirenix.Serialization.Utilities.{0}, Sirenix.Serialization";

    static readonly Type Getter = Type.GetType(string.Format(Library, "WeakValueGetter"), true);
    static readonly Type Setter = Type.GetType(string.Format(Library, "WeakValueSetter"), true);

    public static bool CanWriteCode() => false;

    public static bool IsNull(UnityEngine.Object thing) => thing == null;

    public static object ReadField(Type owner, FieldInfo field) =>
        Delegate.CreateDelegate(Getter, new FieldAccess { Field = field }, nameof(FieldAccess.Read));

    public static object WriteField(Type owner, FieldInfo field) =>
        Delegate.CreateDelegate(Setter, new FieldAccess { Field = field }, nameof(FieldAccess.Write));

    public static object ReadProperty(Type owner, PropertyInfo property) =>
        Delegate.CreateDelegate(Getter, new PropertyAccess { Property = property }, nameof(PropertyAccess.Read));

    public static object WriteProperty(Type owner, PropertyInfo property) =>
        Delegate.CreateDelegate(Setter, new PropertyAccess { Property = property }, nameof(PropertyAccess.Write));

    sealed class FieldAccess
    {
        public FieldInfo Field;

        public object Read(ref object owner) => Field.GetValue(owner);

        public void Write(ref object owner, object value) => Field.SetValue(owner, value);
    }

    sealed class PropertyAccess
    {
        public PropertyInfo Property;

        public object Read(ref object owner) => Property.GetValue(owner, null);

        public void Write(ref object owner, object value) => Property.SetValue(owner, value, null);
    }
}
