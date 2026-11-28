using System;

namespace MissionToMarsCommon;

public interface INetworkable {
    public virtual static uint __networkableId {get; set;} = 0;

    public ReadOnlySpan<byte> asBytes();
}