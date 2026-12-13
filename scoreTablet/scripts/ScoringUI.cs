using Godot;
using MissionToMarsCommon;
using ScoreBroad;
using ScoreingTablet;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class ScoringUI : Control {

    // exports

    [Export] public int score {
        get;

        set {
            int newScore = Math.Max(value, 0);

            if (newScore == score) { return; }

            field = newScore;
            
            updateFMSScore();
        }
    }

    [Export] public string timerElapsedTimeExportedString {
        get => timerElapsedTimeString;

        set {}
    }

    [Export] public ButtonGroup scoreButtonGroup;

    // vars

    private System.Diagnostics.Stopwatch timer = new System.Diagnostics.Stopwatch();

    private TimeSpan timerElapsedTime => timer.Elapsed;
    private string timerElapsedTimeString => $"{timerElapsedTime.Minutes:D2}:{timerElapsedTime.Seconds:D2}";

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

        setupEvents();

        // rest of init

        tabletIdLabel.Text = Main.isTB1 ? "TB1" : "TB2";
    }

    public override void _Process(double delta) {
        scoreLabel.Text = $"Score: {score}";
        timeLabel.Text = $"Time: {timerElapsedTimeString}";

        foreach (ScoreButton button in scoreButtons) {
            button.Disabled = !Main.matchActive;
        }

        myTeamPlayingLabel.Text = Main.myTeamPlaying.ToString();
    }

    // functions

    private void setupEvents() {
        // network

        Main.FMS.whenConnectionRestored(() => updateFMSScore());

        // Main.FMS.whenMessage("startTime", (MessageContext context) => startTimer());
        // Main.FMS.whenMessage("stopTime", (MessageContext context) => stopTimer());

        // UI
        foreach (ScoreButton button in scoreButtonGroup.GetButtons()) {
            scoreButtons.Add(button);
            button.Pressed += () => scoreButtonPressed(button);
            
            // Disable until match
            button.Disabled = true;
        }
    }

    private void scoreButtonPressed(ScoreButton button) {
        score += button.scoreModifier;
    }
    
    private void startTimer() {
        timer.Restart();
    }

    private void stopTimer() {
        timer.Stop();
    }

    // fms messaging

    public int setScore(int value) {
        int newScore = Math.Max(value, 0);

        if (newScore == score) { return score; }

        updateFMSScore();

        return newScore;
    }

    public void updateFMSScore() {
        Message message = Message.create(
            "score",
            MessageFlags.PUBLISH,
            new ScoreInfo(score)
        );

        Main.FMS.message(message);
    }
}
