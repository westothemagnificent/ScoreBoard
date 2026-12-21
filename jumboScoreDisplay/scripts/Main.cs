using Godot;
using MissionToMarsCommon;
using MissionToMarsCommonGodot;
using System.Threading;

namespace ScoreBroad;

public partial class Main : Control {

    // vars
    
    public static NetworkConnection FMS {get; private set;}

    public static FieldNotificationViewer fieldNotificationViewer {get; private set;}
    private static FieldNotification FMSNotConnectedNotificationTempRef;

    public static AllTeams team1Playing {get; private set;}
    public static AllTeams team2Playing {get; private set;}

    public static bool isMatchActive => !matchActiveCts.IsCancellationRequested;
    public static CancellationToken matchToken => matchActiveCts.Token;
    
    private static CancellationTokenSource matchActiveCts = new CancellationTokenSource();

    private static event MatchStartedEvent matchStartedEvent;
    private static event MatchStoppedEvent matchStoppedEvent;


    // godot functions

    public override void _EnterTree() {
        NetworkObjectManager.warmUp();

        fieldNotificationViewer = GetNode<FieldNotificationViewer>("fieldNotifications");

#if DEBUG
        Window window = GetWindow();

        window.Position = new Vector2I(0,25);
        window.Size = new Vector2I(1920, 648);

#endif

        FMS = NetworkConnection.connectTo(
            NetworkConstants.FMS_IP,
            NetworkConstants.FMS_PORT_JSD,
            pLocalPort:NetworkConstants.JSD_PORT
        );

        FMSNotConnectedNotificationTempRef =
            fieldNotificationViewer.pushNotification(FieldNotifications.FMSNotConnected);
    }

    public override void _Ready() {
        // No match yet
        matchActiveCts.Cancel();
        
        netSetupEvents();
        
        FMS.start();
    }

    public override async void _ExitTree() {
        await FMS.DisposeAsync();
    }

    // api
    
    public static void startMatch(AllTeams pTeam1Playing, AllTeams pTeam2Playing) {
        if (isMatchActive) {
            Debugger.print("Match is already active", pErrorLevel:Debugger.ErrorLevel.WARNING);
            return;
        }

        Debugger.print("Starting match...");

        matchActiveCts.Cancel();
        matchActiveCts.Dispose();
        matchActiveCts = new CancellationTokenSource();

        team1Playing = pTeam1Playing;
        team2Playing = pTeam2Playing;

        matchStartedEvent?.Invoke();
        
        Debugger.print($"Match started: {team1Playing} VS {team2Playing}");
    }

    public static void stopMatch(bool wasInterrupted) {
        if (!isMatchActive) {
            Debugger.print("Match is not active", pErrorLevel:Debugger.ErrorLevel.WARNING);
            return;
        }

        Debugger.print("Stopping match...");

        if (wasInterrupted) {
            Debugger.print("Match was interrupted!", pErrorLevel:Debugger.ErrorLevel.WARNING);
        }

        matchActiveCts.Cancel();

        matchStoppedEvent?.Invoke();

        if (wasInterrupted) {
            fieldNotificationViewer.pushNotification(FieldNotifications.matchInterruptedAndStopped);
        }
        else {
            // FIXME: Add small delay before showing this so that the people can still see end of match visuals
            fieldNotificationViewer.pushNotification(FieldNotifications.matchOver);
        }
        
        Debugger.print("Match stopped");
    }

    public static void whenMatchStarted(MatchStartedEvent startedEvent) {
        matchStartedEvent += startedEvent;
    }

    public static void whenMatchStopped(MatchStoppedEvent stoppedEvent) {
        matchStoppedEvent += stoppedEvent;
    }

    public static void removeWhenMatchStarted(MatchStartedEvent startedEvent) {
        matchStartedEvent -= startedEvent;
    }

    public static void removeWhenMatchStopped(MatchStoppedEvent stoppedEvent) {
        matchStoppedEvent -= stoppedEvent;
    }

    // functions

    private void netSetupEvents() {
        FMS.whenConnected(
        (bool pFirstConnection) => {
            if (pFirstConnection) {
                Debugger.print("Hello, FMS");
                fieldNotificationViewer.cancelNotification(FMSNotConnectedNotificationTempRef);
                FMSNotConnectedNotificationTempRef = null;
            }
            else {
                Debugger.print("Welcome back, FMS");
            }
        }
        );

        FMS.whenConnectionLost(
            () => {
                stopMatch(wasInterrupted:true);
                fieldNotificationViewer.pushNotification(FieldNotifications.FMSConnectionLostMatchInterrupted);
            }
        );

        FMS.whenMessagePublish("matchInfo", netUpdateMatchInfo);
    }

    
    private static void netUpdateMatchInfo(MessageContext context) {
        if (context.message.getPayload<MatchInfo>() is not MatchInfo matchInfo) { return; }

        if (matchInfo.isMatchActive) {
            startMatch(matchInfo.team1Playing, matchInfo.team2Playing);
        }
        else {
            stopMatch(wasInterrupted:matchInfo.wasMatchInterrupted);
        }
    }
}


public delegate void MatchStartedEvent();
public delegate void MatchStoppedEvent();