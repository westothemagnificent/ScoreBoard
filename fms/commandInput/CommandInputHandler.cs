using System;
using System.IO.Pipes;
using CommandLine;
using MissionToMarsCommon;

namespace FMS;

public static class CommandInputHandler {

    // vars

    public static Task commandInputTask { get; private set; }

    private static int started;

    private static CancellationTokenSource lifetimeCts = new CancellationTokenSource();
    
    private static System.Diagnostics.Process process;

    static CommandInputHandler() {
        AppDomain.CurrentDomain.ProcessExit += async (object o, EventArgs args) => await stop();
    }

    // api

    public static void start() {
        if (Interlocked.Exchange(ref started, 1) != 0) { return; }

        commandInputTask = handle().IfFaultedThrowToTop();
    }

    public static async Task stop() {
        if (Volatile.Read(ref started) != 1) { return; }

        terminateProcess();
        lifetimeCts.Cancel();

        await commandInputTask.AllowCanceled();

        Interlocked.Exchange(ref started, 0);
    }

    // functions

    private static async Task handle() {
        try {
            while (!lifetimeCts.IsCancellationRequested) {
                NamedPipeServerStream pipe = await startProcess(lifetimeCts.Token);
                await gatherInputs(pipe, lifetimeCts.Token);
            }
        }
        catch (OperationCanceledException) {
            // Expected
        }
    }

    private static async Task<NamedPipeServerStream> startProcess(CancellationToken pToken) {

        Debugger.print("Starting FMSCommandInputProcess...");
        
        terminateProcess();

        string executablePath = Path.Combine(
            AppContext.BaseDirectory,
            "FMSCommandInputProcess",
            "FMSCommandInputProcess.exe"
        );

        System.Diagnostics.Process newProcess = new System.Diagnostics.Process() {
            StartInfo = new System.Diagnostics.ProcessStartInfo {
                FileName = executablePath,
                UseShellExecute = true,
                CreateNoWindow = false,
                WindowStyle = System.Diagnostics.ProcessWindowStyle.Normal
            }
        };

        NamedPipeServerStream pipe = new(
            "FMSCommands",
            PipeDirection.InOut,
            NamedPipeServerStream.MaxAllowedServerInstances,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous
        );

        if (Debugger.fatalIf(newProcess == null, ErrorCodes.ERROR_GENERIC, pMessage:"Unable to start FMSCommandInputProcess")) {
            return null;
        }

        bool started = false;

        try {
            started = newProcess.Start();
        }
        catch (Exception e) {
            Debugger.fatalError($"Unable to start FMSCommandInputProcess {e.Message}", ErrorCodes.ERROR_GENERIC);
        }
        finally {
            process = newProcess;
        }

        if (Debugger.fatalIf(!started, ErrorCodes.ERROR_GENERIC, pMessage:"Unable to start FMSCommandInputProcess")) {
            return null;
        }

        Debugger.print("Waiting for FMSCommandInputProcess...");

        await pipe.WaitForConnectionAsync(pToken);

        return pipe;
    }

    private static async Task gatherInputs(NamedPipeServerStream pipe, CancellationToken pToken) {
        if (Debugger.fatalIf(pipe == null, ErrorCodes.ERROR_GENERIC)) { return; }

        Debugger.print("FMSCommandInputProcess started", pErrorLevel:Debugger.ErrorLevel.GOOD);

        using StreamReader reader = new StreamReader(pipe);

        while (!pToken.IsCancellationRequested) {

            string input = await reader.ReadLineAsync(pToken);

            if (input == null) break;

            handleCommand(input);
        }

        await pipe.DisposeAsync();
        
        Debugger.print("FMSCommandInputProcess stopped", pErrorLevel:Debugger.ErrorLevel.WARNING);
    }

    private static void handleCommand(string input) {
        Debugger.print($"Executing command: '{input}'");
        
        string[] args = input.Split(" ", StringSplitOptions.RemoveEmptyEntries);

        Parser.Default.ParseArguments
        <
            ExitProgramCommand,
            MatchCommand,
            ScoreCommand,
            GetTimeCommand
        >(args).MapResult(
            
            ///////////////////////////////////////////////////////////////////////////////////////////////////

            (ExitProgramCommand cmd) => ExitProgramCommand.run(cmd),
            // These commands must return a task FromResult wraps a normal value to a task
            (MatchCommand cmd) => Task.FromResult(MatchCommand.run(cmd)),
            (ScoreCommand cmd) => Task.FromResult(ScoreCommand.run(cmd)),
            (GetTimeCommand cmd) => Task.FromResult(GetTimeCommand.run(cmd)),
            (IEnumerable<Error> errs) => {
                handleParseError(errs);
                return Task.FromResult(1);
            }

            ///////////////////////////////////////////////////////////////////////////////////////////////////
        );

    }

    private static void handleParseError(IEnumerable<Error> errs) {
        Debugger.printError($"Command parsing failed due to {errs.Count()} error(s) above", pCallerInfoMode:Debugger.CallerInfoMode.NONE);
    }

    private static void terminateProcess() {
        if (process == null) { return; }

        if (!process.HasExited) {
            process.Kill();
            process.WaitForExit();
        }

        process.Dispose();
        process = null;
    }
}