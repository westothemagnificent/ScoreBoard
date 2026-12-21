using CommandLine;
using MissionToMarsCommon;

namespace FMS;

[Verb("exit", HelpText = "Used to exit the FMS program")]
public partial class ExitProgramCommand {
    // required

    // normal

    // running

    public static async Task<int> run(ExitProgramCommand opts) {
        await FMSMain._shutdown();
        
        return 0;
    }
}