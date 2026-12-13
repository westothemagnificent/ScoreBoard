using System;
using System.Net;

namespace MissionToMarsCommon;

public static class NetworkConstants {
    public const int NETWORK_BUFFER_SIZE = 1024;
    public const int MESSAGE_SIZE = 256;
    public const int MESSAGE_PAYLOAD_SIZE = 232;

    public static readonly IPAddress FMS_IP =
        IPAddress.TryParse(Environment.GetEnvironmentVariable("FMS_IP"), out IPAddress v) ? v : null;
    public static readonly int FMS_PORT_JSD =
        int.TryParse(Environment.GetEnvironmentVariable("FMS_PORT_JSD"), out int v) ? v : -1;
    public static readonly int FMS_PORT_TB1 =
        int.TryParse(Environment.GetEnvironmentVariable("FMS_PORT_TB1"), out int v) ? v : -1;
    public static readonly int FMS_PORT_TB2 =
        int.TryParse(Environment.GetEnvironmentVariable("FMS_PORT_TB2"), out int v) ? v : -1;
    
    public static readonly IPAddress JSD_IP =
        IPAddress.TryParse(Environment.GetEnvironmentVariable("JSD_IP"), out IPAddress v) ? v : null;
    public static readonly int JSD_PORT =
        int.TryParse(Environment.GetEnvironmentVariable("JSD_PORT"), out int v) ? v : -1;
    
    public static readonly IPAddress TB1_IP =
        IPAddress.TryParse(Environment.GetEnvironmentVariable("TB1_IP"), out IPAddress v) ? v : null;
    public static readonly int TB1_PORT =
        int.TryParse(Environment.GetEnvironmentVariable("TB1_PORT"), out int v) ? v : -1;
    
    public static readonly IPAddress TB2_IP =
        IPAddress.TryParse(Environment.GetEnvironmentVariable("TB2_IP"), out IPAddress v) ? v : null;
    public static readonly int TB2_PORT =
        int.TryParse(Environment.GetEnvironmentVariable("TB2_PORT"), out int v) ? v : -1;
}

public static class ErrorCodes {
    public const ushort ERROR_GENERIC = 1;
    public const ushort NETWORK_ERROR_GENERIC = 2;
    public const ushort NETWORK_ERROR_UNABLE_REGISTER_NETWORKABLE = 3;
    public const ushort ENV_LOAD_FAILED = 68;
}

public enum TeamSide {
    TEAM_1,
    TEAM_2
}

public enum AllTeams {
    MERCURY,
    VENUS,
    JUPITER,
    SATURN
}

public enum MessageFlags : byte {
    GET = 1 << 0,
    PUBLISH = 1 << 1,
    EVENT = 1 << 2,
    RESPONSE = 1 << 3,
    REQUEST = 1 << 4,
    NONE = 0
}