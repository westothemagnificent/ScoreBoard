using CommandLine;
using MissionToMarsCommon;

namespace FMS;

[Verb("score", HelpText = "Used to control / override score operations from tablets")]
public partial class ScoreCommand {
    // required

    
    [Value(0, Required = true, MetaName = "action")]
    public string action { get; set; }




    // normal
    
    [Option("team", Required = false)]
    public TeamSide? team { get; set; }
    
    [Value(1, Required = false, MetaName = "value")]
    public int? value { get; set; }

    // running

    public static int run(ScoreCommand opts) {
        if (opts.team is not TeamSide team) {
            Debugger.print("You must provide a team side value");
            return 1;
        }

        switch (opts.action) {
            case "set":
                if (opts.value is not int value) {
                    Debugger.print("You must provide a value to set the score to");
                    return 1;
                }

                FMSMain._setTeamScoreOverride(team, value);
                
                break;
            
            case "get":
                Debugger.print($"Current score for {team} is {FMSMain.getTeamScore(team)}");
                break;

            default:
                Debugger.print("Invalid action", pErrorLevel:Debugger.ErrorLevel.WARNING);
                return 1;
        }

        return 0;
    }
}