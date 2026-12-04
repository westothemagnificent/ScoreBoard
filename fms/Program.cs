using System.Net;
using System.Net.Sockets;
using System.IO.Pipes;
using MissionToMarsCommon;

namespace FMS;

public class FMS {

    public static NetworkConnection JSD {get; private set;}
    public static NetworkConnection TB1 {get; private set;}
    public static NetworkConnection TB2 {get; private set;}

    private static readonly TaskCompletionSource<bool> allDevicesConnected = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public static async Task Main() {
        
        NetworkObjectManager.warmUp();

        NamedPipeServerStream pipe = startCommandInputProcess();
        _ = handleCommands(pipe);

        await connectToDevices();
        
        JSD.when("JSD_HelloFMS", (MessageContext messageContext) => {
            Debugger.print("Hi, JSD");
            _ = messageContext.thisConnection.DisposeAsync();
        });
        
        await Task.Delay(Timeout.Infinite);
    }


    private static async Task connectToDevices() {
        Debugger.print("Waiting for devices to connect...");

        // Clear stale connections
        if (JSD != null) { await JSD.DisposeAsync(); }
        if (TB1 != null) { await TB1.DisposeAsync(); }
        if (TB2 != null) { await TB2.DisposeAsync(); }

        JSD = null;
        TB1 = null;
        TB2 = null;

        using NetworkListener listener = 
            NetworkListener.openPort(NetworkConstants.FMS_PORT, pHandler:handleIncomingConnections, pLocalAddress:NetworkConstants.FMS_IP);
        
        _ = listener.listen();
        
        listener.whenConnection(clientConnected);

        await allDevicesConnected.Task;

        Debugger.print("All devices connected!", pErrorLevel:Debugger.ErrorLevel.GOOD);

        Debugger.print("Shutting down open ports...");

        listener.releaseControl();
        await listener.DisposeAsync();
    }

    private static NamedPipeServerStream startCommandInputProcess() {
        Debugger.print("Starting command input process (FMSCommandInputProcess)...");

        string executablePath = Path.Combine(
            AppContext.BaseDirectory,
            "FMSCommandInputProcess",
            "FMSCommandInputProcess.exe"
        );

        System.Diagnostics.Process process = new System.Diagnostics.Process() {
            StartInfo = new System.Diagnostics.ProcessStartInfo {
                FileName = executablePath,
                UseShellExecute = true,
                CreateNoWindow = false,
                WindowStyle = System.Diagnostics.ProcessWindowStyle.Normal
            }
        };

        if (Debugger.fatalIf(process == null, ErrorCodes.ERROR_GENERIC, pMessage:"Unable to start FMSCommandInputProcess")) {
            return null;
        }

        bool started = false;

        try {
            started = process.Start();
        }
        catch (Exception e) {
            Debugger.fatalError($"Unable to start FMSCommandInputProcess {e.Message}", ErrorCodes.ERROR_GENERIC);
        }

        if (Debugger.fatalIf(!started, ErrorCodes.ERROR_GENERIC, pMessage:"Unable to start FMSCommandInputProcess")) {
            return null;
        }

        using NamedPipeServerStream pipe = new(
            "FMSCommands",
            PipeDirection.In
        );

        Debugger.print("Command input system waiting for FMSCommandInputProcess...");

        pipe.WaitForConnection();

        Debugger.print("Command input system ready", pErrorLevel:Debugger.ErrorLevel.GOOD);

        return pipe;
    }

    private static async Task handleCommands(NamedPipeServerStream pipe) {

        if (Debugger.fatalIf(pipe == null, ErrorCodes.ERROR_GENERIC)) {
            return;
        }

        using StreamReader reader = new StreamReader(pipe);

        while (true) {

            string command = await reader.ReadLineAsync();

            if (command == null) break;

            Debugger.print($"Executing command: {command}");
        }
    }

    private static void clientConnected(NetworkConnection networkConnection) {
        if (networkConnection.tcpClient.Client.RemoteEndPoint is not IPEndPoint remoteEndPoint) {
            Debugger.fatalIfNow("Connection has no remote end point! This should be impossible now!", ErrorCodes.NETWORK_ERROR_GENERIC);
            return;
        }

        IPAddress ip = remoteEndPoint.Address.MapToIPv4();

        // IP Addresses do not overload == for some reason...
        if (ip.Equals(NetworkConstants.JSD_IP)) {
            Debugger.print("JSD Connected!");
            JSD = networkConnection;
        }
        else if (ip.Equals(NetworkConstants.TB1_IP)) {
            Debugger.print("TB1 Connected!");
            TB1 = networkConnection;
        }
        else if (ip.Equals(NetworkConstants.TB2_IP)) {
            Debugger.print("TB2 Connected!");
            TB2 = networkConnection;
        }
        else {
            Debugger.fatalIfNow("Connection is not assigned in clientConnected! This should be impossible now!", ErrorCodes.NETWORK_ERROR_GENERIC);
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
            Debugger.print("Rejected incoming connection: No remote end point", pErrorLevel:Debugger.ErrorLevel.WARNING);
            return false;
        }

        IPAddress ip = remoteEndPoint.Address.MapToIPv4();

        // IP Addresses do not overload == for some reason...
        if (ip.Equals(NetworkConstants.JSD_IP)) {

            if (JSD != null) {
                Debugger.print("Rejected incoming connection: JSD is already connected");
                return false;
            }

            return true;
        }
        else if (ip.Equals(NetworkConstants.TB1_IP)) {

            if (TB1 != null) {
                Debugger.print("Rejected incoming connection: TB1 is already connected");
                return false;
            }

            return true;
        }
        else if (ip.Equals(NetworkConstants.TB2_IP)) {

            if (TB2 != null) {
                Debugger.print("Rejected incoming connection: TB2 is already connected");
                return false;
            }

            return true;
        }
        else {
            Debugger.print("Rejected incoming connection: Not on whitelist", pErrorLevel:Debugger.ErrorLevel.WARNING);
            return false;
        }
    }
}