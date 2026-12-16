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

        if (NetworkConstants.STANDALONE_MODE) {
            Debugger.printError("Standalone mode! This should not be on for android builds!");
            DotNetEnv.Env.TraversePath().Load(path: "debug.env");
        }
        else {
            DotNetEnv.Env.TraversePath().Load(path: "app.env");
        }
#else

        if (NetworkConstants.STANDALONE_MODE) {
            Debugger.print("Standalone mode!");
            DotNetEnv.Env.TraversePath().Load(path: "debug.env");
        }
        else {
            DotNetEnv.Env.TraversePath().Load(path: "app.env");
        }

#endif
    }
}
