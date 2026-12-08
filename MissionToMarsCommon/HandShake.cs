using System;
using System.Runtime.InteropServices;
using Nethermind.Int256;

namespace MissionToMarsCommon;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public unsafe struct HandShake : IEquatable<HandShake> {
    
    // SHA256 hash
    public Int256 registrySig;

    public HandShake(Int256 pRegistrySig) {
        registrySig = pRegistrySig;
    }

    // functions

    public readonly bool Equals(HandShake other) => registrySig.Equals(other.registrySig);
    public override readonly bool Equals(object obj) => obj is HandShake other && Equals(other);

    public override readonly int GetHashCode() => HashCode.Combine(registrySig);

    public static bool operator ==(HandShake left, HandShake right) => left.Equals(right);
    public static bool operator !=(HandShake left, HandShake right) => !left.Equals(right);

    public ReadOnlySpan<byte> asBytes() => MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref this, 1));
}