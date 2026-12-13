using System;
using System.Runtime.InteropServices;

namespace MissionToMarsCommon;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct TimeInfo : INetworkable {
    public static uint __networkableId { get; set; }

    // vars

    public TimeSpan time;

    public TimeInfo(TimeSpan pTime) {
        time = pTime;
    }

    // functions
    public ReadOnlySpan<byte> asBytes() => MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref this, 1));
    
}