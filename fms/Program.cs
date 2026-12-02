using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using MissionToMarsCommon;

namespace FMS;

public class FMS {

    public static NetworkConnection JSD {get; private set;}
    public static NetworkConnection TB1 {get; private set;}
    public static NetworkConnection TB2 {get; private set;}

    private static readonly TaskCompletionSource<bool> allDevicesConnected = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public static async Task Main() {
        NetworkObjectManager.warmUp();

        NetworkListener listener = NetworkListener.openPort(NetworkConstants.FMS_PORT, pHandler:handleIncomingConnections, pLocalAddress:NetworkConstants.FMS_IP);
        
        _ = listener.listen();
        
        listener.whenConnection(clientConnected);

        await allDevicesConnected.Task;

        Console.WriteLine("All devices connected!");

        // Close the listener

        Console.WriteLine("Shutting down open ports...");

        listener.releaseControl();
        await listener.DisposeAsync();
        
        JSD.when("JSD_HelloFMS", (MessageContext messageContext) => {
            Console.WriteLine("Hi, JSD");
            _ = messageContext.thisConnection.DisposeAsync();
        });
        
        Console.ReadKey();

        Console.WriteLine("Clean up");

        if (JSD != null) { await JSD.DisposeAsync(); }
        if (TB1 != null) { await TB1.DisposeAsync(); }
        if (TB2 != null) { await TB2.DisposeAsync(); }
    }
    private static void clientConnected(NetworkConnection networkConnection) {
        if (networkConnection.tcpClient.Client.RemoteEndPoint is not IPEndPoint remoteEndPoint) {
            Console.Error.WriteLine("Connection has no remote end point! This should be impossible now!");
            Environment.Exit(2);
            return;
        }

        IPAddress ip = remoteEndPoint.Address.MapToIPv4();

        // IP Addresses do not overload == for some reason...
        if (ip.Equals(NetworkConstants.JSD_IP)) {
            Console.WriteLine("JSD Connected!");
            JSD = networkConnection;
        }
        else if (ip.Equals(NetworkConstants.TB1_IP)) {
            Console.WriteLine("TB1 Connected!");
            TB1 = networkConnection;
        }
        else if (ip.Equals(NetworkConstants.TB2_IP)) {
            Console.WriteLine("TB2 Connected!");
            TB2 = networkConnection;
        }
        else {
            Console.Error.WriteLine("Connection is not assigned in clientConnected! This should be impossible now!");
            Environment.Exit(2);
            return;
        }

        // FIXME: Once tablets are done use this:
        // if (JSD != null && TB1 != null && TB2 != null) {
        //     allDevicesConnected.TrySetResult(true);
        // }

        if (JSD != null) {
            allDevicesConnected.TrySetResult(true);
        }
    }

    private static bool handleIncomingConnections(TcpClient tcpClient) {
        if (tcpClient.Client.RemoteEndPoint is not IPEndPoint remoteEndPoint) {
            Console.WriteLine("Rejected incoming connection: No remote end point");
            return false;
        }

        IPAddress ip = remoteEndPoint.Address.MapToIPv4();

        // IP Addresses do not overload == for some reason...
        if (ip.Equals(NetworkConstants.JSD_IP)) {
            return true;
        }
        else if (ip.Equals(NetworkConstants.TB1_IP)) {
            return true;
        }
        else if (ip.Equals(NetworkConstants.TB2_IP)) {
            return true;
        }
        else {
            Console.WriteLine("Rejected incoming connection: Not on whitelist");
            return false;
        }
    }
}