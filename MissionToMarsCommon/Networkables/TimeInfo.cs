using System;
using System.Runtime.InteropServices;

namespace MissionToMarsCommon;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public record struct TimeInfo(
    TimeSpan time,
    TeamSide side
) : INetworkable {
    public static byte __networkableId { get; set; }

    // functions
    
    public ReadOnlySpan<byte> asBytes() => MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref this, 1));
}