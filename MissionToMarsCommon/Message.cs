using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace MissionToMarsCommon;

public unsafe class Message {

    // vars

    public MessageFlags flags {get; private set;}
    public string name {get; private set;}

    // payload
    
    public Type payloadType {get; private set;}
    public byte payloadTypeId => NetworkObjectManager.getNetworkableId(payloadType);

    public bool hasPayload => flags.HasAllFlags(MessageFlags.PAYLOAD);

    private byte[] payload;

    // functions


    public static Message createGet(
        string pName
    ) {
        return create(pName, MessageFlags.GET);
    }

    public static Message createPublish(
        string pName,
        INetworkable pPayload
    ) {
        if (Debugger.errorIf(pPayload == null)) { return null; }

        return create(pName, MessageFlags.PUBLISH | MessageFlags.PAYLOAD, pPayload);
    }

    public static Message createGetAndPublish(
        string pName,
        INetworkable pPayload
    ) {
        if (Debugger.errorIf(pPayload == null)) { return null; }

        return create(pName, MessageFlags.PUBLISH | MessageFlags.GET | MessageFlags.PAYLOAD, pPayload);
    }

    public static Message createGetResponse(
        string pName,
        INetworkable pPayload
    ) {
        if (Debugger.errorIf(pPayload == null)) { return null; }

        return create(pName, MessageFlags.GET | MessageFlags.RESPONSE | MessageFlags.PAYLOAD, pPayload);
    }

    public static Message createGetAndPublishResponse(
        string pName,
        INetworkable pPayload
    ) {
        if (Debugger.errorIf(pPayload == null)) { return null; }

        return create(pName, MessageFlags.GET | MessageFlags.PUBLISH | MessageFlags.RESPONSE | MessageFlags.PAYLOAD, pPayload);
    }

    public static Message createResponse(
        Message pAsker,
        INetworkable pPayload
    ) {
        if (Debugger.errorIf(pPayload == null || pAsker == null)) { return null; }

        if (Debugger.errorIf(pAsker.flags.HasAnyFlags(MessageFlags.RESPONSE), pMessage:"You can not respond to a response")) {
            return null;
        }

        return create(pAsker.name, pAsker.flags.AddFlags(MessageFlags.RESPONSE | MessageFlags.PAYLOAD), pPayload);
    }

    public static Message create(
        string pName,
        MessageFlags pFlags,
        INetworkable pPayload = null
    ) {

        if (pPayload == null) {
            return create(pName, pFlags, null, null);
        }

        return create(
            pName,
            pFlags,
            pPayload.GetType(),
            pPayload.asBytes().ToArray()
        );
    }

    protected static Message create(
        string pName,
        MessageFlags pFlags,
        Type pPayloadType,
        byte[] pPayload
    ) {

        Message message = new Message();
        bool hasPayload = pFlags.HasAllFlags(MessageFlags.PAYLOAD);

        if ((hasPayload && pPayloadType == null) || (!hasPayload && pPayloadType != null)) {
            Debugger.printError("Bad payload flag config");
            return null;
        }

        if (string.IsNullOrEmpty(pName) || Encoding.UTF8.GetByteCount(pName) > 15) {
            Debugger.printError("Unable to create message: Command name length is over 15 UTF-8 bytes");
            return null;
        }

        message.flags = pFlags;
        message.name = pName;
        
        if (!hasPayload) { return message; }
        
        if (!NetworkObjectManager.isNetworkable(pPayloadType)) {
            Debugger.printError($"Unable to create message: Payload is not Networkable ({pPayloadType.FullName})");
            return null;
        }

        message.payloadType = pPayloadType;
        message.payload = pPayload;

        return message;
    }

    // api

    public static Message fromRawMessage(RawMessage pRaw) {
        bool hasPayload = pRaw.flags.HasAllFlags(MessageFlags.PAYLOAD);

        return create(
            Marshal.PtrToStringUTF8((IntPtr) pRaw.name),
            pRaw.flags,
            hasPayload ? NetworkObjectManager.getNetworkableType(pRaw.payloadType) : null,
            hasPayload ? new ReadOnlySpan<byte>(pRaw.payload, NetworkConstants.MESSAGE_PAYLOAD_SIZE).ToArray() : null
        );
    }

    public RawMessage packageToRaw() {
        RawMessage raw = new RawMessage();
           
        Span<byte> rawName = new Span<byte>(raw.name, 16);
        rawName.Clear();
        
        // Will truncate if > 15 bytes

        Encoding.UTF8.GetEncoder().Convert(
            name,
            rawName[0..15], // 0 - 15
            flush: true,
            out _,
            out _,
            out _
        );

        raw.flags = flags;

        // Skip payload write
        if (!hasPayload) { return raw; }

        raw.payloadType = NetworkObjectManager.getNetworkableId(payloadType);

        // Write payload
        payload.CopyTo(new Span<byte>(raw.payload, NetworkConstants.MESSAGE_PAYLOAD_SIZE));

        return raw;
    }

    // FIXME: Maybe add more safe guards?
    public T? getPayload<T>() where T : struct, INetworkable {
        if (!hasPayload || NetworkObjectManager.getNetworkableId<T>() != NetworkObjectManager.getNetworkableId(payloadType)) { return null; }

        return MemoryMarshal.Read<T>(payload);
    }

    public ReadOnlySpan<byte> getPayloadBytes() {
        if (!hasPayload) { return ReadOnlySpan<byte>.Empty; }

        return payload;
    }
}

// total 256 bytes
// keep size in sync with NetworkConstants.MESSAGE_SIZE
// keep payload size in sync with NetworkConstants.MESSAGE_PAYLOAD_SIZE
// make sure this stays cleanly divisible by the network buffer size
[StructLayout(LayoutKind.Explicit, Size = 256)] public unsafe struct RawMessage {
    [FieldOffset(0)] public MessageFlags flags; // 1 byte
    [FieldOffset(1)] public byte payloadType; // 1 byte

    // 6 bytes of unused space
    
    // null terminated 15 characters 1 null byte
    [FieldOffset(8)] public fixed byte name[16]; // 16 bytes
    [FieldOffset(24)] public fixed byte payload[232]; // 232 bytes

    public ReadOnlySpan<byte> asBytes() => MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref this, 1));
}
