using System;
using System.Runtime.InteropServices;

namespace MissionToMarsCommon;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct ScorePayload : INetworkable {
    public static uint __networkableId { get; set; }

    public int score;

    public ScorePayload(int pScore) {
        score = pScore;
    }

    // functions

    public ReadOnlySpan<byte> asBytes() => MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref this, 1));
    
}