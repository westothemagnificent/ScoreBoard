using Godot;
using MissionToMarsCommon;
using System;

namespace ScoreBroad;

public partial class Team : PanelContainer {

    // exports


    // controls wether main content is display on the right or left
    [Export] public bool useLeft;

    [Export] public int score;

    [Export] public string timerElapsedTimeExportedString {
        get => timeString;

        set {}
    }

    [Export] public string name = "NAME";

    // vars

    public TimeSpan time => timer.Elapsed + netTimerOffset;
    public TimeSpan netTimerOffset = TimeSpan.Zero;
    public string timeString => $"{time.Minutes:D2}:{time.Seconds:D2}";

    // NOTE: Do not use timer.Elapsed as it does not include an offset for the network use timerElapsedTime instead
    private readonly System.Diagnostics.Stopwatch timer = new System.Diagnostics.Stopwatch();

    // nodes
    
    private HBoxContainer content;

    private Label teamNameLabel;
    private Label scoreLabel;
    private Label timerLabel;

    private AnimationPlayer timerAnimations;

    
    // godot functions
    
    public override void _Ready() {
        content = GetNode<HBoxContainer>("%content");

        teamNameLabel = GetNode<Label>("%teamName");
        scoreLabel = GetNode<Label>("%score");
        timerLabel = GetNode<Label>("%timerDisplay");

        timerAnimations = GetNode<Control>("%timerWrapper").GetNode<AnimationPlayer>("timerIcon/anim");

        teamNameLabel.Text = name;

        if (useLeft) {
            content.LayoutDirection = LayoutDirectionEnum.Rtl;
        }
        else {
            content.LayoutDirection = LayoutDirectionEnum.Ltr;
        }
    }

    public override void _Process(double delta) {
        timerLabel.Text = timeString;
        scoreLabel.Text = score.ToString();
    }

    // api

    public void startTimer() {
        bool wasRunning = timer.IsRunning;
        timer.Restart();
        if (!wasRunning) { timerAnimations.Play("timerStart"); }
    }

    public void stopTimer() {
        bool wasRunning = timer.IsRunning;
        timer.Stop();
        if (wasRunning) { timerAnimations.Play("timerStop"); }
    }

    // HACK: This is a UI class that supports some networking operations
    // With public api for offsetting timer
    // networking

    private System.Diagnostics.Stopwatch _netSyncTimer = new();

    public void netStartOffsetTimer() {
        netTimerOffset = TimeSpan.Zero;
        _netSyncTimer.Restart();
    }

    public void netStopOffsetTimer(TimeSpan pTimeAtSent) {
        _netSyncTimer.Stop();
        TimeSpan delay = _netSyncTimer.Elapsed;
        netTimerOffset = pTimeAtSent + delay / 2 - timer.Elapsed;
    }
}
