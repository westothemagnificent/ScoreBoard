using Godot;
using MissionToMarsCommon;


namespace ScoreBroad;

public partial class Global : Node {

    // vars
    
    public NetworkConnection FMS {get; private set;}
    
    public bool isTB1 {get; private set;}

    // godot functions

    public override void _Ready() {
        NetworkObjectManager.warmUp();

        string[] args = OS.GetCmdlineArgs();

        if (Debugger.fatalIf(args.Length == 0, ErrorCodes.ERROR_GENERIC)) {
            return;
        }

#if TOOLS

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

#else

        const string path = "user://isTB1.txt";

        if (!FileAccess.FileExists(path)) {
            FileAccess.Open(path, FileAccess.ModeFlags.Write).Dispose();
        }

        using FileAccess file = FileAccess.Open(path, FileAccess.ModeFlags.Read);

        isTB1 = file.GetAsText() == "1";

#endif

        Debugger.print($"Starting as: {(isTB1 ? "TB1" : "TB2")}");

        // We block so that there is a valid NetworkConnection always available
        FMS = NetworkConnection.connectTo(
            NetworkConstants.FMS_IP,
            isTB1 ? NetworkConstants.FMS_PORT_TB1 : NetworkConstants.FMS_PORT_TB2,
            pLocalPort: isTB1 ? NetworkConstants.TB1_PORT : NetworkConstants.TB2_PORT
        );

        FMS.whenConnected(
            (bool pFirstConnection) => {
                Debugger.print("Sending message");
                FMS.message(Message.create("HelloFMS"));
            }
        );

        FMS.start();
    }

    public override async void _ExitTree() {
        await FMS.DisposeAsync();
    }

    // functions
}
