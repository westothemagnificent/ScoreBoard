using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Nethermind.Int256;

namespace MissionToMarsCommon;

public static class NetworkObjectManager {

    // consts
    
    public const byte ALWAYS_INVALID_ID = 0;
    public const byte STARTING_ID = ALWAYS_INVALID_ID + 1;

    public static readonly Int256 registrySignature;

    // vars

    private static Dictionary<byte, Type> networkables = new Dictionary<byte, Type>();

    // Starts at 1. So 0 is used for invalid
    private static byte idCounter = STARTING_ID; // 1

    private static int isRegistrationComplete;

    ////////////////////////////////////////////////////////
    
    static NetworkObjectManager() {
        Debugger.print(
            "****** Beginning Networkable registration... ******",
            pErrorLevel:Debugger.ErrorLevel.NONE,
            pCallerInfoMode:Debugger.CallerInfoMode.NONE
        );

        Debugger.print($"Networkable ids start at {STARTING_ID}");

        //////////

        // Add networkable objects here
        // DO NOT REORDER REGISTER CALLS
        
        register<ScoreInfo>();
        register<MatchInfo>();
        register<TimeInfo>();
        register<TimerStartStopInfo>();

        //////////

        Debugger.print(
            $"****** All Networkable registration completed! Registry contains: {idCounter - 1} Networkable(s). ******",
            pErrorLevel:Debugger.ErrorLevel.NONE,
            pCallerInfoMode:Debugger.CallerInfoMode.NONE
        );

        registrySignature = generateRegistrySignature();

        Interlocked.Exchange(ref isRegistrationComplete, 1);
    }

    ////////////////////////////////////////////////////////
    
    // api

    // forces C# to alloc NetworkObjectManager so that its ready
    public static int warmUp() { return 0; }

    public static bool register<T>() where T : struct, INetworkable {
        if (Volatile.Read(ref isRegistrationComplete) == 1) {
            Debugger.fatalError($"Can not register networkable outside of NetworkObjectManager's constructor", ErrorCodes.NETWORK_ERROR_UNABLE_REGISTER_NETWORKABLE);
            return false;
        }

        Type type = typeof(T);

        // Hard fail
        if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) {
            Debugger.fatalError($"Networkable: ({type.FullName}) can not contain managed data", ErrorCodes.NETWORK_ERROR_UNABLE_REGISTER_NETWORKABLE);
            return false;
        }

        // Hard fail
        if (networkables.ContainsValue(type)) {
            Debugger.fatalError($"Networkable: ({type.FullName}) is already registered", ErrorCodes.NETWORK_ERROR_UNABLE_REGISTER_NETWORKABLE);
            return false;
        }

        // Assert
        if (Debugger.fatalIf(
            idCounter == byte.MaxValue,
            ErrorCodes.NETWORK_ERROR_UNABLE_REGISTER_NETWORKABLE,
            pMessage:"Networkable ID counter exhausted. This is not user error instead there are too many Networkables registered for a byte to handle..."
        )) {
            return false;
        }

        int sizeOfNetworkable = Unsafe.SizeOf<T>();

        if (Debugger.fatalIf(
            sizeOfNetworkable > NetworkConstants.MESSAGE_PAYLOAD_SIZE,
            ErrorCodes.NETWORK_ERROR_UNABLE_REGISTER_NETWORKABLE,
            $"Networkable is too big must be at most {NetworkConstants.MESSAGE_PAYLOAD_SIZE}. Current size: {sizeOfNetworkable}"
        )) {
            return false;
        }

        T.__networkableId = idCounter;
        networkables.Add(idCounter, type);

        Debugger.print($"Registered networkable: {type.FullName} at id {idCounter}");
        
        idCounter++;

        return true;
    }

    public static bool isNetworkable(Type pType) {
        if (!isRawTypeNetworkable(pType)) { return false; }
        if (!isNetworkableIdValid(getNetworkableId(pType))) { return false; }

        return true;
    }

    public static bool isNetworkable<T>() where T : struct, INetworkable {
        if (!isRawTypeNetworkable<T>()) { return false; }
        if (!isNetworkableIdValid(getNetworkableId<T>())) { return false; }

        return true;
    }

    public static Type getNetworkableType(byte pId) {
        if (!isNetworkableIdValid(pId)) { return null; }

        return networkables[pId];
    }

    public static byte getNetworkableId(Type pType) {
        if (pType == null) return ALWAYS_INVALID_ID;

        PropertyInfo member = pType.GetProperty(nameof(INetworkable.__networkableId), BindingFlags.Public | BindingFlags.Static);
        return (byte) (member?.GetValue(null) ?? ALWAYS_INVALID_ID);
    }

    public static byte getNetworkableId<T>() where T : struct, INetworkable {
        return T.__networkableId;
    }

    public static bool isNetworkableIdValid(byte pId) {
        return pId != ALWAYS_INVALID_ID && networkables.ContainsKey(pId);
    }
    
    // functions
    
    private static Int256 generateRegistrySignature() {

        StringBuilder builder = new StringBuilder();

        //                                         vvvvvvvvvvvvvvvvvvvvvvvvvvvvvvvv Order by id
        foreach (KeyValuePair<byte, Type> entry in networkables.OrderBy(p => p.Key)) {

            byte id = entry.Key;
            Type type = entry.Value;

            builder.Append(id);
            builder.Append(',');
            builder.Append(type.FullName);
            builder.Append(',');
            builder.Append(Marshal.SizeOf(type));
            builder.Append(';');
        }

        byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()));

        Int256 hash = new Int256(hashBytes, isBigEndian:true);

        return hash;
    }


    // helpers
    
    private static bool isRawTypeNetworkable(Type pType) {
        if (pType == null) { return false; }

        return  pType != null &&
                pType.IsValueType &&
                !pType.IsEnum &&
                typeof(INetworkable).IsAssignableFrom(pType);
    }
    
    private static bool isRawTypeNetworkable<T>() where T : struct, INetworkable {
        return true;
    }
    
}