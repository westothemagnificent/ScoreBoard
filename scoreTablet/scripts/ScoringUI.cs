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

        private set => field = Math.Max(value, 0);
    }

    [Export] public int pendingScoreDifference;

    [Export] public string timerElapsedTimeExportedString {
        get => timerElapsedTimeString;

        set {}
    }

    [Export] public ButtonGroup scoreButtonGroup;

    [Export] public ButtonGroup commandButtonGroup;

    // vars

    public TimeSpan timerElapsedTime => timer.Elapsed + netTimerOffset;
    public string timerElapsedTimeString => $"{timerElapsedTime.Minutes:D2}:{timerElapsedTime.Seconds:D2}";


    // NOTE: Do not use timer.Elapsed as it does not include an offset for the network use timerElapsedTime instead
    private System.Diagnostics.Stopwatch timer = new();
    private TimeSpan netTimerOffset = TimeSpan.Zero;

    // nodes

    private Label scoreLabel;
    private Label pendingScoreDifferenceLabel;
    private Label timeLabel;
    private Label tabletIdLabel;
    private Label myTeamPlayingLabel;

    private Button stopTimerButton;
    private Button deadBotButton;
    private Button returnTripButton;

    private Button sendButton;

    private List<BaseButton> allButtons = new List<BaseButton>();

    // godot functions

    public override void _Ready() {
        scoreLabel = GetNode<Label>("%score");
        pendingScoreDifferenceLabel = GetNode<Label>("%pendingScoreDifference");
        timeLabel = GetNode<Label>("%time");
        tabletIdLabel = GetNode<Label>("%tabletId");
        myTeamPlayingLabel = GetNode<Label>("%teamPlaying");

        stopTimerButton = GetNode<Button>("%stopTimer");
        deadBotButton = GetNode<Button>("%deadBot");
        returnTripButton = GetNode<Button>("%return");

        sendButton = GetNode<Button>("%send");

        // UI
        foreach (ScoreButton button in scoreButtonGroup.GetButtons()) {
            allButtons.Add(button);
            button.Pressed += () => scoreButtonPressed(button);
            
            // Disable until match
            button.Disabled = true;
        }

        foreach (BaseButton button in commandButtonGroup.GetButtons()) {
            allButtons.Add(button);
            
            // Disable until match
            button.Disabled = true;
        }

        stopTimerButton.Pressed += stopTimerButtonPressed;
        
        sendButton.Pressed += sendButtonPressed;

        tabletIdLabel.Text = Main.isTB1 ? "TB1" : "TB2";
        
        netSetupEvents();
    }

    public override void _Process(double delta) {
        scoreLabel.Text = $"Score: {score}";
        timeLabel.Text = $"Time: {timerElapsedTimeString}";

        if (pendingScoreDifference != 0) {
            if (pendingScoreDifference > 0) {
                pendingScoreDifferenceLabel.Text = $"+{pendingScoreDifference}";
                pendingScoreDifferenceLabel.ThemeTypeVariation = "PendingScorePlus";
            }
            else {
                pendingScoreDifferenceLabel.Text = $"{pendingScoreDifference}";
                pendingScoreDifferenceLabel.ThemeTypeVariation = "PendingScoreMinus";
            }
        }
        else {
            pendingScoreDifferenceLabel.Text = "";
        }

        foreach (BaseButton button in allButtons) {
            button.Disabled = !Main.isTabletActive;
        }

        myTeamPlayingLabel.Text = Main.myTeamPlaying.ToString();
    }

    // functions

    private void scoreButtonPressed(ScoreButton button) {
        pendingScoreDifference += button.scoreModifier;
    }

    private void stopTimerButtonPressed() {
        stopLocalTimer();
        stopTimer();
        Main.stopTablet();
    }

    private void sendButtonPressed() {
        score += pendingScoreDifference;
        pendingScoreDifference = 0;

        netSendScore();
    }

    private void tabletStarted() {
        pendingScoreDifference = 0;
    }

    private void tabletStopped() {
        stopLocalTimer();
        netSendPendingScoreWarn();
    }
    
    private void startLocalTimer() {
        timer.Restart();

        Debugger.print("Timer started");
    }

    private void stopLocalTimer() {
        timer.Stop();

        Debugger.print("Timer stopped");
    }

    private void stopTimer() {
        stopLocalTimer();
        netStopFMSTimer();
    }

    // networking

    private void netSetupEvents() {
        // FIXME: Assert that FMS is sending info to the correct tablet right now tablets do not care about side info 

        Main.whenTabletStarted(tabletStarted);
        Main.whenTabletStopped(tabletStopped);
        
        Main.FMS.whenConnectionRestored(netSendScore);

        Main.FMS.whenMessagePublish("scoreReplace", netScoreOverride);

        Main.FMS.whenMessagePublish("startTime", netStartLocalTimer);
        Main.FMS.whenGetResponse("syncTime", netSyncLocalTimer);
    }

    private void netSendScore() {
        if (!Main.isTabletActive) { return; }

        Message message = Message.createPublish(
            "score",
            new ScoreInfo(score, Main.mySide)
        );

        Main.FMS.message(message);
    }

    // After the match warns FMS that this tablet has a pending score.
    // That was not sent by the tablet operator before the match ended
    private void netSendPendingScoreWarn() {
        if (Main.isTabletActive) { return; }

        if (pendingScoreDifference == 0) { return; }

        Message message = Message.createPublish(
            "pendingScore",
            new ScoreInfo(pendingScoreDifference, Main.mySide)
        );

        Main.FMS.message(message);
    }

    private void netScoreOverride(MessageContext context) {
        // FMS Score overrides happen when there is no match running
        if (Main.isTabletActive) { return; }

        if (context.message.getPayload<ScoreInfo>() is not ScoreInfo scoreInfo) { return; }

        score = scoreInfo.score;
    }

    private System.Diagnostics.Stopwatch _netSyncTimer = new();

    private void netStartLocalTimer(MessageContext context) {
        if (!Main.isTabletActive) { return; }

        startLocalTimer();

        Message message = Message.createGet("syncTime");

        netTimerOffset = TimeSpan.Zero;
        _netSyncTimer.Restart();
        context.thisConnection.message(message);
    }

    private void netSyncLocalTimer(MessageContext context) {
        if (!Main.isTabletActive || !timer.IsRunning) { return; }

        if (context.message.getPayload<TimeInfo>() is not TimeInfo timeInfo) { return; }

        // stop as soon as possible
        _netSyncTimer.Stop();

        TimeSpan delay = _netSyncTimer.Elapsed;

        netTimerOffset = timeInfo.time + delay / 2 - timer.Elapsed;

        Debugger.print($"Synced time. Local time: {timerElapsedTime}.");
    }

    private void netStopFMSTimer() {
        Message message = Message.createPublish(
            "stopTime",
            new TimerStartStopInfo(Main.mySide)
        );

        Main.FMS.message(message);
    }
}
