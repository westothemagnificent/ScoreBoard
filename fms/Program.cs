// See https://aka.ms/new-console-template for more information
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using MissionToMarsCommon;


public class FMS {

    public static NetworkConnection JSD {get; private set;}
    public static NetworkConnection TB1 {get; private set;}
    public static NetworkConnection TB2 {get; private set;}

    public static async Task Main() {
        NetworkListener listener = NetworkListener.openPort(NetworkConstants.FMS_PORT, pHandler:handleIncomingConnections);

        listener.listen();

        listener.whenConnection(clientConnected);
        
        Console.Read();

        JSD.when("JSD_HelloFMS", (MessageContext messageContext) => {
            Console.WriteLine("Hi, JSD");
            _ = messageContext.thisConnection.DisposeAsync();
        });

        Console.Read();

        Console.WriteLine("Clean up");

        await listener.DisposeAsync();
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
            JSD = networkConnection;
        }
        else if (ip.Equals(NetworkConstants.TB1_IP)) {
            TB1 = networkConnection;
        }
        else if (ip.Equals(NetworkConstants.TB2_IP)) {
            TB2 = networkConnection;
        }
        else {
            Console.Error.WriteLine("Connection is not assigned in clientConnected! This should be impossible now!");
            Environment.Exit(2);
            return;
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