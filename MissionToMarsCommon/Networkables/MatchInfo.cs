
using System;
using System.Runtime.InteropServices;

namespace MissionToMarsCommon;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public record struct MatchInfo(
    AllTeams team1Playing,
    AllTeams team2Playing,
    bool isMatchActive,
    bool wasMatchInterrupted
) : INetworkable {

    public static byte __networkableId { get; set; }

    public static readonly MatchInfo NO_MATCH_PLAYING = new MatchInfo(AllTeams.MERCURY, AllTeams.MERCURY, false, false);
    
    // functions

    public ReadOnlySpan<byte> asBytes() => MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref this, 1));
    
}