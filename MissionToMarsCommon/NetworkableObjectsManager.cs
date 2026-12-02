using System;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace MissionToMarsCommon;

public static class NetworkObjectManager {

    // consts
    
    public const uint ALWAYS_INVALID_ID = 0;
    public const uint STARTING_ID = ALWAYS_INVALID_ID + 1;

    // vars

    private static Dictionary<uint, Type> networkables = new Dictionary<uint, Type>();

    // Starts at 1. So 0 is used for invalid
    private static uint idCounter = STARTING_ID; // 1

    ////////////////////////////////////////////////////////

    static NetworkObjectManager() {
        // Add networkable objects here
        // DO NOT REORDER REGISTER CALLS

        Console.WriteLine("****** Beginning networkable registration... ******");
        Console.WriteLine($"NOTE: Networkable ids start at {STARTING_ID}");

        register<ScorePayload>();

        Console.WriteLine($"****** All networkable registration completed! Registry contains: {idCounter - 1} networkables. ******");
    }

    ////////////////////////////////////////////////////////
    
    // functions

    // forces C# to alloc NetworkObjectManager before messages come in
    public static int warmUp() { return 0; }

    public static bool register<T>() where T : struct, INetworkable {
        Type type = typeof(T);

        // Hard fail
        if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) {
            Console.Error.WriteLine($"Networkable: ({type.FullName}) can not contain managed data");
            Environment.Exit(3);
            return default;
        }

        // Hard fail
        if (networkables.ContainsValue(type)) {
            Console.Error.WriteLine($"Networkable: ({type.FullName}) is already registered");
            Environment.Exit(3);
            return default;
        }

        // Hard fail
        if (idCounter == uint.MaxValue) {
            Console.Error.WriteLine("Networkable ID counter exhausted. This is not user error instead there are too many Networkables registered for a uint to handle...");
            Environment.Exit(3);
            return default;
        }

        T.__networkableId = idCounter;
        networkables.Add(idCounter, type);

        Console.WriteLine($"Registered networkable: {type.FullName} at id {idCounter}");
        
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

    public static Type getNetworkableType(uint pId) {
        if (!isNetworkableIdValid(pId)) { return null; }

        return networkables[pId];
    }

    public static uint getNetworkableId(Type pType) {
        if (pType == null) return ALWAYS_INVALID_ID;

        PropertyInfo member = pType.GetProperty(nameof(INetworkable.__networkableId), BindingFlags.Public | BindingFlags.Static);
        return (uint) (member?.GetValue(null) ?? ALWAYS_INVALID_ID);
    }

    public static uint getNetworkableId<T>() where T : struct, INetworkable {
        return T.__networkableId;
    }

    public static bool isNetworkableIdValid(uint pId) {
        return pId != ALWAYS_INVALID_ID && networkables.ContainsKey(pId);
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