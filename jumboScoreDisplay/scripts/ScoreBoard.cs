using Godot;
using MissionToMarsCommon;
using System;
using System.Collections.Generic;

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
    private AnimationPlayer bellAnimation;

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

        bellAnimation = GetNode<Control>("%bell").GetNode<AnimationPlayer>("anim");

        updateTeam1(team1);
        updateTeam2(team2);

        netSetupEvents();
    }

    // api

    
    public TimeSpan getTeamTime(TeamSide pTeam) {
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

    private void setLocalTeamScore(TeamSide pTeam, int pScore) {
        switch (pTeam) {
            case TeamSide.TEAM_1:
                if (IsInstanceValid(team1UI)) { team1UI.score = pScore; }
                break;
            case TeamSide.TEAM_2:
                if (IsInstanceValid(team2UI)) { team2UI.score = pScore; }
                break;
        }
    }
    
    private void startTeamLocalTimer(TeamSide pTeam) {
        switch (pTeam) {
            case TeamSide.TEAM_1:
                if (IsInstanceValid(team1UI)) { team1UI.startTimer(); }
                break;
            case TeamSide.TEAM_2:
                if (IsInstanceValid(team2UI)) { team2UI.startTimer(); }
                break;
        }
    }

    private void stopTeamLocalTimer(TeamSide pTeam) {
        switch (pTeam) {
            case TeamSide.TEAM_1:
                if (IsInstanceValid(team1UI)) { team1UI.stopTimer(); }
                break;
            case TeamSide.TEAM_2:
                if (IsInstanceValid(team2UI)) { team2UI.stopTimer(); }
                break;
        }
    }
    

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
        // NOTE: This UI has to come first other UI stuff goes after starting timers
        updateTeam1(Main.team1Playing);
        updateTeam2(Main.team2Playing);

        netStartTimer(TeamSide.TEAM_1);
        netStartTimer(TeamSide.TEAM_2);

        bellAnimation.Play("bellRing");
    }

    private void matchStopped() {
        stopTeamLocalTimer(TeamSide.TEAM_1);
        stopTeamLocalTimer(TeamSide.TEAM_2);

        bellAnimation.Play("RESET");
    }

    // networking

    private void netSetupEvents() {
        Main.whenMatchStarted(matchStarted);
        Main.whenMatchStopped(matchStopped);

        Main.FMS.whenMessagePublish("score", netUpdateScore);
        Main.FMS.whenGetResponse("syncTime", netSyncTimer);
        Main.FMS.whenMessagePublish("stopTime", netStopTimer);
    }

    private void netUpdateScore(MessageContext context) {
        if (context.message.getPayload<ScoreInfo>() is not ScoreInfo scoreInfo) { return; }

        setLocalTeamScore(scoreInfo.side, scoreInfo.score);
    }

    private void netStartTimer(TeamSide pSide) {
        Message message = Message.createGet("syncTime");

        startTeamLocalTimer(pSide);

        Main.FMS.message(message);
    }


    // FIXME: Sync time is two separate messages one for each side this means on high ping the timers can become out of sync
    // TEAM_2 is always behind slightly no matter the ping since its sync request happens after TEAM_1
    // This is only visuals and the FMS still has the correct times
    // With ping under 100ms it is barely noticeable
    private void netSyncTimer(MessageContext context) {
        if (context.message.getPayload<TimeInfo>() is not TimeInfo timeInfo) { return; }

        netStopTeamOffsetTimer(timeInfo.side, timeInfo.time);
    }

    private void netStopTimer(MessageContext context) {
        if (context.message.getPayload<TimerStartStopInfo>() is not TimerStartStopInfo timerStartStopInfo) { return; }

        stopTeamLocalTimer(timerStartStopInfo.side);
    }
    
    private void netStartTeamOffsetTimer(TeamSide pTeam) {
        switch (pTeam) {
            case TeamSide.TEAM_1:
                if (IsInstanceValid(team1UI)) { team1UI.netStartOffsetTimer(); }
                break;
            case TeamSide.TEAM_2:
                if (IsInstanceValid(team2UI)) { team1UI.netStartOffsetTimer(); }
                break;
        }
    }

    private void netStopTeamOffsetTimer(TeamSide pTeam, TimeSpan pTimeAtSend) {
        switch (pTeam) {
            case TeamSide.TEAM_1:
                if (IsInstanceValid(team1UI)) { team1UI.netStopOffsetTimer(pTimeAtSend); }
                break;
            case TeamSide.TEAM_2:
                if (IsInstanceValid(team2UI)) { team1UI.netStopOffsetTimer(pTimeAtSend); }
                break;
        }
    }
}
