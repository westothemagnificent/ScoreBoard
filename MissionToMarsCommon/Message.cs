using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace MissionToMarsCommon;

public unsafe class Message {

    // vars

    public MessageFlags commandFlags {get; private set;}
    public string commandName {get; private set;}

    // payload
    
    public Type payloadType {get; private set;}
    public byte payloadTypeId => (byte) NetworkObjectManager.getNetworkableId(payloadType);
    // FIXME: Fix down cast
    public bool hasPayload;
    private byte[] payload;

    // functions

    public static Message create(
        string pCommandName,
        INetworkable pPayload = null
    ) {
        if (pPayload == null) {
            return create(MessageFlags.NONE, pCommandName, false, null, null);
        }

        return create(
            MessageFlags.NONE,
            pCommandName,
            true,
            pPayload.GetType(),
            pPayload.asBytes().ToArray()
        );
    }

    public static Message create(
        string pCommandName,
        MessageFlags pCommandFlags,
        INetworkable pPayload = null
    ) {
        if (pPayload == null) {
            return create(pCommandFlags, pCommandName, false, null, null);
        }

        return create(
            pCommandFlags,
            pCommandName,
            true,
            pPayload.GetType(),
            pPayload.asBytes().ToArray()
        );
    }

    protected static Message create(
        MessageFlags pCommandFlags,
        string pCommandName,
        bool pHasPayload,
        Type pPayloadType,
        byte[] pPayload
    ) {

        Message message = new Message();

        if (pCommandName.Length > 15) {
            Debugger.printError("Unable to create message: Command name length is over 15 characters");
            return null;
        }


        message.commandFlags = pCommandFlags;
        message.commandName = pCommandName;
        message.hasPayload = pHasPayload;
        
        if (!pHasPayload) { return message; }
        
        if (!NetworkObjectManager.isNetworkable(pPayloadType)) {
            Debugger.printError($"Unable to create message: Payload is not Networkable ({pPayloadType.FullName})");
            return null;
        }

        message.payloadType = pPayloadType;
        message.payload = pPayload;

        return message;
    }

    public static Message fromRawMessage(RawMessage pRaw) {
        return create(
            pRaw.commandFlags,
            Marshal.PtrToStringUTF8((IntPtr) pRaw.commandName),
            pRaw.hasPayload == (byte) 1,
            NetworkObjectManager.getNetworkableType(pRaw.payloadType),
            new ReadOnlySpan<byte>(pRaw.payload, NetworkConstants.MESSAGE_PAYLOAD_SIZE).ToArray()
        );
    }

    public RawMessage packageToRaw() {
        RawMessage raw = new RawMessage();
           
        Span<byte> rawName = new Span<byte>(raw.commandName, 16);
        rawName.Clear();
        
        // Will truncate if > 15 bytes

        Encoding.UTF8.GetEncoder().Convert(
            commandName,
            rawName[0..15], // 0 - 15
            flush: true,
            out _,
            out _,
            out _
        );

        raw.commandFlags = commandFlags;
        raw.hasPayload = hasPayload ? ((byte) 1) : ((byte) 0);

        // Skip payload write
        if (!hasPayload) return raw;

        // FIXME: fix down casting
        raw.payloadType = (byte) NetworkObjectManager.getNetworkableId(payloadType);

        // Write payload
        payload.CopyTo(new Span<byte>(raw.payload, NetworkConstants.MESSAGE_PAYLOAD_SIZE));

        return raw;
    }

    // FIXME: Add more safe guards
    public T? getPayload<T>() where T : struct, INetworkable {
        if (!hasPayload || NetworkObjectManager.getNetworkableId<T>() != NetworkObjectManager.getNetworkableId(payloadType)) { return null; }

        return MemoryMarshal.Read<T>(payload);
    }

    public byte[] getPayloadBytes() {
        if (!hasPayload) { return null; }

        return payload;
    }
}

// total 256 bytes
// keep size in sync with NetworkConstants.MESSAGE_SIZE
// keep payload size in sync with NetworkConstants.MESSAGE_PAYLOAD_SIZE
// make sure this stays cleanly divisible by the network buffer size
[StructLayout(LayoutKind.Explicit, Size = 256)] public unsafe struct RawMessage {
    [FieldOffset(0)] public MessageFlags commandFlags; // 1 byte
    [FieldOffset(1)] public byte hasPayload; // 1 byte
    [FieldOffset(2)] public byte payloadType; // 1 byte
    
    // null terminated 15 characters 1 null byte
    [FieldOffset(8)] public fixed byte commandName[16]; // 16 bytes
    [FieldOffset(24)] public fixed byte payload[232]; // 232 bytes

    public ReadOnlySpan<byte> asBytes() {
        fixed (RawMessage* ptr = &this) {
            return new ReadOnlySpan<byte>(ptr, sizeof(RawMessage));
        }
    }
}
