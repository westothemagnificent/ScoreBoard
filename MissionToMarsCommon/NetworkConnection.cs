using System;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace MissionToMarsCommon;

public class NetworkConnection : IAsyncDisposable {
    // vars

    public bool started {get; private set;}
    public TcpClient tcpClient {get; private set;}

    public Task clientTask {get; private set;}

    private bool disposed = false;

    private readonly CancellationTokenSource cts = new();

    private readonly Channel<Message> messagesToRead = Channel.CreateUnbounded<Message>();
    private readonly Channel<Message> messagesToWrite = Channel.CreateUnbounded<Message>();

    // events

    private readonly Dictionary<string, List<WhenMessageEvent>> whenMessageEvents = new();

    // delegates

    public delegate void WhenMessageEvent(MessageContext context);

    // factories

    public static NetworkConnection connectTo(IPAddress pIPAddress, int pPort, int pLocalPort = 5000) {
        if (pIPAddress == null) { return null; }

        IPEndPoint endPoint = new IPEndPoint(IPAddress.Any, pLocalPort);
        
        TcpClient tcpC = new TcpClient(endPoint);

        tcpC.Connect(pIPAddress, pPort);

        NetworkConnection connection = setupConnection(tcpC);

        Console.WriteLine($"Client connected: {tcpC.Client.RemoteEndPoint}");
        
        return connection;
    }

    public static async Task<NetworkConnection> connectToAsync(IPAddress pIPAddress, int pPort, int pLocalPort = 5000) {
        if (pIPAddress == null) { return null; }

        IPEndPoint endPoint = new IPEndPoint(IPAddress.Any, pLocalPort);
        
        TcpClient tcpC = new TcpClient(endPoint);

        await tcpC.ConnectAsync(pIPAddress, pPort);

        NetworkConnection connection = setupConnection(tcpC);

        Console.WriteLine($"Client connected: {tcpC.Client.RemoteEndPoint}");
        
        return connection;
    }

    public static NetworkConnection setupConnection(TcpClient pTcpC) {
        if (pTcpC == null) { return null; }

        NetworkConnection connection = new NetworkConnection();
        
        connection.tcpClient = pTcpC;

        Console.WriteLine($"Client connected: {pTcpC.Client.RemoteEndPoint}");
        
        return connection;
    }
    
    // api

    public Task startConnection() {
        if (started) { return clientTask; }

        clientTask = handleConnection(cts.Token);

        started = true;

        return clientTask;
    }

    public bool message(Message pMessage) {
        if (!messagesToWrite.Writer.TryWrite(pMessage)) {
            Console.Error.WriteLine("Writing to message channel failed");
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
            cts.Cancel();

            messagesToRead.Writer.TryComplete();
            messagesToWrite.Writer.TryComplete();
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
                        Console.Write("Connection closed in the middle of a message");
                    }

                    return;
                }

                offset += bytesRead;
            }

            RawMessage raw = Unsafe.ReadUnaligned<RawMessage>(ref buffer[offset - NetworkConstants.MESSAGE_SIZE]);
            Message message = Message.fromRawMessage(raw);

            if (message == null) {
                Console.WriteLine("Received a malformed message");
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
        Console.WriteLine($"Client disconnected ({tcpClient.Client.RemoteEndPoint})");

        // shutdown
        cts.Cancel();

        // safe
        messagesToWrite.Writer.TryComplete();

        await (clientTask ?? Task.CompletedTask);

        // dispose
        tcpClient.Dispose();
        cts.Dispose();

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