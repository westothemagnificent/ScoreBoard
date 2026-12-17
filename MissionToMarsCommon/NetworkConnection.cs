using System;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace MissionToMarsCommon;

public class NetworkConnection : IAsyncDisposable {
    // vars
    
    public TcpClient tcpClient {get; private set;}
    public IPEndPoint ipEndPoint {get; private set;}
    public int localPort {get; private set;}
    public NetworkConnectionRole role {get; private set;}

    public bool isConnected => tcpClient?.Connected ?? false;

    public Task clientTask {get; private set;}

    private NetworkListener listenerForInbound;

    private SynchronizationContext syncContext;

    private int started;
    private int disposed;

    private readonly CancellationTokenSource lifetimeCts = new();

    private readonly Channel<Message> messagesToRead = Channel.CreateUnbounded<Message>();
    private readonly Channel<Message> messagesToWrite = Channel.CreateUnbounded<Message>();

    // events

    private Dictionary<WhenMessageTrigger, List<WhenMessageEvent>> whenMessageEvents = new();

    private event ConnectedEvent connectedEvent;
    private event ConnectionLostEvent connectionLostEvent;
    private event ConnectionRestoredEvent connectionRestoredEvent;
    private event ConnectionRestoreFailedEvent connectionRestoreFailedEvent;
    private event ConnectionDoneEvent connectionDoneEvent;

    // factories

    public static NetworkConnection listenFor(
        IPAddress pIPAddress,
        int pPort,
        int pLocalPort
    ) {
        return setupConnection(pIPAddress, pPort, pLocalPort, NetworkConnectionRole.INBOUND);
    }

    public static NetworkConnection listenFor(
        IPEndPoint pIpEndPoint,
        int pLocalPort
    ) {
        return listenFor(pIpEndPoint.Address, pIpEndPoint.Port, pLocalPort);
    }

    public static NetworkConnection connectTo(
        IPAddress pIPAddress,
        int pPort,
        int pLocalPort = 5000
    ) {
        return setupConnection(pIPAddress, pPort, pLocalPort, NetworkConnectionRole.OUTBOUND);
    }

    public static NetworkConnection connectTo(
        IPEndPoint endPoint,
        int pLocalPort = 5000
    ) {
        return connectTo(endPoint.Address, endPoint.Port, pLocalPort:pLocalPort);
    }

    private static NetworkConnection setupConnection(
        IPEndPoint pIpEndPoint,
        int pLocalPort,
        NetworkConnectionRole pRole
    ) {
        return setupConnection(pIpEndPoint.Address, pIpEndPoint.Port, pLocalPort, pRole);
    }

    private static NetworkConnection setupConnection(
        IPAddress pIp,
        int pPort,
        int pLocalPort,
        NetworkConnectionRole pRole
    ) {
        NetworkConnection connection = new NetworkConnection();
        
        connection.ipEndPoint = new IPEndPoint(pIp, pPort);
        connection.localPort = pLocalPort;

        if (pRole == NetworkConnectionRole.OUTBOUND) {
            connection.role = NetworkConnectionRole.OUTBOUND;
        }
        else {
            connection.role = NetworkConnectionRole.INBOUND;
            connection.listenerForInbound = NetworkListener.openPort(pLocalPort);
        }

        connection.syncContext = SynchronizationContext.Current;

        if (Debugger.fatalIf(
            connection.syncContext == null,
            ErrorCodes.ERROR_GENERIC,
            pMessage:"NetworkConnection requires a SynchronizationContext to pump events to the main thread"
        )) {
            return null;
        }
        
        return connection;
    }
    
    // api

    public void start() {
        if (Interlocked.Exchange(ref started, 1) != 0) { return; }

        clientTask = handleClient().IfFaultedThrowToTop();
    }

    public bool message(Message pMessage) {
        if (Debugger.errorIf(pMessage == null)) { return false; }

        if (!messagesToWrite.Writer.TryWrite(pMessage)) {
            Debugger.printError("Writing to message channel failed, this might because the connection is shuting down");
            return false;
        }

        return true;
    }

    // event functions

    // adding

    public void whenMessageGet(string pMessageName, WhenMessageEvent pWhenMessageEvent) {
        whenMessage(pMessageName, MessageFlags.GET, pWhenMessageEvent);
    }

    public void whenMessagePublish(string pMessageName, WhenMessageEvent pWhenMessageEvent) {
        whenMessage(pMessageName, MessageFlags.PUBLISH | MessageFlags.PAYLOAD, pWhenMessageEvent);
    }

    public void whenMessageGetAndPublish(string pMessageName, WhenMessageEvent pWhenMessageEvent) {
        whenMessage(pMessageName, MessageFlags.GET | MessageFlags.PUBLISH | MessageFlags.PAYLOAD, pWhenMessageEvent);
    }

    public void whenGetResponse(string pMessageName, WhenMessageEvent pWhenMessageEvent) {
        whenMessage(pMessageName, MessageFlags.GET | MessageFlags.RESPONSE | MessageFlags.PAYLOAD, pWhenMessageEvent);
    }

    public void whenGetAndPublishResponse(string pMessageName, WhenMessageEvent pWhenMessageEvent) {
        whenMessage(pMessageName, MessageFlags.GET | MessageFlags.PUBLISH | MessageFlags.RESPONSE | MessageFlags.PAYLOAD, pWhenMessageEvent);
    }

    public void whenResponse(Message pAsker, WhenMessageEvent pWhenMessageEvent) {
        if (pAsker == null || pAsker.flags.HasAnyFlags(MessageFlags.RESPONSE)) {
            return;
        }

        whenMessage(pAsker.name, pAsker.flags.AddFlags(MessageFlags.RESPONSE | MessageFlags.PAYLOAD), pWhenMessageEvent);
    }

    public void whenMessage(string pMessageName, MessageFlags pExactFlags, WhenMessageEvent pWhenMessageEvent) {
        if (pWhenMessageEvent == null || string.IsNullOrEmpty(pMessageName)) { return; }

        WhenMessageTrigger trigger = new WhenMessageTrigger(pMessageName, pExactFlags);

        lock (whenMessageEvents) {
            bool hasOtherSubscribers = !whenMessageEvents.TryAdd(trigger, new List<WhenMessageEvent> {pWhenMessageEvent} );

            if (hasOtherSubscribers) {
                whenMessageEvents[trigger].Add(pWhenMessageEvent);
            }
        }
    }

    public void whenConnected(ConnectedEvent pEvent) {
        connectedEvent += pEvent;
    }

    public void whenConnectionLost(ConnectionLostEvent pEvent) {
        connectionLostEvent += pEvent;
    }

    public void whenConnectionRestored(ConnectionRestoredEvent pEvent) {
        connectionRestoredEvent += pEvent;
    }

    public void whenConnectionRestoreFailed(ConnectionRestoreFailedEvent pEvent) {
        connectionRestoreFailedEvent += pEvent;
    }

    public void whenConnectionDoneEvent(ConnectionDoneEvent pEvent) {
        connectionDoneEvent += pEvent;
    }
    
    // removing

    public void removeWhenMessageGet(string pMessageName, WhenMessageEvent pWhenMessageEvent) {
        removeWhenMessage(pMessageName, MessageFlags.GET, pWhenMessageEvent);
    }

    public void removeWhenMessagePublish(string pMessageName, WhenMessageEvent pWhenMessageEvent) {
        removeWhenMessage(pMessageName, MessageFlags.PUBLISH | MessageFlags.PAYLOAD, pWhenMessageEvent);
    }

    public void removeWhenMessageGetAndPublish(string pMessageName, WhenMessageEvent pWhenMessageEvent) {
        removeWhenMessage(pMessageName, MessageFlags.GET | MessageFlags.PAYLOAD, pWhenMessageEvent);
    }

    public void removeWhenGetResponse(string pMessageName, WhenMessageEvent pWhenMessageEvent) {
        removeWhenMessage(pMessageName, MessageFlags.GET | MessageFlags.RESPONSE | MessageFlags.PAYLOAD, pWhenMessageEvent);
    }

    public void removeWhenGetAndPublishResponse(string pMessageName, WhenMessageEvent pWhenMessageEvent) {
        removeWhenMessage(pMessageName, MessageFlags.GET | MessageFlags.PUBLISH | MessageFlags.RESPONSE | MessageFlags.PAYLOAD, pWhenMessageEvent);
    }

    public void removeWhenResponse(Message pMessage, WhenMessageEvent pWhenMessageEvent) {
        if (pMessage == null) { return; }

        removeWhenMessage(pMessage.name, pMessage.flags.AddFlags(MessageFlags.RESPONSE | MessageFlags.PAYLOAD), pWhenMessageEvent);
    }

    // FIXME: Possibly rework this function
    public void removeWhenMessage(string pMessageName, MessageFlags pExactFlags, WhenMessageEvent pWhenMessageEvent) {
        if (pWhenMessageEvent == null || string.IsNullOrEmpty(pMessageName)) { return; }

        WhenMessageTrigger trigger = new WhenMessageTrigger(pMessageName, pExactFlags);

        lock (whenMessageEvents) {
            if (!whenMessageEvents.TryGetValue(trigger, out List<WhenMessageEvent> list)) { return; }

            list.Remove(pWhenMessageEvent);

            if (list.Count == 0) {
                whenMessageEvents.Remove(trigger);
            }
        }
    }

    public void removeWhenConnected(ConnectedEvent pEvent) {
        connectedEvent -= pEvent;
    }

    public void removeWhenConnectionLost(ConnectionLostEvent pEvent) {
        connectionLostEvent -= pEvent;
    }

    public void removeWhenConnectionRestored(ConnectionRestoredEvent pEvent) {
        connectionRestoredEvent -= pEvent;
    }

    public void removeWhenConnectionRestoreFailed(ConnectionRestoreFailedEvent pEvent) {
        connectionRestoreFailedEvent -= pEvent;
    }

    public void removeWhenConnectionDoneEvent(ConnectionDoneEvent pEvent) {
        connectionDoneEvent -= pEvent;
    }

    // functions

    private async Task handleClient() {
        try {
            using CancellationTokenSource runCts = CancellationTokenSource.CreateLinkedTokenSource(lifetimeCts.Token);
            
            Task events = handleEvents(runCts.Token);
            Task connection = handleConnection(runCts.Token);

            await Task.WhenAny(connection, events);
            
            runCts.Cancel();

            await Task.WhenAll(connection, events).AllowCanceled();
        }
        catch (OperationCanceledException) {
            // Expected
        }
    }

    private async Task handleConnection(CancellationToken pLifetimeToken) {
        bool firstConnectionFlag = true;

        while (!pLifetimeToken.IsCancellationRequested) {

            if (isConnected) {

                using CancellationTokenSource connectionCts = CancellationTokenSource.CreateLinkedTokenSource(pLifetimeToken);

                try {
                    using NetworkStream stream = tcpClient.GetStream();

                    // Hand shake

                    HandShake myHandShake = new HandShake(NetworkObjectManager.registrySignature);

                    await stream.WriteAsync(myHandShake.asBytes().ToArray(), connectionCts.Token);

                    byte[] otherHandShakeBytes = new byte[Unsafe.SizeOf<HandShake>()];

                    await stream.ReadExactlyAsync(otherHandShakeBytes, connectionCts.Token);

                    HandShake otherHandShake = Unsafe.ReadUnaligned<HandShake>(ref otherHandShakeBytes[0]);

                    if (myHandShake != otherHandShake) {

                        Debugger.print(myHandShake.registrySig);
                        Debugger.print(otherHandShake.registrySig);

                        if (role == NetworkConnectionRole.OUTBOUND) {
                            Debugger.print($"Unable to connect fully to ({ipEndPoint}): Hand shake failed", pErrorLevel:Debugger.ErrorLevel.FAIL);
                            Debugger.print("Hint: The Network Registry is likely being out of sync. Rebuild with the updated code.", pErrorLevel:Debugger.ErrorLevel.FAIL);

                            // Kill current client
                            tcpClient?.Dispose();
                            tcpClient = null;

                            // Also give up
                            break;
                        }
                        else {
                            Debugger.print($"Unable to fully accept client ({ipEndPoint}): Hand shake failed", pErrorLevel:Debugger.ErrorLevel.FAIL);

                            // Kill current client
                            tcpClient?.Dispose();
                            tcpClient = null;

                            // Skip
                            continue;
                        }
                    }

                    // Begin read / write tasks

                    Task read = handleRead(stream, connectionCts.Token);
                    Task write = handleWrite(stream, connectionCts.Token);
                    
                    syncContext.Send(
                        _ => {
                            connectedEvent?.Invoke(firstConnectionFlag);
                        },
                        null
                    );

                    firstConnectionFlag = false;

                    Debugger.print($"Client connected: {ipEndPoint}");

                    // Cancel when either finishes
                    await Task.WhenAny(read, write).AllowCanceled();

                    connectionCts.Cancel();
                    
                    await Task.WhenAll(read, write).AllowCanceled();
                }
                catch (OperationCanceledException) {
                    // Expected
                }
                catch (IOException) {
                    // Expected if disconnected forcefully (Like a crash from the other computer)
                }
                catch (SocketException) {
                    // Can happen
                }
            }
            
            if (!firstConnectionFlag) {
                syncContext.Send(
                    _ => {
                        connectionLostEvent?.Invoke();
                    },
                    null
                );
            }
            
            // Reconnection handling

            pLifetimeToken.ThrowIfCancellationRequested();
            
            // Release old tcp client
            tcpClient?.Dispose();
            tcpClient = null;
            
            if (!firstConnectionFlag) { Debugger.print($"Reconnecting to {ipEndPoint}..."); }

            TcpClient newClient;

            if (role == NetworkConnectionRole.INBOUND) {
                // Careful ordering
                Task<TcpClient> waitTask = listenerForInbound.waitFor(ipEndPoint);
                listenerForInbound.start();
                newClient = await waitTask;
                await listenerForInbound.stop();
            }
            else {
                newClient = await tcpConnectToAsync(ipEndPoint, pLocalPort:localPort);
            }

            tcpClient = newClient;

            if (!firstConnectionFlag) {
                if (isConnected) {
                    syncContext.Send(
                        _ => {
                            connectionRestoredEvent?.Invoke();
                        },
                        null
                    );

                    Debugger.print($"Connection restored! ({ipEndPoint})", pErrorLevel:Debugger.ErrorLevel.GOOD);
                }
                else {
                    syncContext.Send(
                        _ => {
                            connectionRestoreFailedEvent?.Invoke();
                        },
                        null
                    );

                    Debugger.print($"Could not restore connection to ({ipEndPoint})...", pErrorLevel:Debugger.ErrorLevel.FAIL);
                }
            }

            if (!isConnected) {
                // Retry again in 2 seconds
                await Task.Delay(2000, pLifetimeToken);
            }
        }
        
        syncContext.Send(
            _ => {
                connectionDoneEvent?.Invoke();
            },
            null
        );

        Debugger.print($"Client disconnected ({ipEndPoint})");
    }

    private async Task handleRead(NetworkStream pStream, CancellationToken pToken) {
        if (pStream == null) { return; }
        
        byte[] buffer = new byte[NetworkConstants.NETWORK_BUFFER_SIZE];

        // Read data until the client disconnects
        while (!pToken.IsCancellationRequested) {
            int offset = 0;

            while (offset < NetworkConstants.MESSAGE_SIZE) {

                int bytesRead = await pStream.ReadAsync(
                    buffer.AsMemory(offset, NetworkConstants.MESSAGE_SIZE - offset),
                    pToken
                );

                if (bytesRead == 0) {
                    if (offset != 0) {
                        Debugger.print("Connection closed in the middle of a message", pErrorLevel:Debugger.ErrorLevel.WARNING);
                    }

                    return;
                }

                offset += bytesRead;
            }

            RawMessage raw = Unsafe.ReadUnaligned<RawMessage>(ref buffer[offset - NetworkConstants.MESSAGE_SIZE]);
            Message message = Message.fromRawMessage(raw);

            if (message == null) {
                Debugger.print("Received a malformed message", pErrorLevel:Debugger.ErrorLevel.WARNING);
                continue;
            }

            await messagesToRead.Writer.WriteAsync(message, pToken);
        }
    }

    private async Task handleWrite(NetworkStream pStream, CancellationToken pToken) {
        if (pStream == null) { return; }

        // Write data until the client disconnects
        while (await messagesToWrite.Reader.WaitToReadAsync(pToken)) {
            
            if (!messagesToWrite.Reader.TryPeek(out Message message)) {
                continue;
            }

            if (Debugger.errorIf(message == null, ErrorCodes.ERROR_GENERIC)) {
                // Purge bad message
                messagesToWrite.Reader.TryRead(out _);
                continue;
            }

            RawMessage raw = message.packageToRaw();

            byte[] bytes = raw.asBytes().ToArray();

            await pStream.WriteAsync(bytes, pToken);

            messagesToWrite.Reader.TryRead(out _);
        }
    }

    private async Task handleEvents(CancellationToken pToken) {
        await foreach (Message message in messagesToRead.Reader.ReadAllAsync(pToken)) {

            WhenMessageTrigger candidate = new WhenMessageTrigger(message.name, message.flags);

            WhenMessageEvent[] subscribers;
            
            lock (whenMessageEvents) {
                if (!whenMessageEvents.TryGetValue(candidate, out List<WhenMessageEvent> list)) {
                    Debugger.print($"No event processors for message: '{candidate.name}' with: '{candidate.exactFlags}' flags", pErrorLevel:Debugger.ErrorLevel.WARNING);
                    Debugger.print("This can indicate an error in net code", pErrorLevel:Debugger.ErrorLevel.WARNING);
                    continue;
                }

                subscribers = list.ToArray();
            }

            foreach (WhenMessageEvent subscriber in subscribers) {
                syncContext.Send(
                    _ => {
                        subscriber?.Invoke(new MessageContext(message, this));
                    },
                    null
                );
            }
        }
    }

    // helpers

    private static TcpClient tcpConnectTo(
        IPEndPoint endPoint,
        int pLocalPort = 5000,
        TimeSpan pTimeout = default
    ) {
        return tcpConnectTo(endPoint.Address, endPoint.Port, pLocalPort:pLocalPort, pTimeout:pTimeout);
    }

    private static TcpClient tcpConnectTo(
        IPAddress pIPAddress,
        int pPort,
        int pLocalPort = 5000,
        TimeSpan pTimeout = default
    ) {
        IPEndPoint localEndPoint = new IPEndPoint(IPAddress.Any, pLocalPort);
        TcpClient tcpC = new TcpClient(localEndPoint);

        configureTcpClient(tcpC);

        try {

            if (pTimeout == default) { pTimeout = TimeSpan.FromSeconds(5); }

            using CancellationTokenSource cts = new CancellationTokenSource(pTimeout);

            if (pIPAddress == null) { return null; }

            IAsyncResult result = tcpC.BeginConnect(pIPAddress, pPort, null, null);
            bool success = result.AsyncWaitHandle.WaitOne((int)pTimeout.TotalMilliseconds, exitContext: true);

            if (!success) {
                tcpC.Close();
                throw new OperationCanceledException();
            }

            tcpC.EndConnect(result);

            return tcpC;
        }
        catch (SocketException e) {
            Debugger.print($"Connection to {pIPAddress}:{pPort} failed: {e.Message}", pErrorLevel:Debugger.ErrorLevel.FAIL);

            tcpC.Dispose();
            return null;
        }
        catch (IOException e) {
            Debugger.print($"Connection to {pIPAddress}:{pPort} failed: {e.Message}", pErrorLevel:Debugger.ErrorLevel.FAIL);

            tcpC.Dispose();
            return null;
        }
        catch (OperationCanceledException) {
            Debugger.print($"Connection to {pIPAddress}:{pPort} timed out", pErrorLevel:Debugger.ErrorLevel.FAIL);

            tcpC.Dispose();
            return null;
        }
        catch {
            tcpC.Dispose();
            throw;
        }
    }

    private static Task<TcpClient> tcpConnectToAsync(
        IPEndPoint endPoint,
        int pLocalPort = 5000,
        TimeSpan pTimeout = default
    ) {
        return tcpConnectToAsync(endPoint.Address, endPoint.Port, pLocalPort:pLocalPort, pTimeout:pTimeout);
    }

    private static async Task<TcpClient> tcpConnectToAsync(
        IPAddress pIPAddress,
        int pPort,
        int pLocalPort = 5000,
        TimeSpan pTimeout = default
    ) {
        IPEndPoint localEndPoint = new IPEndPoint(IPAddress.Any, pLocalPort);
        TcpClient tcpC = new TcpClient(localEndPoint);

        configureTcpClient(tcpC);

        try {
            if (pTimeout == default) { pTimeout = TimeSpan.FromSeconds(5); }
            
            using CancellationTokenSource cts = new CancellationTokenSource(pTimeout);
            
            if (pIPAddress == null) { return null; }

            await tcpC.ConnectAsync(pIPAddress, pPort, cts.Token);

            return tcpC;
        }
        catch (SocketException e) {
            Debugger.print($"Connection to {pIPAddress}:{pPort} failed: {e.Message}", pErrorLevel:Debugger.ErrorLevel.FAIL);

            tcpC.Dispose();
            return null;
        }
        catch (IOException e) {
            Debugger.print($"Connection to {pIPAddress}:{pPort} failed: {e.Message}", pErrorLevel:Debugger.ErrorLevel.FAIL);

            tcpC.Dispose();
            return null;
        }
        catch (OperationCanceledException) {
            Debugger.print($"Connection to {pIPAddress}:{pPort} timed out", pErrorLevel:Debugger.ErrorLevel.FAIL);

            tcpC.Dispose();
            return null;
        }
        catch {
            tcpC.Dispose();
            throw;
        }
    }

    // HACK: Crappy method sharing
    internal static void configureTcpClient(TcpClient pTcpC) {
        // Fixes the prison of TIME_WAIT since we are using fixed ports
        // FIXME: This does not seem to work
        pTcpC.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);

        // Enable TCP Keep-Alive
        // TODO: Figure out way to increase intervals for windows
        pTcpC.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);
        pTcpC.Client.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveTime, 1);
        pTcpC.Client.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveInterval, 1);
        pTcpC.Client.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveRetryCount, 1);
    }
    
    // lifetime

    public async ValueTask DisposeAsync() {
        if (Interlocked.Exchange(ref disposed, 1) != 0) { return; }
        
        // Shutdown
        lifetimeCts.Cancel();

        messagesToRead.Writer.TryComplete();
        messagesToWrite.Writer.TryComplete();
        
        // Wait for remaining events
        await (clientTask.AllowCanceled() ?? Task.CompletedTask);
        
        // Interrupt pending network operations
        tcpClient?.Dispose();
        await (listenerForInbound?.DisposeAsync() ?? ValueTask.CompletedTask);

        connectedEvent = null;
        connectionLostEvent = null;
        connectionRestoredEvent = null;
        connectionRestoreFailedEvent = null;
        connectionDoneEvent = null;

        whenMessageEvents = null;
        
        GC.SuppressFinalize(this);
    }
}

public delegate void WhenMessageEvent(MessageContext pContext);

public delegate void ConnectedEvent(bool pFirstConnection);
public delegate void ConnectionLostEvent();
public delegate void ConnectionRestoredEvent();
public delegate void ConnectionRestoreFailedEvent();
public delegate void ConnectionDoneEvent();

public readonly record struct WhenMessageTrigger(string name, MessageFlags exactFlags);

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

public enum NetworkConnectionRole {
    OUTBOUND,
    INBOUND
}