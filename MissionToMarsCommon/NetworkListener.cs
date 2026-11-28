using System;
using System.Net;
using System.Net.Sockets;
using System.Threading.Channels;

namespace MissionToMarsCommon;

public class NetworkListener : IAsyncDisposable {

    // vars
    
    public int port {get; private set;}

    private TcpListener listener;
    private Task listenTask;

    private IncomingConnectionHandler incomingConnectionHandler;

    private Channel<NetworkConnection> connections = Channel.CreateUnbounded<NetworkConnection>();
    private Channel<TcpClient> incomingConnections = Channel.CreateUnbounded<TcpClient>();

    private readonly CancellationTokenSource cts = new();

    // delegates

    public delegate bool IncomingConnectionHandler(TcpClient potentialClient);

    public delegate void ClientConnectedEvent(NetworkConnection client);
    
    private event ClientConnectedEvent clientConnected;

    // factories

    public static NetworkListener openPort(
        int pPort,
        IncomingConnectionHandler pHandler = default,
        IPAddress pLocalAddress = default,
        int pConnectionsChannelCap = 0,
        int pIncomingConnectionsChannelCap = 3
    ) {
        if (pLocalAddress == default) { pLocalAddress = IPAddress.Any; }
        if (pHandler == default) { pHandler = defaultIncomingConnectionHandler; }

        NetworkListener listener = new NetworkListener();

        listener.listener = new TcpListener(pLocalAddress, pPort);
        listener.port = pPort;
        listener.incomingConnectionHandler = pHandler;

        if (pConnectionsChannelCap == 0) {
            listener.connections = Channel.CreateUnbounded<NetworkConnection>();
        }
        else {
            listener.connections = Channel.CreateBounded<NetworkConnection>(pConnectionsChannelCap);
        }

        if (pIncomingConnectionsChannelCap == 0) {
            listener.incomingConnections = Channel.CreateUnbounded<TcpClient>();
        }
        else {
            listener.incomingConnections = Channel.CreateBounded<TcpClient>(pIncomingConnectionsChannelCap);
        }

        return listener;
    }

    // api

    public void listen() {
        listenTask = handleListening(cts.Token);
    }

    public void whenConnection(ClientConnectedEvent clientConnectedEvent) {
        clientConnected += clientConnectedEvent;
    }

    // functions

    private async Task handleListening(CancellationToken pToken) {
        try {
            listener.Start();

            Task incoming = handleIncomingConnections(pToken);
            Task connections = handleConnections(pToken);

            // Cancel when either finishes
            await Task.WhenAny(incoming, connections);
            
            cts.Cancel();

            await Task.WhenAll(incoming, connections);
        }
        catch (OperationCanceledException) {
            // Expected
        }
        finally {
            Console.WriteLine("Disconnecting clients...");
            await foreach (NetworkConnection connection in connections.Reader.ReadAllAsync(pToken)) {
                await connection.DisposeAsync();
            }
        }
    }

    private async Task handleIncomingConnections(CancellationToken pToken) {
        Console.WriteLine($"Listening on port {port}...");

        while (!pToken.IsCancellationRequested) {
            TcpClient tcpC = await listener.AcceptTcpClientAsync(pToken);
            
            Console.WriteLine($"Incoming connection: {tcpC.Client.RemoteEndPoint}");
            
            await incomingConnections.Writer.WriteAsync(tcpC, pToken);
        }
    }

    private async Task handleConnections(CancellationToken pToken) {
        await foreach (TcpClient tcpC in incomingConnections.Reader.ReadAllAsync(pToken)) {

            // if the handler says so
            if (incomingConnectionHandler(tcpC)) {
                NetworkConnection connection = NetworkConnection.setupConnection(tcpC);
                        
                connection.startConnection();
                
                await connections.Writer.WriteAsync(connection, pToken);

                clientConnected(connection);
            }
        }
    }

    // all connections allowed
    private static bool defaultIncomingConnectionHandler(TcpClient tcpClient) => true;

    public async ValueTask DisposeAsync() {
        // shutdown
        cts.Cancel();
        await (listenTask ?? Task.CompletedTask);

        // dispose
        listener.Dispose();

        GC.SuppressFinalize(this);
    }
}
