using System.Net;
using System.Net.Sockets;
using System.IO.Pipes;
using MissionToMarsCommon;

namespace FMS;

public class FMS {

    public static NetworkConnection JSD {get; private set;}
    public static NetworkConnection TB1 {get; private set;}
    public static NetworkConnection TB2 {get; private set;}

    // private static readonly TaskCompletionSource<bool> allDevicesConnected = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public static async Task Main() {
        NetworkObjectManager.warmUp();
        
        // NamedPipeServerStream pipe = startCommandInputProcess();
        // _ = handleCommands(pipe);

        //await connectToDevices();

        connectToDevices();

        
        JSD.when("HelloFMS", (MessageContext pMessageContext) => {
            Debugger.print("Hello, JSD");
        });

        TB1.when("HelloFMS", (MessageContext pMessageContext) => {
            Debugger.print("Hello, TB1");
        });

        TB2.when("HelloFMS", (MessageContext pMessageContext) => {
            Debugger.print("Hello, TB2");
        });

        startDevices();
        
        await Task.Delay(Timeout.Infinite);
    }


    private static async void connectToDevices() {
        Debugger.print("Waiting for devices to connect...");

        // Clear stale connections
        if (JSD != null) { await JSD.DisposeAsync(); }
        if (TB1 != null) { await TB1.DisposeAsync(); }
        if (TB2 != null) { await TB2.DisposeAsync(); }

        JSD = null;
        TB1 = null;
        TB2 = null;

        JSD = NetworkConnection.listenFor(NetworkConstants.JSD_IP, NetworkConstants.JSD_PORT, pLocalPort: NetworkConstants.FMS_PORT_JSD);
        TB1 = NetworkConnection.listenFor(NetworkConstants.TB1_IP, NetworkConstants.TB1_PORT, pLocalPort: NetworkConstants.FMS_PORT_TB1);
        TB2 = NetworkConnection.listenFor(NetworkConstants.TB2_IP, NetworkConstants.TB2_PORT, pLocalPort: NetworkConstants.FMS_PORT_TB2);
    }

    private static void startDevices() {
        JSD?.start();
        TB1?.start();
        TB2?.start();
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
}