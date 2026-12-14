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

        display.whenMessageGet("syncTime", syncTimerResponder);
        tablet.whenMessageGet("syncTime", syncTimerResponder);

        tablet.whenMessageGetAndPublish("score", tabletSetScore);
    }

    // api

    public void startTimer() {
        timer.Restart();

        Message message = Message.create(
            "startTime",
            MessageFlags.NONE
        );

        tablet.message(message);
        display.message(message);
        
        Debugger.print($"{side} timer started");
    }

    public void stopTimer() {
        timer.Stop();

        Message message = Message.create(
            "stopTime",
            MessageFlags.NONE
        );

        tablet.message(message);
        display.message(message);

        Debugger.print($"{side} timer stop");
    }

    // functions

    private int settterScore(int pValue) {
        int newScore = Math.Max(pValue, 0);

        Message messageTablet = Message.createGetAndPublishResponse(
            "score",
            new ScoreInfo(newScore)
        );

        Message messageDisplay = Message.createPublish(
            "score",
            new ScoreInfo(newScore)
        );
        
        tablet.message(messageTablet);
        display.message(messageDisplay);

        Debugger.print($"{side} score updated to {newScore}");

        return newScore;
    }

    private void tabletSetScore(MessageContext context) {
        if (!FMSMain.matchActive) { return; }

        if (context.message.getPayload<ScoreInfo>() is not ScoreInfo scoreInfo) { return; }

        if (scoreInfo.score == score) { return; }

        score = scoreInfo.score;
    }

    private void syncTimerResponder(MessageContext context) {
        Message message = Message.createResponse(
            context.message,
            new TimeInfo(time)
        );

        context.thisConnection.message(message);

        Debugger.print($"{side} responded to timer sync request");
    }
}