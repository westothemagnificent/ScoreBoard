using CommandLine;
using MissionToMarsCommon;

namespace FMS;

[Verb("exit", HelpText = "Used to exit the FMS program")]
public partial class ExitProgramCommand {
    // required

    // normal

    // running

    public static int run(ExitProgramCommand opts) {
        FMSMain.stopMatch();
        Debugger.exit();

        return 0;
    }
}