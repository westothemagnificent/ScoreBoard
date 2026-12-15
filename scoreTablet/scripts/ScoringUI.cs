using Godot;
using MissionToMarsCommon;
using ScoreBroad;
using ScoreingTablet;
using System;
using System.Collections.Generic;

public partial class ScoringUI : Control {

    // exports

    [Export] public int score {
        get;

        set => field = Math.Max(value, 0);
    }

    [Export] public string timerElapsedTimeExportedString {
        get => timerElapsedTimeString;

        set {}
    }

    [Export] public ButtonGroup scoreButtonGroup;

    // vars

    public TimeSpan timerElapsedTime => timer.Elapsed + netOffset;
    public string timerElapsedTimeString => $"{timerElapsedTime.Minutes:D2}:{timerElapsedTime.Seconds:D2}";


    // NOTE: Do not use timer.Elapsed as it does not include an offset for the network use timerElapsedTime instead
    private System.Diagnostics.Stopwatch timer = new();
    private TimeSpan netOffset = TimeSpan.Zero;

    // nodes

    private Label scoreLabel;
    private Label timeLabel;
    private Label tabletIdLabel;
    private Label myTeamPlayingLabel;

    private List<ScoreButton> scoreButtons = new List<ScoreButton>();

    // godot functions

    public override void _Ready() {
        scoreLabel = GetNode<Label>("%score");
        timeLabel = GetNode<Label>("%time");
        tabletIdLabel = GetNode<Label>("%tabletId");
        myTeamPlayingLabel = GetNode<Label>("%teamPlaying");

        // UI
        foreach (ScoreButton button in scoreButtonGroup.GetButtons()) {
            scoreButtons.Add(button);
            button.Pressed += () => scoreButtonPressed(button);
            
            // Disable until match
            button.Disabled = true;
        }

        tabletIdLabel.Text = Main.isTB1 ? "TB1" : "TB2";
        
        netSetupEvents();
    }

    public override void _Process(double delta) {
        scoreLabel.Text = $"Score: {score}";
        timeLabel.Text = $"Time: {timerElapsedTimeString}";

        foreach (ScoreButton button in scoreButtons) {
            button.Disabled = !Main.isMatchActive;
        }

        myTeamPlayingLabel.Text = Main.myTeamPlaying.ToString();
    }

    // functions

    private void scoreButtonPressed(ScoreButton button) {
        score += button.scoreModifier;
        netSendScore();
    }
    
    private void startLocalTimer() {
        timer.Restart();

        Debugger.print("Timer started");
    }

    private void stopLocalTimer() {
        timer.Stop();

        Debugger.print("Timer stopped");
    }

    // networking

    private void netSetupEvents() {
        Main.FMS.whenConnectionRestored(() => netSendScore());

        Main.FMS.whenMessagePublish("scoreReplace", (MessageContext context) => netScoreOverride(context));

        Main.FMS.whenMessage("startTime", MessageFlags.NONE, (MessageContext context) => netStartLocalTimer(context));
        Main.FMS.whenMessage("stopTime",  MessageFlags.NONE, (MessageContext context) => netStopLocalTimer(context));
        Main.FMS.whenGetResponse("syncTime", (MessageContext context) => netSyncLocalTimer(context));
    }

    private void netSendScore() {
        if (!Main.isMatchActive) { return; }

        Message message = Message.createPublish(
            "score",
            new ScoreInfo(score)
        );

        Main.FMS.message(message);
    }

    private void netScoreOverride(MessageContext context) {
        // FMS Score overrides happen when there is no match running
        if (Main.isMatchActive) { return; }

        if (context.message.getPayload<ScoreInfo>() is not ScoreInfo scoreInfo) { return; }

        score = scoreInfo.score;
    }

    private System.Diagnostics.Stopwatch _netSyncTimer = new();

    private void netStartLocalTimer(MessageContext context) {
        if (!Main.isMatchActive) { return; }

        startLocalTimer();

        Message message = Message.createGet("syncTime");

        netOffset = TimeSpan.Zero;
        _netSyncTimer.Restart();
        context.thisConnection.message(message);
    }

    private void netSyncLocalTimer(MessageContext context) {
        if (!Main.isMatchActive || !timer.IsRunning) { return; }

        if (context.message.getPayload<TimeInfo>() is not TimeInfo timeInfo) { return; }

        // stop as soon as possible
        _netSyncTimer.Stop();

        TimeSpan delay = _netSyncTimer.Elapsed;

        netOffset = timeInfo.time + delay / 2 - timer.Elapsed;

        Debugger.print($"Synced time. Local time: {timerElapsedTime}.");
    }

    private void netStopLocalTimer(MessageContext context) {
        stopLocalTimer();
    }
}
