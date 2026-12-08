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

        await connectToDevices();

        // NamedPipeServerStream pipe = startCommandInputProcess();
        // _ = handleCommands(pipe);

        //await connectToDevices();
        
        JSD.when("JSD_HelloFMS", (MessageContext messageContext) => {
            Debugger.print("Hi, JSD");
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

        Task<NetworkConnection> JSDTask =
            NetworkConnection.listenForAsync(NetworkConstants.JSD_IP, NetworkConstants.JCD_PORT, pLocalPort:NetworkConstants.FMS_PORT);
        
        // TODO: FIXME: Uncomment when tablet networking is ready
        // Task<NetworkConnection> TB1Task =
        //     NetworkConnection.listenForAsync(NetworkConstants.TB1_IP, NetworkConstants.TB1_PORT, pLocalPort:NetworkConstants.FMS_PORT);
        
        // Task<NetworkConnection> TB2Task =
        //     NetworkConnection.listenForAsync(NetworkConstants.TB2_IP, NetworkConstants.TB2_PORT, pLocalPort:NetworkConstants.FMS_PORT);
        
        JSD = await JSDTask;
        // TODO: FIXME: Uncomment when tablet networking is ready
        // TB1 = await TB1Task;
        // TB2 = await TB2Task;

        JSD.start();
        // TODO: FIXME: Uncomment when tablet networking is ready
        // TB1.start();
        // TB2.start();

        Debugger.print("All devices connected!", pErrorLevel:Debugger.ErrorLevel.GOOD);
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