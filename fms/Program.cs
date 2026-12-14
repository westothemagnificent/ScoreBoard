using MissionToMarsCommon;

namespace FMS;

public class FMSMain {

    // vars

    public static NetworkConnection JSD {get; private set;}
    public static NetworkConnection TB1 {get; private set;}
    public static NetworkConnection TB2 {get; private set;}
    
    public static bool allDevicesConnected => JSD.connected && TB1.connected && TB2.connected;

    public static CancellationToken matchToken => matchCts.Token;
    public static bool matchActive => !matchCts.IsCancellationRequested;

    public static AllTeams team1Playing {
        get;

        private set {
            field = settterTeam1Playing(value);
        }
    }

    public static AllTeams team2Playing {
        get;

        private set {
            field = settterTeam2Playing(value);
        }
    }

    public static TeamControl team1;
    public static TeamControl team2;

    //public static Task matchTask;
    
    private static CancellationTokenSource matchCts = new CancellationTokenSource();

    // entry point

    public static async Task Main() {
        Debugger.printFancyBanner("FMS startup");
        Debugger.print("", Debugger.ErrorLevel.NONE);
        //Debugger.setVerbosity(Debugger.Verbosity.ALL, pQuiet:true);

        NetworkObjectManager.warmUp();
        
        CommandInputHandler.start();

        // Stop match since it defaults to on
        matchCts.Cancel();

        connectToDevices();

        
        JSD.whenConnected((bool pFirstConnection) => {
            if (pFirstConnection ) {
                Debugger.print("Hello, JSD");
            }
            else {
                Debugger.print("Welcome back, JSD");
            }
        });

        TB1.whenConnected((bool pFirstConnection) => {
            if (pFirstConnection ) {
                Debugger.print("Hello, TB1");
            }
            else {
                Debugger.print("Welcome back, TB1");
            }
        });

        TB2.whenConnected((bool pFirstConnection) => {
            if (pFirstConnection ) {
                Debugger.print("Hello, TB2");
            }
            else {
                Debugger.print("Welcome back, TB2");
            }
        });

        JSD.whenConnectionLost(() => handleConnectionLost(JSD));

        TB1.whenConnectionLost(() => handleConnectionLost(TB1));

        TB2.whenConnectionLost(() => handleConnectionLost(TB2));

        team1 = new TeamControl(TeamSide.TEAM_1, JSD, TB1);
        team2 = new TeamControl(TeamSide.TEAM_2, JSD, TB2);

        startDevices();
        
        await Task.Delay(Timeout.Infinite);

        await CommandInputHandler.stop();
    }

    // api

    public static void startMatch(AllTeams pTeam1Playing, AllTeams pTeam2Playing) {
        if (matchActive) { return; }

        if (!allDevicesConnected) {
            Debugger.print("Wait for all devices to connect before starting match", pErrorLevel:Debugger.ErrorLevel.WARNING);
            return;
        }

        team1Playing = pTeam1Playing;
        team2Playing = pTeam2Playing;

        Debugger.print("Starting match...");
        Debugger.print($"Team 1: {pTeam1Playing}");
        Debugger.print($"Team 2: {pTeam2Playing}");

        // Reset cts
        matchCts.Cancel();
        matchCts.Dispose();
        matchCts = new CancellationTokenSource();

        //matchTask = handleMatch(matchCts.Token).IfFaultedThrowToTop();

        Message matchInfoMessage = Message.createPublish(
            "matchInfo",
            new MatchInfo(pTeam1Playing, pTeam2Playing, true)
        );

        TB1.message(matchInfoMessage);
        TB2.message(matchInfoMessage);
        JSD.message(matchInfoMessage);

        team1.startTimer();
        team2.startTimer();

        Debugger.printFancyBanner($"Match started: {team1Playing} VS {team2Playing}");
    }

    public static void stopMatch() {
        if (!matchActive) { return; }

        Debugger.print("Stopping match...");
        matchCts.Cancel();

        Message matchInfoMessage = Message.createPublish(
            "matchInfo",
            new MatchInfo(team1Playing, team2Playing, false)
        );

        TB1.message(matchInfoMessage);
        TB2.message(matchInfoMessage);
        JSD.message(matchInfoMessage);

        team1.stopTimer();
        team2.stopTimer();

        Debugger.printBanner("Match stopped");
    }
    
    
    public static void setTeamPlaying(TeamSide pSide, AllTeams pTeamPlaying) {
        switch (pSide) {
            case TeamSide.TEAM_1:
                team1Playing = pTeamPlaying;
                break;
            case TeamSide.TEAM_2:
                team2Playing = pTeamPlaying;
                break;
        }
    }

    public static AllTeams getTeamPlaying(TeamSide pSide) {
        switch (pSide) {
            case TeamSide.TEAM_1:
                return team1Playing;
            case TeamSide.TEAM_2:
                return team2Playing;
        }

        return AllTeams.MERCURY;
    }

    public static void setTeamScore(TeamSide pSide, int pScore) {
        switch (pSide) {
            case TeamSide.TEAM_1:
                team1.score = pScore;
                break;
            case TeamSide.TEAM_2:
                team2.score = pScore;
                break;
        }
    }

    public static int getTeamScore(TeamSide pSide) {
        switch (pSide) {
            case TeamSide.TEAM_1:
                return team1.score;
            case TeamSide.TEAM_2:
                return team2.score;
        }

        return 0;
    }
    
    // functions

    // setters

    private static AllTeams settterTeam1Playing(AllTeams pValue) {
        return pValue;
    }

    private static AllTeams settterTeam2Playing(AllTeams pValue) {
        return pValue;
    }

    // private static async Task handleMatch(CancellationToken pToken) {
    //     Debugger.print("Match task started");

    //     while (matchActive) {
    //         await Task.Delay(500, pToken);
    //     }

    //     Debugger.print("Match task stopped");
    // }

    // networking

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

}