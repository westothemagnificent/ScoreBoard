using System.Threading;
using Godot;
using MissionToMarsCommon;


namespace ScoreBroad;

public partial class Main : Control {

    // vars
    
    public static bool isTB1 {get; private set;}
    
    public static NetworkConnection FMS {get; private set;}
    public static AllTeams myTeamPlaying = AllTeams.MERCURY;
    public static bool matchActive => !matchCts.IsCancellationRequested;

    public static CancellationToken matchToken => matchCts.Token;
    
    private static CancellationTokenSource matchCts = new CancellationTokenSource();

    // godot functions

    public override void _EnterTree() {
        NetworkObjectManager.warmUp();

        string[] args = OS.GetCmdlineArgs();

        if (Debugger.fatalIf(args.Length == 0, ErrorCodes.ERROR_GENERIC)) {
            return;
        }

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

        setupEvents();
        FMS.start();
    }

    private void setupEvents() {
        // network

        FMS.whenConnected(
        (bool pFirstConnection) => {
            Debugger.print("Sending message");
            FMS.message(Message.create("HelloFMS"));
        }
        );

        FMS.whenConnectionLost(
        () => {
            matchCts.Cancel();
        }
        );

        FMS.whenMessage("matchInfo",
        (MessageContext context) => {
            if ((context.message.commandFlags & MessageFlags.PUBLISH) == 0 || !context.message.hasPayload) { return; }

            MatchInfo? newMatchInfo = context.message.getPayload<MatchInfo>();

            if (!newMatchInfo.HasValue) { return; }

            MatchInfo matchInfo = newMatchInfo.Value;

            if (matchInfo.matchActive && matchCts.IsCancellationRequested) {
                matchCts.Cancel();
                matchCts.Dispose();
                matchCts = new CancellationTokenSource();
            }
            else if (!matchInfo.matchActive && !matchCts.IsCancellationRequested) {
                matchCts.Cancel();
            }

            myTeamPlaying = isTB1 ? matchInfo.team1Playing : matchInfo.team2Playing;
        }
        );
    }

    public override async void _ExitTree() {
        await FMS.DisposeAsync();
    }

    // functions
}
