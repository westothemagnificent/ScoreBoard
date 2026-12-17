using System;
using System.Net;
using System.Net.Sockets;

namespace MissionToMarsCommon;

// FIXME: Pump events to main thread
internal class NetworkListener : IAsyncDisposable {

    // vars

    public TcpListener tcpListener {get; private set;}
    public int port {get; private set;}
    public IPAddress localAddress {get; private set;}

    public Task listenTask {get; private set;}

    private int started;
    private int disposed;

    private readonly CancellationTokenSource lifetimeCts = new();
    private CancellationTokenSource listenCts;

    // events

    private event IncomingConnectionEvent incomingConnectionEvent;

    // factories

    public static NetworkListener openPort(
        int pPort,
        IPAddress pLocalAddress = default
    ) {
        if (pLocalAddress == default) { pLocalAddress = IPAddress.Any; }

        NetworkListener listener = new NetworkListener();

        listener.tcpListener = new TcpListener(pLocalAddress, pPort);
        listener.port = pPort;
        listener.localAddress = pLocalAddress;

        return listener;
    }

    // api

    public void start() {
        if (Interlocked.Exchange(ref started, 1) != 0) { return; }

        listenCts = CancellationTokenSource.CreateLinkedTokenSource(lifetimeCts.Token);
        
        tcpListener.Start();

        listenTask = handleListening().IfFaultedThrowToTop();
    }

    public async Task stop() {
        if (Volatile.Read(ref started) != 1) { return; }
        
        listenCts.Cancel();
        
        await listenTask.AllowCanceled();
        
        // Restart listener
        tcpListener.Dispose();
        tcpListener = new TcpListener(localAddress, port);

        Interlocked.Exchange(ref started, 0);
    }

    // events

    public void whenIncomingConnection(IncomingConnectionEvent pEvent) {
        incomingConnectionEvent += pEvent;
    }

    public void removeWhenIncomingConnection(IncomingConnectionEvent pEvent) {
        incomingConnectionEvent -= pEvent;
    }

    // util

    public Task<TcpClient> waitFor(IPAddress pIp, int pPort) {
        return waitFor(new IPEndPoint(pIp, pPort));
    }

    public async Task<TcpClient> waitFor(IPEndPoint pEndPoint) {
        TaskCompletionSource<TcpClient> tcs = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );

        void handler(TcpClient pTcpC) {
            if (pTcpC.Client.RemoteEndPoint is not IPEndPoint remoteEndPoint) {
                pTcpC.Dispose();
                return;
            }

            if (!remoteEndPoint.Equals(pEndPoint)) {
                pTcpC.Dispose();
                return;
            }

            incomingConnectionEvent -= handler;
            tcs.TrySetResult(pTcpC);
        }

        incomingConnectionEvent += handler;

        return await tcs.Task;
    }

    // functions

    private async Task handleListening() {
        try {
            Task incoming = handleIncomingConnections(listenCts.Token);

            await incoming;
        }
        catch (OperationCanceledException) {
            // Expected
        }
        catch (SocketException) {
            // Can happen on stop
        }
        finally {
            Debugger.print($"Listener on port {port} shutting down...");
        }
    }

    private async Task handleIncomingConnections(CancellationToken pToken) {
        Debugger.print($"Listening on port {port}...");

        while (!pToken.IsCancellationRequested) {
            TcpClient tcpC = await tcpListener.AcceptTcpClientAsync(pToken);
            NetworkConnection.configureTcpClient(tcpC);
            
            Debugger.print($"Incoming connection: {tcpC.Client.RemoteEndPoint}");
            
            try {
                incomingConnectionEvent?.Invoke(tcpC);
            }
            catch {
                tcpC.Dispose();
                throw;
            }
        }
    }

    public async ValueTask DisposeAsync() {
        if (Interlocked.Exchange(ref disposed, 1) != 0) { return; }
        
        // Shutdown
        lifetimeCts.Cancel();

        // Wait for remaining events
        await (listenTask.AllowCanceled() ?? Task.CompletedTask);

        // Interrupt pending network operations
        tcpListener.Dispose();
        lifetimeCts.Dispose();
        listenCts.Dispose();

        incomingConnectionEvent = null;

        GC.SuppressFinalize(this);
    }
}


public delegate void IncomingConnectionEvent(TcpClient pPotentialClient);