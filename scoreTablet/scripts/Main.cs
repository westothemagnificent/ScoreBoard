using Godot;
using MissionToMarsCommon;
using ScoreingTablet;
using System;

public partial class Main : Control {

    // exports

    [Export] public int score { get; private set; }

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

    // godot functions

    public override void _Ready() {
        scoreLabel = GetNode<Label>("%score");
        timeLabel = GetNode<Label>("%time");

        foreach (BaseButton button in scoreButtonGroup.GetButtons()) {
            button.Pressed += () => scoreButtonPressed(button);
        }

        timer.Start();
    }

    public override void _Process(double delta) {
        scoreLabel.Text = $"Score: {score}";
        timeLabel.Text = $"Time: {timerElapsedTimeString}";
    }

    
    // functions

    public void scoreButtonPressed(BaseButton pBaseButton) {
        if (pBaseButton is ScoreButton scoreButton) {
            score += scoreButton.scoreModifier;
        }
    }
}
