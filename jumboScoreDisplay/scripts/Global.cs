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

#if DEBUG
        Window window = GetWindow();

        window.Position = new Vector2I(0,25);
        window.Size = new Vector2I(1920, 648);

#endif

        // We block so that there is a valid NetworkConnection always available
        FMS = NetworkConnection.connectTo(NetworkConstants.FMS_IP, NetworkConstants.FMS_PORT_JSD, pLocalPort:NetworkConstants.JSD_PORT);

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

        FMS.start();
    }

    public override async void _ExitTree() {
        await FMS.DisposeAsync();
    }

    // functions
}
