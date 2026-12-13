using System;
using System.Runtime.InteropServices;

namespace MissionToMarsCommon;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct ScoreInfo : INetworkable {
    public static uint __networkableId { get; set; }

    // vars

    public int score;

    public ScoreInfo(int pScore) {
        score = pScore;
    }

    // functions

    public ReadOnlySpan<byte> asBytes() => MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref this, 1));
    
}