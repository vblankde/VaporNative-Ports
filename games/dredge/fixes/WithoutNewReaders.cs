using System;
using System.Collections.Generic;
using System.Reflection;

public static class WithoutNewReaders
{
    const string Library = "Sirenix.Serialization.{0}, Sirenix.Serialization";
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    static readonly Type Emitted = Find("FormatterEmitter+RuntimeEmittedFormatter`1");
    static readonly Type Read = Find("FormatterEmitter+ReadDataEntryMethodDelegate`1");
    static readonly Type Write = Find("FormatterEmitter+WriteDataEntriesMethodDelegate`1");
    static readonly Type Reflected = Find("ReflectionFormatter`1");
    static readonly Dictionary<(Type, object), object> Made = new Dictionary<(Type, object), object>();

    static Type Find(string name) => Type.GetType(string.Format(Library, name), true);

    public static object For(Type type, object policy)
    {
        lock (Made)
        {
            if (!Made.TryGetValue((type, policy), out var formatter)) Made[(type, policy)] = formatter = Make(type, policy);
            return formatter;
        }
    }

    static object Make(Type type, object policy)
    {
        var reflected = Reflected.MakeGenericType(type);
        var handOver = Activator.CreateInstance(typeof(HandOver<>).MakeGenericType(type));
        ((IHandOver)handOver).To(
            Activator.CreateInstance(reflected, policy),
            reflected.GetMethod("DeserializeImplementation", Hidden),
            reflected.GetMethod("SerializeImplementation", Hidden));
        return Activator.CreateInstance(
            Emitted.MakeGenericType(type),
            Delegate.CreateDelegate(Read.MakeGenericType(type), handOver, handOver.GetType().GetMethod("Read")),
            Delegate.CreateDelegate(Write.MakeGenericType(type), handOver, handOver.GetType().GetMethod("Write")));
    }

    interface IHandOver
    {
        void To(object formatter, MethodInfo read, MethodInfo write);
    }

    sealed class HandOver<T> : IHandOver
    {
        object formatter;
        MethodInfo read, write;

        public void To(object formatter, MethodInfo read, MethodInfo write)
        {
            this.formatter = formatter;
            this.read = read;
            this.write = write;
        }

        public void Read(ref T value, string name, byte kind, object reader)
        {
            var arguments = new[] { value, reader };
            read.Invoke(formatter, arguments);
            value = (T)arguments[0];
        }

        public void Write(ref T value, object writer) => write.Invoke(formatter, new[] { value, writer });
    }
}
