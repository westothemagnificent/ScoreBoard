using Godot;
using MissionToMarsCommon;
using System;

namespace ScoreBroad;

public partial class ScoreBoard : Panel {


    // vars

    [Export] private AllTeams team1 {
        get;

        set {
            updateTeam1(value);

            field = value;
        }
    }

    [Export] private AllTeams team2 {
        get;

        set {
            updateTeam2(value);

            field = value;
        }
    }
    

    // nodes

    private HBoxContainer teamsBanner;

    private Team team1UI;

    private Team team2UI;

    private PackedScene teamMercuryScene;
    private PackedScene teamVenusScene;
    private PackedScene teamJupiterScene;
    private PackedScene teamSaturnScene;

    // godot functions

    public override void _Ready() {

        teamMercuryScene = ResourceLoader.Load<PackedScene>("res://scenes/team_mercury.tscn");
        teamVenusScene = ResourceLoader.Load<PackedScene>("res://scenes/team_venus.tscn");
        teamJupiterScene = ResourceLoader.Load<PackedScene>("res://scenes/team_jupiter.tscn");
        teamSaturnScene = ResourceLoader.Load<PackedScene>("res://scenes/team_saturn.tscn");

        teamsBanner = GetNode<HBoxContainer>("%teamsBanner");

        updateTeam1(team1);
        updateTeam2(team2);

        netSetupEvents();
    }

    // api

    public void _startTeamTimer(TeamSide pTeam) {
        switch (pTeam) {
            case TeamSide.TEAM_1:
                if (IsInstanceValid(team1UI)) { team1UI.startTimer(); }
                break;
            case TeamSide.TEAM_2:
                if (IsInstanceValid(team2UI)) { team2UI.startTimer(); }
                break;
        }
    }

    
    public TimeSpan getTeamTimer(TeamSide pTeam) {
        switch (pTeam) {
            case TeamSide.TEAM_1:
                if (IsInstanceValid(team1UI)) { return team1UI.time; }
                break;
            case TeamSide.TEAM_2:
                if (IsInstanceValid(team2UI)) { return team2UI.time; }
                break;
        }

        return TimeSpan.Zero;
    }

    public void _stopTeamTimer(TeamSide pTeam) {
        switch (pTeam) {
            case TeamSide.TEAM_1:
                if (IsInstanceValid(team1UI)) { team1UI.stopTimer(); }
                break;
            case TeamSide.TEAM_2:
                if (IsInstanceValid(team2UI)) { team2UI.stopTimer(); }
                break;
        }
    }

    public void _setDisplayedTeamScore(TeamSide pTeam, int pScore) {
        switch (pTeam) {
            case TeamSide.TEAM_1:
                if (IsInstanceValid(team1UI)) { team1UI.score = pScore; }
                break;
            case TeamSide.TEAM_2:
                if (IsInstanceValid(team2UI)) { team2UI.score = pScore; }
                break;
        }
    }

    public int getDisplayedTeamScore(TeamSide pTeam) {
        switch (pTeam) {
            case TeamSide.TEAM_1:
                if (IsInstanceValid(team1UI)) { return team1UI.score; }
                break;
            case TeamSide.TEAM_2:
                if (IsInstanceValid(team2UI)) { return team2UI.score; }
                break;
        }

        return 0;
    }

    // functions

    private void updateTeam1(AllTeams pTeam) {
        if (!IsInsideTree()) { return; }

        Team team = createTeamUI(pTeam);

        if (IsInstanceValid(team1UI)) {
            team1UI.Free();
        }

        team.useLeft = false;

        team1UI = team;
        
        teamsBanner.AddChild(team);
        teamsBanner.MoveChild(team, 0);
    }

    private void updateTeam2(AllTeams pTeam) {
        if (!IsInsideTree()) { return; }

        Team team = createTeamUI(pTeam);

        if (IsInstanceValid(team2UI)) {
            team2UI.Free();
        }
        team.useLeft = true;

        team2UI = team;
        
        teamsBanner.AddChild(team);
        teamsBanner.MoveChild(team, 2);
    }

    private Team createTeamUI(AllTeams pTeam) {
        PackedScene scene = null;

        switch (pTeam) {
            case AllTeams.MERCURY:
                scene = teamMercuryScene;
                break;
    
            case AllTeams.VENUS:
                scene = teamVenusScene;
                break;
    
            case AllTeams.JUPITER:
                scene = teamJupiterScene;
                break;
    
            case AllTeams.SATURN:
                scene = teamSaturnScene;
                break;
        }

        if (scene == null) {
            Debugger.printError($"No team scene loaded for {pTeam.ToString()}");
            return null;
        }

        Team teamUI = scene.Instantiate<Team>();

        return teamUI;
    }

    private void matchStarted() {
        updateTeam1(Main.team1Playing);
        updateTeam2(Main.team2Playing);
    }

    private void matchStopped() {
        _stopTeamTimer(TeamSide.TEAM_1);
        _stopTeamTimer(TeamSide.TEAM_2);
    }

    // networking

    private void netSetupEvents() {
        Main.whenMatchStarted(matchStarted);
        Main.whenMatchStopped(matchStopped);

        Main.FMS.whenMessagePublish("score", netUpdateScore);
        Main.FMS.whenMessagePublish("startTime", netTimerStart);
        Main.FMS.whenMessagePublish("stopTime", netTimerStop);
    }

    private void netTimerStart(MessageContext context) {
        if (context.message.getPayload<TimerStartStopInfo>() is not TimerStartStopInfo timerStartStopInfo) { return; }

        _startTeamTimer(timerStartStopInfo.side);
    }

    private void netTimerStop(MessageContext context) {
        if (context.message.getPayload<TimerStartStopInfo>() is not TimerStartStopInfo timerStartStopInfo) { return; }

        _stopTeamTimer(timerStartStopInfo.side);
    }

    private void netUpdateScore(MessageContext context) {
        if (context.message.getPayload<ScoreInfo>() is not ScoreInfo scoreInfo) { return; }

        _setDisplayedTeamScore(scoreInfo.side, scoreInfo.score);
    }
}
