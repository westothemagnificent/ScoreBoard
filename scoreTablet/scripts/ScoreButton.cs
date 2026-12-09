using Godot;
using System;

namespace ScoreingTablet;

public partial class ScoreButton : Button {

    // vars

    [Export] public int scoreModifier = 0;

    // function

    public override void _Ready() {
        Text = "";

        if (scoreModifier >= 0) {
            Text += "+";
        }

        Text += scoreModifier.ToString();
    }

}
