using System.Reflection;
using System.Runtime.CompilerServices;
using System.Collections;

namespace MissionToMarsCommon;

internal static class MissionToMarsCommonInitializer {

    [ModuleInitializer]
    internal static void Initialize() {
        if (NetworkConstants.STANDALONE_MODE) {
            Debugger.print("Standalone mode!");
            DotNetEnv.Env.TraversePath().Load(path: "debug.env");
        }
        else {
            DotNetEnv.Env.TraversePath().Load(path: "app.env");
        }

        foreach (DictionaryEntry entry in Environment.GetEnvironmentVariables()) {
            Console.WriteLine($"{entry.Key} = {entry.Value}");
        }
    }
}
