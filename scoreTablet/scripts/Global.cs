using Godot;
using MissionToMarsCommon;
using System;
using System.Net;
using System.Net.Sockets;

namespace ScoreBroad;

public partial class Global : Node {

    // vars
    
    public NetworkConnection FMS {get; private set;}
    
    public bool isTB1 {get; private set;}

    // godot functions

    public override void _Ready() {
        NetworkObjectManager.warmUp();

        const string path = "user://IsTB1.txt";

        if (!FileAccess.FileExists(path)) {
            FileAccess.Open(path, FileAccess.ModeFlags.Write);
        }

        FileAccess file = FileAccess.Open(path, FileAccess.ModeFlags.Read);

        isTB1 = file.GetAsText() == "1";

        Debugger.print($"Starting as: {(isTB1 ? "TB1" : "TB2")}");

        // We block so that there is a valid NetworkConnection always available
        FMS = NetworkConnection.connectTo(NetworkConstants.FMS_IP, NetworkConstants.FMS_PORT, pLocalPort: isTB1 ? NetworkConstants.TB1_PORT : NetworkConstants.TB2_PORT);

        FMS.start();
    }

    public override async void _ExitTree() {
        await FMS.DisposeAsync();
    }

    // functions
}
