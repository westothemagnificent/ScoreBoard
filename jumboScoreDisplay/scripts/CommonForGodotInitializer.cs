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

        if (NetworkConstants.STANDALONE_MODE) {
            Debugger.print("Standalone mode!");
            DotNetEnv.Env.TraversePath().Load(path: "debug.env");
        }
        else {
            DotNetEnv.Env.TraversePath().Load(path: "app.env");
        }
    }
}
