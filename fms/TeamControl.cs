using MissionToMarsCommon;

namespace FMS;

public class TeamControl {

    // vars

    public int score {
        get;

        set => field = settterScore(value);
    }

    public TimeSpan time => timer.Elapsed;

    public string timeString => $"{time.Minutes:D2}:{time.Seconds:D2}";


    private readonly System.Diagnostics.Stopwatch timer = new();
    
    private readonly TeamSide side;

    // networking

    private readonly NetworkConnection display;
    private readonly NetworkConnection tablet;

    public TeamControl(TeamSide pSide, NetworkConnection pDisplay, NetworkConnection pTablet) {
        side = pSide;

        display = pDisplay;
        tablet = pTablet;

        display.whenMessage("syncTime", syncTimerEvent);
        tablet.whenMessage("syncTime", syncTimerEvent);

        tablet.whenMessage("score", tabletSetScore);
    }

    // api

    public void startTimer() {
        timer.Restart();

        Message message = Message.create(
            "startTime",
            MessageFlags.EVENT
        );

        tablet.message(message);
        display.message(message);
        
        Debugger.print($"{side} timer started");
    }

    public void stopTimer() {
        timer.Stop();

        Message message = Message.create(
            "stopTime",
            MessageFlags.EVENT
        );

        tablet.message(message);
        display.message(message);

        Debugger.print($"{side} timer stop");
    }

    // functions

    private int settterScore(int pValue) {
        int newScore = Math.Max(pValue, 0);

        Message messageTablet = Message.create(
            "score",
            MessageFlags.PUBLISH | MessageFlags.RESPONSE,
            new ScoreInfo(newScore)
        );

        Message messageDisplay = Message.create(
            "score",
            MessageFlags.PUBLISH,
            new ScoreInfo(newScore)
        );
        
        tablet.message(messageTablet);
        display.message(messageDisplay);

        Debugger.print($"{side} score updated to {newScore}");

        return newScore;
    }

    private void tabletSetScore(MessageContext context) {
        if (!FMSMain.matchActive) { return; }

        Message message = context.message;

        if ((message.commandFlags & MessageFlags.PUBLISH) == 0 || !message.hasPayload) { return; }

        ScoreInfo? scoreInfoMaybe = message.getPayload<ScoreInfo>();

        if (!scoreInfoMaybe.HasValue) { return; }

        int newScore = scoreInfoMaybe.Value.score;

        if (newScore == score) { return; }

        score = newScore;
    }

    private void syncTimerEvent(MessageContext context) {
        Message message = Message.create(
            "syncTime",
            MessageFlags.PUBLISH | MessageFlags.EVENT | MessageFlags.RESPONSE,
            new TimeInfo(time)
        );

        context.thisConnection.message(message);

        Debugger.print($"{side} timer sync requested");
    }
}