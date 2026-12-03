using System.IO.Pipes;

namespace FMS;

public class FMSCommandInputProcess {

    public static async Task Main() {

        Console.CancelKeyPress += (sender, args) => {
            args.Cancel = true;
        };

        using NamedPipeClientStream pipe = new(
            ".",
            "FMSCommands",
            PipeDirection.Out
        );

        await pipe.ConnectAsync();

        using StreamWriter writer = new StreamWriter(pipe) {
            AutoFlush = true
        };

        while (true) {

            Console.Write("> ");

            string command = Console.ReadLine();

            if (command == null) break;

            await writer.WriteLineAsync(command);
        }

    }
}