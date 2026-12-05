// The game's interop mscorlib (Il2Cppmscorlib) shadows the framework's nullable attributes, so the
// compiler finds no usable constructor (CS0656) for records and nullable metadata. Defining them
// in the mod itself is the documented fallback: the compiler then embeds these.
namespace System.Runtime.CompilerServices;

[AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = false)]
internal sealed class NullableAttribute : Attribute
{
    public NullableAttribute(byte flag) => NullableFlags = new[] { flag };

    public NullableAttribute(byte[] flags) => NullableFlags = flags;

    public byte[] NullableFlags { get; }
}

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Delegate | AttributeTargets.Interface | AttributeTargets.Method | AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
internal sealed class NullableContextAttribute : Attribute
{
    public NullableContextAttribute(byte flag) => Flag = flag;

    public byte Flag { get; }
}
