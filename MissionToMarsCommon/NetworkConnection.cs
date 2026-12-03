using System;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace MissionToMarsCommon;

public class NetworkConnection : IDisposable, IAsyncDisposable {
    // vars

    public int started {get; private set;}
    public TcpClient tcpClient {get; private set;}
    public IPEndPoint remoteEndPoint {get; private set;}

    public Task clientTask {get; private set;}

    private int disposed;

    private readonly CancellationTokenSource cts = new();

    private readonly Channel<Message> messagesToRead = Channel.CreateUnbounded<Message>();
    private readonly Channel<Message> messagesToWrite = Channel.CreateUnbounded<Message>();

    // events

    private readonly Dictionary<string, List<WhenMessageEvent>> whenMessageEvents = new();

    // delegates

    public delegate void WhenMessageEvent(MessageContext context);

    // factories

    public static NetworkConnection connectTo(
        IPAddress pIPAddress,
        int pPort,
        int pLocalPort = 5000,
        TimeSpan timeout = default
    ) {
        IPEndPoint localEndPoint = new IPEndPoint(IPAddress.Any, pLocalPort);
        TcpClient tcpC = new TcpClient(localEndPoint);

        try {
        
            if (timeout == default) { timeout = TimeSpan.FromSeconds(5); }
            
            using CancellationTokenSource cts = new CancellationTokenSource(timeout);

            if (pIPAddress == null) { return null; }

            IAsyncResult result = tcpC.BeginConnect(pIPAddress, pPort, null, null);
            bool success = result.AsyncWaitHandle.WaitOne((int) timeout.TotalMilliseconds, exitContext:true);

            if (!success) {
                tcpC.Close();
                throw new OperationCanceledException();
            }

            tcpC.EndConnect(result);

            NetworkConnection connection = setupConnection(tcpC);
            
            return connection;
        }
        catch (SocketException e) {
            Debugger.printError($"Connection to {pIPAddress}:{pPort} failed: {e.Message}");

            tcpC.Dispose();
            return null;
        }
        catch (OperationCanceledException) {
            Debugger.printError($"Connection to {pIPAddress}:{pPort} timed out");

            tcpC.Dispose();
            return null;
        }
        catch {
            tcpC.Dispose();
            throw;
        }
    }

    public static async Task<NetworkConnection> connectToAsync(
        IPAddress pIPAddress,
        int pPort,
        int pLocalPort = 5000,
        TimeSpan timeout = default
    ) {
        IPEndPoint targetEndPoint = new IPEndPoint(IPAddress.Any, pLocalPort);
        TcpClient tcpC = new TcpClient(targetEndPoint);

        try {
            if (timeout == default) { timeout = TimeSpan.FromSeconds(5); }
            
            using CancellationTokenSource cts = new CancellationTokenSource(timeout);
            
            if (pIPAddress == null) { return null; }

            await tcpC.ConnectAsync(pIPAddress, pPort, cts.Token);

            NetworkConnection connection = setupConnection(tcpC);
            
            return connection;
        }
        catch (SocketException e) {
            Debugger.printError($"Connection to {pIPAddress}:{pPort} failed: {e.Message}");

            tcpC.Dispose();
            return null;
        }
        catch (OperationCanceledException) {
            Debugger.printError($"Connection to {pIPAddress}:{pPort} timed out");

            tcpC.Dispose();
            return null;
        }
        catch {
            tcpC.Dispose();
            throw;
        }
    }

    public static NetworkConnection setupConnection(TcpClient pTcpC) {
        if (pTcpC == null) { return null; }

        NetworkConnection connection = new NetworkConnection();
        
        connection.tcpClient = pTcpC;
        connection.remoteEndPoint = (IPEndPoint) pTcpC.Client.RemoteEndPoint;
        
        return connection;
    }
    
    // api

    public Task start() {
        if (Interlocked.Exchange(ref disposed, 1) != 0) { return clientTask; }

        clientTask = handleConnection(cts.Token);

        Debugger.print($"Client connected: {remoteEndPoint}");

        return clientTask;
    }

    public bool message(Message pMessage) {
        if (!messagesToWrite.Writer.TryWrite(pMessage)) {
            Debugger.printError("Writing to message channel failed, this might because the connection is shuting down");
            return false;
        }

        return true;
    }

    public void when(string pMessageName, WhenMessageEvent pWhenMessageEvent) {
        if (pWhenMessageEvent == null) { return; }

        bool hasOtherSubscribers = !whenMessageEvents.TryAdd(pMessageName, new List<WhenMessageEvent> {pWhenMessageEvent} );

        if (hasOtherSubscribers) {
            whenMessageEvents[pMessageName].Add(pWhenMessageEvent);
        }
    }

    // functions

    private async Task handleConnection(CancellationToken pToken) {
        try {

            using NetworkStream stream = tcpClient.GetStream();

            Task read = handleRead(stream, pToken);
            Task write = handleWrite(stream, pToken);
            Task events = handleEvents(pToken);

            // Cancel when either finishes
            await Task.WhenAny(read, write, events);
            
            cts.Cancel();

            await Task.WhenAll(read, write, events);
        }
        catch (OperationCanceledException) {
            // Expected
        }
        finally {
            Debugger.print($"Client disconnected ({remoteEndPoint})");

            messagesToRead.Writer.TryComplete();
            messagesToWrite.Writer.TryComplete();

            tcpClient.Dispose();
            cts.Dispose();
        }
    }

    private async Task handleRead(NetworkStream pStream, CancellationToken pToken) {
        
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
        // Write data until the client disconnects
        await foreach (Message message in messagesToWrite.Reader.ReadAllAsync(pToken)) {
            RawMessage raw = message.packageToRaw();

            byte[] bytes = raw.asBytes().ToArray();

            await pStream.WriteAsync(bytes, pToken);
        }
    }

    private async Task handleEvents(CancellationToken pToken) {
        await foreach (Message message in messagesToRead.Reader.ReadAllAsync(pToken)) {

            if (whenMessageEvents.TryGetValue(message.commandName, out List<WhenMessageEvent> subscribers)) {

                foreach (WhenMessageEvent subscriber in subscribers) {
                    subscriber?.Invoke(new MessageContext(message, this));
                }
            }
        }
    }

    public async ValueTask DisposeAsync() {
        if (Volatile.Read(ref disposed) == 1) { return; }
        
        Dispose();
        
        // Wait for remaining events
        await (clientTask ?? Task.CompletedTask);
    }

    public void Dispose() {
        if (Interlocked.Exchange(ref disposed, 1) != 0) { return; }

        // Shutdown
        cts?.Cancel();

        messagesToRead.Writer.TryComplete();
        messagesToWrite.Writer.TryComplete();

        // Interrupt pending network operations
        tcpClient?.Dispose();

        GC.SuppressFinalize(this);
    }
}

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