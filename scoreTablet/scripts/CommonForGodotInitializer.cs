using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Godot;
using MissionToMarsCommon;

namespace ScoreBroad;

internal static class CommonForGodotInitializer {

    [ModuleInitializer]
    internal static void Initialize() {
        Debugger.outputLineFunction = GD.Print;
        Debugger.errorOutputLineFunction = GD.PushError;
        Debugger.quitFunction = (ushort errorCode) => (Engine.GetMainLoop() as SceneTree)?.Quit(errorCode);

#if GODOT_ANDROID
        string envPath = "/storage/emulated/0/Android/data/com.missiontomars.scoringtablet/files/";

        #if STANDALONE
                DotNetEnv.Env.TraversePath().Load(path: envPath+"debug.env");
        #else
                DotNetEnv.Env.TraversePath().Load(path: envPath+"app.env");
        #endif
#else

#if STANDALONE
        DotNetEnv.Env.TraversePath().Load(path: "debug.env");
#else
        DotNetEnv.Env.TraversePath().Load(path: "app.env");
#endif

#endif
    }
}
