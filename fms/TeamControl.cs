using System.Threading.Tasks;
using MissionToMarsCommon;

namespace FMS;

public class TeamControl {

    // vars

    public TimeSpan time => timer.Elapsed;

    public string timeString => $"{time.Minutes:D2}:{time.Seconds:D2}";

    public bool isTabletDisabled = false;


    private int score = 0;

    private readonly System.Diagnostics.Stopwatch timer = new();
    
    private readonly TeamSide side;

    private event TabletDisabledEvent tabletDisabledEvent;

    // networking

    private readonly NetworkConnection display;
    private readonly NetworkConnection tablet;

    public TeamControl(TeamSide pSide, NetworkConnection pDisplay, NetworkConnection pTablet) {
        side = pSide;

        display = pDisplay;
        tablet = pTablet;

        netSetupEvents();
    }

    // api

    public void setOverrideScore(int pValue) {
        if (FMSMain.isMatchActive) {
            Debugger.print("You can not override a score while a match is ongoing", pErrorLevel:Debugger.ErrorLevel.WARNING);
            return;
        }
        
        score = Math.Max(pValue, 0);

        netSendScoreToDisplay();
        netSendScoreTabletOverride();

        Debugger.print($"{side} score updated to {score} by FMS override");
    }

    public int getScore() {
        return score;
    }

    public void startTimer() {
        startLocalTimer();
        netStartTimer();
    }

    public void stopTimer() {
        stopLocalTimer();
        netStopTimer();
    }

    // events

    public void whenTabletDisabled(TabletDisabledEvent disabledEvent) {
        tabletDisabledEvent += disabledEvent;
    }

    public void removeWhenTabletDisabled(TabletDisabledEvent disabledEvent) {
        tabletDisabledEvent -= disabledEvent;
    }

    // functions

    private void startLocalTimer() => timer.Restart();
    private void stopLocalTimer() => timer.Stop();

    // networking

    private void netSetupEvents() {
        display.whenMessageGet("syncTime", netSyncTimerResponder);
        tablet.whenMessageGet("syncTime", netSyncTimerResponder);
        
        tablet.whenMessagePublish("stopTime", netTabletTimerStopped);

        tablet.whenMessagePublish("score", netUpdateLocalScore);
        tablet.whenMessagePublish("pendingScore", netPendingScoreWarn);
    }

    private void netSendScoreToDisplay() {
        Message messageDisplay = Message.createPublish(
            "score",
            new ScoreInfo(score, side)
        );
        
        display.message(messageDisplay);
    }

    private void netSendScoreTabletOverride() {
        Message messageTablet = Message.createPublish(
            "scoreReplace",
            new ScoreInfo(score, side)
        );

        tablet.message(messageTablet);
    }

    private void netUpdateLocalScore(MessageContext context) {
        if (!FMSMain.isMatchActive) { return; }

        if (context.message.getPayload<ScoreInfo>() is not ScoreInfo scoreInfo) { return; }

        if (scoreInfo.score == score) { return; }

        score = scoreInfo.score;

        netSendScoreToDisplay();
        
        Debugger.print($"{side} updated score to {score}");
    }

    // After the match warns FMS that this tablet has a pending score.
    // That was not sent by the tablet operator before the match ended
    private void netPendingScoreWarn(MessageContext context) {
        if (FMSMain.isMatchActive) { return; }

        if (context.message.getPayload<ScoreInfo>() is not ScoreInfo scoreInfo) { return; }

        int pendingScoreDifference = scoreInfo.score;

        if (pendingScoreDifference == 0) { return; }

        Debugger.print(
            $@"{side} had a pending score difference of {pendingScoreDifference}.
            Which would change the total score to {score + pendingScoreDifference}.
            Ask the tablet operator what the intended operation was.",
            pErrorLevel:Debugger.ErrorLevel.WARNING
        );
    }

    private void netStartTimer() {
        Message message = Message.createPublish(
            "startTime",
            new TimerStartStopInfo(side)
        );

        tablet.message(message);
        display.message(message);
        
        Debugger.print($"{side} timer started");
    }

    private void netTabletTimerStopped(MessageContext context) {

        stopLocalTimer();

        Message message = Message.createPublish(
            "stopTime",
            new TimerStartStopInfo(side)
        );

        display.message(message);

        Debugger.print($"{side} timer was stopped by tablet operator. Local time is: {time}.");

        // Tablet only stop timer doubles has a tablet disabled signal
        isTabletDisabled = true;
        tabletDisabledEvent?.Invoke();
    }

    private void netStopTimer() {

        Message message = Message.createPublish(
            "stopTime",
            new TimerStartStopInfo(side)
        );

        tablet.message(message);
        display.message(message);

        Debugger.print($"{side} timer stopped. Local time is: {time}.");
    }

    private void netSyncTimerResponder(MessageContext context) {
        Message message = Message.createResponse(
            context.message,
            new TimeInfo(time, side)
        );

        context.thisConnection.message(message);

        Debugger.print($"FMS responded to timer sync request for {side}. Local time is: {time}.");
    }
}

public delegate void TabletDisabledEvent();