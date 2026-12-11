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
    internal static void Initialize()
    {
        Debugger.outputLineFunction = GD.Print;
        Debugger.errorOutputLineFunction = GD.PushError;
        Debugger.quitFunction = (ushort errorCode) => (Engine.GetMainLoop() as SceneTree)?.Quit(errorCode);

#if GODOT_ANDROID
        string envPath = "/sdcard/Android/data/com.example.scoretablet/files/app.env";

        if (File.Exists(envPath)) {
            DotNetEnv.Env.Load(envPath);
        }
        else {
            Console.Error.WriteLine($"[ModuleInitializer] app.env not found at: {envPath}");
        }
#else

#if DEBUG
        DotNetEnv.Env.TraversePath().Load(path: "debug.env");
#else
        DotNetEnv.Env.TraversePath().Load(path: "app.env");
#endif

#endif
    }
}
