#if !USE_CUSTOM_INIT

using System.Reflection;
using System.Runtime.CompilerServices;

namespace MissionToMarsCommon;

internal static class MissionToMarsCommonInitializer {

    [ModuleInitializer]
    internal static void Initialize() {
#if DEBUG
        Debugger.print("Starting in standalone mode...");
        DotNetEnv.Env.TraversePath().Load(path: "debug.env");
#else
        DotNetEnv.Env.TraversePath().Load(path: "app.env");
#endif
    }
}

#endif
