#if !USE_CUSTOM_INIT

using System.Runtime.CompilerServices;

namespace MissionToMarsCommon;

internal static class MissionToMarsCommonInitializer {
    
    [ModuleInitializer]
    internal static void Initialize() {
        DotNetEnv.Env.TraversePath().Load(path:"app.env");
    }
}

#endif
