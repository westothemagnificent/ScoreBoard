using System;
using System.Net;
using System.Net.Sockets;

namespace MissionToMarsCommon;


public interface INetworkConnection : IDisposable, IAsyncDisposable {

    public Dictionary<string, List<WhenMessageEvent>> _whenMessageEvents { get; set; }

    public abstract static NetworkConnection connectTo(
        IPAddress pIPAddress,
        int pPort,
        int pLocalPort,
        TimeSpan timeout
    );

    public abstract static Task<NetworkConnection> connectToAsync(
        IPAddress pIPAddress,
        int pPort,
        int pLocalPort,
        TimeSpan timeout
    );

    public abstract static NetworkConnection setupConnection(TcpClient pTcpC);
    
}

public delegate void WhenMessageEvent(MessageContext context);

public struct MessageContext {
    // data
    
    public readonly Message message;
    public readonly NetworkConnection thisConnection;


    public MessageContext(
        Message pMessage,
        NetworkConnection pThisConnection
    ) {
        message = pMessage;
        thisConnection = pThisConnection;
    }
}