using System.IO;
using System.Threading;
using Godot;
using MissionToMarsCommon;


namespace ScoreBroad;

public partial class Main : Control {

    // vars
    
    public static bool isTB1 {get; private set;}
    
    public static NetworkConnection FMS {get; private set;}
    public static AllTeams myTeamPlaying = AllTeams.MERCURY;
    public static bool isMatchActive => !matchCts.IsCancellationRequested;

    public static CancellationToken matchToken => matchCts.Token;
    
    private static CancellationTokenSource matchCts = new CancellationTokenSource();

    // godot functions

    public override void _EnterTree() {
        NetworkObjectManager.warmUp();

        string[] args = OS.GetCmdlineArgs();

        if (Debugger.fatalIf(args.Length == 0, ErrorCodes.ERROR_GENERIC)) {
            return;
        }

#if GODOT_ANDROID
        isTB1 = File.Exists("/storage/emulated/0/Android/data/com.missiontomars.scoringtablet/files/isTB1FlagFile.txt");
#else

        bool givenTBArg = false;
        foreach (string arg in args) {
            if (arg == "--TB1") {
                isTB1 = true;

                givenTBArg = true;
                break;
            }
            else if (arg == "--TB2") {
                isTB1 = false;

                givenTBArg = true;
                break;
            }
        }

        if (!givenTBArg) {
            Debugger.fatalIfNow("Argument --TB1 or --TB2 was not given", ErrorCodes.ERROR_GENERIC);
            return;
        }


#endif

        Debugger.print($"Starting as: {(isTB1 ? "TB1" : "TB2")}");

#if DEBUG
        Window window = GetWindow();

        window.Position = new Vector2I(isTB1 ? 0 : 1920/2 ,648);
        window.Size = new Vector2I(1920/2, 407-25);

#endif

        // We block so that there is a valid NetworkConnection always available
        FMS = NetworkConnection.connectTo(
            NetworkConstants.FMS_IP,
            isTB1 ? NetworkConstants.FMS_PORT_TB1 : NetworkConstants.FMS_PORT_TB2,
            pLocalPort: isTB1 ? NetworkConstants.TB1_PORT : NetworkConstants.TB2_PORT
        );
    }

    // Putting this in ready ensures all children are already setup before this is called
    public override void _Ready() {
        // Cancel cts no match yet
        matchCts.Cancel();

        netSetupEvents();

        FMS.start();
    }

    public override async void _ExitTree() {
        await FMS.DisposeAsync();
    }

    // functions

    // networking

    private void netSetupEvents() {
        // network

        FMS.whenConnected(
        (bool pFirstConnection) => {
            if (pFirstConnection) {
                Debugger.print("Hello, FMS");
            }
            else {
                Debugger.print("Welcome back, FMS");
            }
        }
        );

        FMS.whenConnectionLost(() => { matchCts.Cancel(); });

        FMS.whenMessagePublish("matchInfo", (MessageContext context) => netUpdateMatchInfo(context));
    }

    private void netUpdateMatchInfo(MessageContext context) {
        if (context.message.getPayload<MatchInfo>() is not MatchInfo matchInfo) { return; }

        if (matchInfo.isMatchActive && matchCts.IsCancellationRequested) {
            matchCts.Cancel();
            matchCts.Dispose();
            matchCts = new CancellationTokenSource();
        }
        else if (!matchInfo.isMatchActive && !matchCts.IsCancellationRequested) {
            matchCts.Cancel();
        }

        myTeamPlaying = isTB1 ? matchInfo.team1Playing : matchInfo.team2Playing;
    }
}
