using System;
using System.Runtime.InteropServices;

namespace MissionToMarsCommon;

[StructLayout(LayoutKind.Explicit, Size = 4)]
public struct ScorePayload : INetworkable {
    public static uint __networkableId { get; set; }

    [FieldOffset(0)] public int score;

    // functions

    public ReadOnlySpan<byte> asBytes() => MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref this, 1));
    
}