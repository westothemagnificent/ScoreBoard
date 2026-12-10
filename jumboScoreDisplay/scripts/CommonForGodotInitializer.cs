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

        string envPath = Path.Combine(AppContext.BaseDirectory, "app.env");

        if (File.Exists(envPath)) {
            DotNetEnv.Env.Load(envPath);
        }
        else {
            Console.Error.WriteLine($"[ModuleInitializer] app.env not found at: {envPath}");
        }
    }
}
