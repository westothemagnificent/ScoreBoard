using System;
using System.Net;

namespace MissionToMarsCommon;

public static class NetworkConstants {
    public const int NETWORK_BUFFER_SIZE = 1024;
    public const int MESSAGE_SIZE = 256;
    public const int MESSAGE_PAYLOAD_SIZE = 232;

    public static IPAddress FMS_IP =>
        IPAddress.TryParse(Environment.GetEnvironmentVariable("FMS_IP"), out IPAddress v) ? v : null;
    public static  int FMS_PORT_JSD =>
        int.TryParse(Environment.GetEnvironmentVariable("FMS_PORT_JSD"), out int v) ? v : -1;
    public static int FMS_PORT_TB1 =>
        int.TryParse(Environment.GetEnvironmentVariable("FMS_PORT_TB1"), out int v) ? v : -1;
    public static int FMS_PORT_TB2 =>
        int.TryParse(Environment.GetEnvironmentVariable("FMS_PORT_TB2"), out int v) ? v : -1;
    
    public static IPAddress JSD_IP =>
        IPAddress.TryParse(Environment.GetEnvironmentVariable("JSD_IP"), out IPAddress v) ? v : null;
    public static int JSD_PORT =>
        int.TryParse(Environment.GetEnvironmentVariable("JSD_PORT"), out int v) ? v : -1;
    
    public static IPAddress TB1_IP =>
        IPAddress.TryParse(Environment.GetEnvironmentVariable("TB1_IP"), out IPAddress v) ? v : null;
    public static int TB1_PORT =>
        int.TryParse(Environment.GetEnvironmentVariable("TB1_PORT"), out int v) ? v : -1;
    
    public static IPAddress TB2_IP =>
        IPAddress.TryParse(Environment.GetEnvironmentVariable("TB2_IP"), out IPAddress v) ? v : null;
    public static int TB2_PORT =>
        int.TryParse(Environment.GetEnvironmentVariable("TB2_PORT"), out int v) ? v : -1;

    
    // HACK: This defines which .env file to use
    // Standalone mode requieres no other devices
    // If standalone mode is true 'debug.env' will be loaded otherwise 'app.env' will be loaded
    public static readonly bool STANDALONE_MODE = true;
}

public static class ErrorCodes {
    public const ushort ERROR_GENERIC = 1;
    public const ushort NETWORK_ERROR_GENERIC = 2;
    public const ushort NETWORK_ERROR_UNABLE_REGISTER_NETWORKABLE = 3;
    public const ushort ENV_LOAD_FAILED = 68;
}

public enum TeamSide : byte {
    TEAM_1,
    TEAM_2
}

public enum AllTeams : byte {
    MERCURY,
    VENUS,
    JUPITER,
    SATURN
}

[Flags] public enum MessageFlags : byte {
    GET = 1 << 0,
    PUBLISH = 1 << 1,
    RESPONSE = 1 << 2,
    PAYLOAD = 1 << 3,
    NONE = 0,
    ALL = GET | PUBLISH | RESPONSE | PAYLOAD
}

public static class MessageFlagsExtensions {
    public static bool HasExactFlags(this MessageFlags flags, MessageFlags pCombinedFlags) {
        return flags == pCombinedFlags;
    }

    public static bool HasAllFlags(this MessageFlags flags, MessageFlags pCombinedFlags) {
        return (flags & pCombinedFlags) == pCombinedFlags;
    }

    public static bool HasAnyFlags(this MessageFlags flags, MessageFlags pCombinedFlags) {
        return (flags & pCombinedFlags) != 0;
    }

    public static MessageFlags AddFlags(this MessageFlags flags, MessageFlags pCombinedFlags) {
        flags |= pCombinedFlags;

        return flags;
    }

    public static MessageFlags RemoveFlags(this MessageFlags flags, MessageFlags pCombinedFlags) {
        flags &= ~pCombinedFlags;

        return flags;
    }
}