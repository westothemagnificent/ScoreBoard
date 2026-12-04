using System;
using System.Net;
using System.Net.Sockets;

namespace MissionToMarsCommon;

public class HardenedNetworkConnection : INetworkConnection {

    // vars

    private NetworkConnection connection;

    // api
    
    public static NetworkConnection connectTo(
        IPAddress pIPAddress,
        int pPort,
        int pLocalPort = 5000,
        TimeSpan timeout = default
    ) => NetworkConnection.connectTo(pIPAddress, pPort, pLocalPort:pLocalPort, timeout:timeout);

    public static Task<NetworkConnection> connectToAsync(
        IPAddress pIPAddress,
        int pPort,
        int pLocalPort = 5000,
        TimeSpan timeout = default
    ) => NetworkConnection.connectToAsync(pIPAddress, pPort, pLocalPort:pLocalPort, timeout:timeout);

    public static NetworkConnection setupConnection(TcpClient pTcpC) => NetworkConnection.setupConnection(pTcpC);

    // api

    public Task start() => connection.start();

    public bool message(Message pMessage) => connection.message(pMessage);

    public void when(string pMessageName, WhenMessageEvent pWhenMessageEvent) => connection.when(pMessageName, pWhenMessageEvent);
    
    // functions
}