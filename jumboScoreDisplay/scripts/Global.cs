using Godot;
using MissionToMarsCommon;
using System;
using System.Net;
using System.Net.Sockets;

namespace ScoreBroad;

public partial class Global : Node {

    // vars
    
    public NetworkConnection FMS {get; private set;}

    // godot functions

    public override async void _Ready() {
        NetworkObjectManager.warmUp();
        
        FMS = await NetworkConnection.connectToAsync(NetworkConstants.FMS_IP, NetworkConstants.FMS_PORT, pLocalPort:NetworkConstants.JCD_PORT);

        FMS.start();

        FMS.message(Message.create(CommandFlags.URGENT, "JSD_HelloFMS"));
    }

    public override void _ExitTree() {
        _ = FMS.DisposeAsync();
    }

    // functions
}
