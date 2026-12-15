
using System;
using System.Runtime.InteropServices;

namespace MissionToMarsCommon;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct MatchInfo : INetworkable {
    public static byte __networkableId { get; set; }

    public static readonly MatchInfo NO_MATCH_PLAYING = new MatchInfo(AllTeams.MERCURY, AllTeams.MERCURY, false);

    // vars

    public AllTeams team1Playing;
    public AllTeams team2Playing;

    public bool isMatchActive;

    public MatchInfo(
        AllTeams pTeam1Playing,
        AllTeams pTeam2Playing,
        bool pIsMatchActive
    ) {
        team1Playing = pTeam1Playing;
        team2Playing = pTeam2Playing;
        isMatchActive = pIsMatchActive;
    }

    // functions

    public ReadOnlySpan<byte> asBytes() => MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref this, 1));
    
}