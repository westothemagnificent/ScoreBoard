using System.Net;
using System.Net.Sockets;
using System.IO.Pipes;
using MissionToMarsCommon;
using System.Threading.Tasks;

namespace FMS;

public class FMSMain {

    public static NetworkConnection JSD {get; private set;}
    public static NetworkConnection TB1 {get; private set;}
    public static NetworkConnection TB2 {get; private set;}

    public static CancellationTokenSource matchCts = new CancellationTokenSource();
    public static bool matchActive => !matchCts.IsCancellationRequested && allDevicesConnected;
    public static bool allDevicesConnected => JSD.connected && TB1.connected && TB2.connected;

    public static Task matchTask;

    // entry point

    public static async Task Main() {
        NetworkObjectManager.warmUp();
        
        CommandInputHandler.start();

        // Stop match since it defaults to on
        matchCts.Cancel();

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

        JSD.whenConnectionLost(
            () => handleConnectionLost(JSD)
        );

        TB1.whenConnectionLost(
            () => handleConnectionLost(TB1)
        );

        TB2.whenConnectionLost(
            () => handleConnectionLost(TB2)
        );

        startDevices();

        //startMatch();
        
        await Task.Delay(Timeout.Infinite);

        await CommandInputHandler.stop();
    }

    // api

    public static void startMatch() {
        if (!allDevicesConnected) {
            Debugger.print("Wait for all devices to connect before starting match", pErrorLevel:Debugger.ErrorLevel.WARNING);
            return;
        }

        Debugger.print("Starting match...");

        // Reset cts
        matchCts.Cancel();
        matchCts.Dispose();
        matchCts = new CancellationTokenSource();

        matchTask = handleMatch(matchCts.Token).IfFaultedThrowToTop();
    }

    public static void stopMatch() {
        Debugger.print("Stopping match...");
        matchCts.Cancel();
    }

    // functions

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

    private static void handleConnectionLost(NetworkConnection pDeviceLost) {
        Debugger.print($"An device connection was lost ({pDeviceLost.ipEndPoint})");
        stopMatch();
    }

    private static async Task handleMatch(CancellationToken pToken) {
        Debugger.print("Match started");

        while (matchActive) {
            Debugger.print("Doing match stuff");
            await Task.Delay(500, pToken);
        }

        Debugger.print("Match stopped");
    }
}