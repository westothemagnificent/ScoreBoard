using CommandLine;
using MissionToMarsCommon;

namespace FMS;

[Verb("match", HelpText = "Used to control matches")]
public partial class MatchCommand {
    // required

    [Option("start", SetName = "mode_start", HelpText = "Starts the match")]
    public bool start { get; set; }

    [Option("stop", SetName = "mode_stop", HelpText = "Stops the match, use of this option is heavily discouraged. Use keybinds for fast response times")]
    public bool _stopBacker { get; set; }

    [Option("end", SetName = "mode_stop", Hidden = true)]
    public bool _endBacker { get; set; }

    public bool stop => _stopBacker || _endBacker;

    // normal

    // running

    public static int run(MatchCommand opts) {
        if (opts.stop) {
            FMSMain.stopMatch();
        }
        else if (opts.start) {
            FMSMain.startMatch();
        }

        return 0;
    }
}