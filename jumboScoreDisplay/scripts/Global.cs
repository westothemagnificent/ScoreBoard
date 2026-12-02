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

    public override void _Ready() {
        NetworkObjectManager.warmUp();

        FMS = NetworkConnection.connectTo(NetworkConstants.FMS_IP, NetworkConstants.FMS_PORT, NetworkConstants.JCD_PORT);

        FMS.startConnection();

        FMS.message(Message.create(CommandFlags.URGENT, "JSD_HelloFMS"));
    }

    public override void _ExitTree() {
        _ = FMS.DisposeAsync();
    }

    // functions
}
