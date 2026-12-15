using CommandLine;
using MissionToMarsCommon;

namespace FMS;

[Verb("getTime", HelpText = "Used to display the current time for a team")]
public partial class GetTimeCommand {
    // required

    [Option("team", Required = false)]
    public TeamSide? team { get; set; }

    // normal

    // running

    public static int run(GetTimeCommand opts) {
        if (opts.team is not TeamSide team) {
            Debugger.print("You must provide a team side value");
            return 1;
        }

        Debugger.print($"{team} local timer's current time is: {FMSMain.getTeamCurrentTime(team)}");

        return 0;
    }
}