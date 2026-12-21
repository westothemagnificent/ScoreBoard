using System.Threading.Tasks;
using MissionToMarsCommon;
using Nito.AsyncEx;

namespace FMS;

public class FMSMain {

    // vars

    public static NetworkConnection JSD {get; private set;}
    public static NetworkConnection TB1 {get; private set;}
    public static NetworkConnection TB2 {get; private set;}
    
    public static bool areAllDevicesConnected => JSD.isConnected && TB1.isConnected && TB2.isConnected;

    public static CancellationToken matchToken => matchCts.Token;
    public static bool isMatchActive => !matchCts.IsCancellationRequested;

    public static AllTeams team1Playing { get; private set; }
    public static AllTeams team2Playing { get; private set; }

    public static TeamControl _team1 => team1;
    public static TeamControl _team2 => team1;

    //public static Task matchTask;
    
    private static TeamControl team1;
    private static TeamControl team2;
    private static CancellationTokenSource matchCts = new CancellationTokenSource();

    // entry point

    static void Main(string[] args) => AsyncContext.Run(() => AsyncMain(args));

    public static async Task AsyncMain(string[] args) {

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

        team1.whenTabletDisabled(tabletDisabledEvent);
        team2.whenTabletDisabled(tabletDisabledEvent);

        startDevices();
        
        await Task.Delay(Timeout.Infinite);

        // Just in case ;)
        await _shutdown();
    }

    // api

    public static void startMatch(AllTeams pTeam1Playing, AllTeams pTeam2Playing) {
        if (isMatchActive) {
            Debugger.print("There is already a ongoing match", pErrorLevel:Debugger.ErrorLevel.WARNING);
            return;
        }

        if (!areAllDevicesConnected) {
            Debugger.print("Wait for all devices to connect before starting match", pErrorLevel:Debugger.ErrorLevel.WARNING);
            return;
        }

        team1Playing = pTeam1Playing;
        team2Playing = pTeam2Playing;

        Debugger.print("Starting match...");
        Debugger.print($"Team 1: {pTeam1Playing}");
        Debugger.print($"Team 2: {pTeam2Playing}");

        team1.setOverrideScore(0);
        team2.setOverrideScore(0);

        // Reset cts
        matchCts.Cancel();
        matchCts.Dispose();
        matchCts = new CancellationTokenSource();

        //matchTask = handleMatch(matchCts.Token).IfFaultedThrowToTop();

        Message matchInfoMessage = Message.createPublish(
            "matchInfo",
            new MatchInfo(pTeam1Playing, pTeam2Playing, true, wasMatchInterrupted:false)
        );

        TB1.message(matchInfoMessage);
        TB2.message(matchInfoMessage);
        JSD.message(matchInfoMessage);

        team1.matchStarted();
        team2.matchStarted();

        Debugger.printFancyBanner($"Match started: {team1Playing} VS {team2Playing}");
    }

    public static void stopMatch(bool wasInterrupted) {
        if (!isMatchActive) {
            Debugger.print("No match to stop", pErrorLevel:Debugger.ErrorLevel.WARNING);
            return;
        }

        Debugger.print("Stopping match...");
        matchCts.Cancel();

        if (wasInterrupted) {
            Debugger.print("Match was interrupted!", pErrorLevel:Debugger.ErrorLevel.WARNING);
        }

        Message matchInfoMessage = Message.createPublish(
            "matchInfo",
            new MatchInfo(team1Playing, team2Playing, false, wasMatchInterrupted:wasInterrupted)
        );

        TB1.message(matchInfoMessage);
        TB2.message(matchInfoMessage);
        JSD.message(matchInfoMessage);

        team1.stopTimer();
        team2.stopTimer();

        Debugger.printFancyBanner("Match stopped");
    }
    
    
    public static void _setTeamPlaying(TeamSide pSide, AllTeams pTeamPlaying) {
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

    public static void _setTeamScoreOverride(TeamSide pSide, int pScore) {
        switch (pSide) {
            case TeamSide.TEAM_1:
                team1.setOverrideScore(pScore);
                break;
            case TeamSide.TEAM_2:
                team2.setOverrideScore(pScore);
                break;
        }
    }

    public static int getTeamScore(TeamSide pSide) {
        switch (pSide) {
            case TeamSide.TEAM_1:
                return team1.getScore();
            case TeamSide.TEAM_2:
                return team2.getScore();
        }

        return 0;
    }

    public static void _startTeamTimer(TeamSide pSide) {
        switch (pSide) {
            case TeamSide.TEAM_1:
                team1.matchStarted();
                break;
            case TeamSide.TEAM_2:
                team2.matchStarted();
                break;
        }
    }

    public static void _stopTeamTimer(TeamSide pSide) {
        switch (pSide) {
            case TeamSide.TEAM_1:
                team1.stopTimer();
                break;
            case TeamSide.TEAM_2:
                team2.stopTimer();
                break;
        }
    }
    
    public static TimeSpan getTeamCurrentTime(TeamSide pSide) {
        switch (pSide) {
            case TeamSide.TEAM_1:
                return team1.time;
            case TeamSide.TEAM_2:
                return team2.time;
        }

        return TimeSpan.Zero;
    }

    // functions

    private static void tabletDisabledEvent() {
        if (!isMatchActive) { return; }

        if (team1.isTabletDisabled && team2.isTabletDisabled) {
            Debugger.print("Match stopped normally by both tablet operators!", pErrorLevel:Debugger.ErrorLevel.GOOD);
            stopMatch(wasInterrupted:false);
        }
    }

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
        stopMatch(wasInterrupted:true);
    }

    // SHUTS DOWN ENTRE PROGRAM SAFELY ONLY USED BY EXIT PROGRAM COMMAND AND THIS CLASS
    public static async Task _shutdown() {
        Debugger.printFancyBanner("FMS Shutdown");

        stopMatch(wasInterrupted:true);

        await CommandInputHandler.stop();

        Debugger.print("Shutting down connections...");

        await JSD.DisposeAsync();
        await TB1.DisposeAsync();
        await TB2.DisposeAsync();

        Debugger.print("Shut down complete", pErrorLevel:Debugger.ErrorLevel.GOOD);

        Debugger.exit();
    }
}