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

    public TimeSpan time => timer.Elapsed;
    public string timeString => $"{time.Minutes:D2}:{time.Seconds:D2}";

    private readonly System.Diagnostics.Stopwatch timer = new System.Diagnostics.Stopwatch();

    // nodes
    
    private HBoxContainer content;

    private Label teamNameLabel;
    private Label scoreLabel;
    private Label timerLabel;

    
    // godot functions
    
    public override void _Ready() {
        content = GetNode<HBoxContainer>("%content");

        teamNameLabel = GetNode<Label>("%teamName");
        scoreLabel = GetNode<Label>("%score");
        timerLabel = GetNode<Label>("%timerDisplay");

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
        timer.Restart();
    }

    public void stopTimer() {
        timer.Stop();
    }
}
