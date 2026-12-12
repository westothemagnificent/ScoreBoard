using System.IO.Pipes;

namespace FMS;

public class FMSCommandInputProcess {

    public static async Task Main() {
        using NamedPipeClientStream pipe = new(
            ".",
            "FMSCommands",
            PipeDirection.InOut,
            PipeOptions.Asynchronous
        );

        await pipe.ConnectAsync();

        using StreamWriter writer = new StreamWriter(pipe) {
            AutoFlush = true
        };

        // Because the server never sends data, this task blocks until the server disconnects
        Task disconnectTask = pipe.ReadAsync(new byte[1], 0, 1);
        
        try {
            while (true) {

                Console.Write("> ");

                Task<string> inputTask = Task.Run(Console.ReadLine);

                Task completedTask = await Task.WhenAny(inputTask, disconnectTask);

                if (completedTask == disconnectTask) {
                    Console.WriteLine("\nPipe disconnected.");
                    break;
                }

                string command = await inputTask;
                
                if (command == null) break;

                await writer.WriteLineAsync(command);
            }
        }
        catch (IOException) {
            return;
        }
    }
}