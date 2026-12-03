using System;
using System.Net;
using System.Net.Sockets;
using System.Threading.Channels;

namespace MissionToMarsCommon;

public class NetworkListener : IDisposable, IAsyncDisposable {

    // vars

    public int started {get; private set;}
    public TcpListener tcpListener {get; private set;}
    public int port {get; private set;}

    public Task listenTask {get; private set;}

    private int disposed;

    private readonly object drainingConnectionsLock = new object();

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

        listener.tcpListener = new TcpListener(pLocalAddress, pPort);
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

    public Task listen() {
        if (Interlocked.Exchange(ref disposed, 1) != 0) { return listenTask; }

        tcpListener.Start();

        listenTask = handleListening(cts.Token);

        return listenTask;
    }

    public void whenConnection(ClientConnectedEvent clientConnectedEvent) {
        clientConnected += clientConnectedEvent;
    }

    // releases control of all current connections the to consumer. Giving the consumer control over lifetime
    public List<NetworkConnection> releaseControl() {
        List<NetworkConnection> released = new();
        
        lock (drainingConnectionsLock) {
            if (Volatile.Read(ref disposed) == 1) { return released; }
            
            while (connections.Reader.TryRead(out NetworkConnection connection)) {
                released.Add(connection);
            }
        }

        return released;
    }

    // functions

    private async Task handleListening(CancellationToken pToken) {
        try {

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
            Debugger.print("Disconnecting clients...");
            
            cts.Dispose();

            incomingConnections.Writer.TryComplete();
            connections.Writer.TryComplete();

            while (incomingConnections.Reader.TryRead(out TcpClient incoming)) {
                incoming.Dispose();
            }

            List<NetworkConnection> remainingConnections = new();

            lock (drainingConnectionsLock) {
                while (connections.Reader.TryRead(out NetworkConnection connection)) {
                    remainingConnections.Add(connection);
                }
            }

            foreach (NetworkConnection connection in remainingConnections) {
                await connection.DisposeAsync();
            }
        }
    }

    private async Task handleIncomingConnections(CancellationToken pToken) {
        Debugger.print($"Listening on port {port}...");

        while (!pToken.IsCancellationRequested) {
            TcpClient tcpC = await tcpListener.AcceptTcpClientAsync(pToken);
            
            Debugger.print($"Incoming connection: {tcpC.Client.RemoteEndPoint}");
            
            try {
                await incomingConnections.Writer.WriteAsync(tcpC, pToken);
            }
            catch {
                tcpC.Dispose();
                throw;
            }
        }
    }

    private async Task handleConnections(CancellationToken pToken) {
        await foreach (TcpClient tcpC in incomingConnections.Reader.ReadAllAsync(pToken)) {
            
            // let the handler decide who gets to connect
            if (!incomingConnectionHandler(tcpC)) {
                tcpC.Dispose();
                continue;
            }

            NetworkConnection connection = NetworkConnection.setupConnection(tcpC);
                    
            _ = connection.start();
            
            // edge case
            try {
                await connections.Writer.WriteAsync(connection, pToken);
            }
            catch {
                connection.Dispose();
                throw;
            }

            clientConnected?.Invoke(connection);
        }
    }

    // all connections allowed
    private static bool defaultIncomingConnectionHandler(TcpClient tcpClient) => true;

    public async ValueTask DisposeAsync() {
        if (Volatile.Read(ref disposed) == 1) { return; }
        
        Dispose();

        // Wait for remaining events
        await (listenTask ?? Task.CompletedTask);
    }

    public void Dispose() {
        if (Interlocked.Exchange(ref disposed, 1) != 0) { return; }

        // Shutdown
        cts?.Cancel();
        
        connections.Writer.TryComplete();
        incomingConnections.Writer.TryComplete();

        // Interrupt pending network operations
        tcpListener?.Dispose();

        GC.SuppressFinalize(this);
    }
}
