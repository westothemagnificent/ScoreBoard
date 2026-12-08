using System;
using System.Runtime.ExceptionServices;

namespace MissionToMarsCommon;

public static class TaskExtensions {
    public static Task IfFaultedThrowToTop(this Task task) {
        return task.ContinueWith(t => {
            // Flatten removes outer AggregateException wrappers
            Exception exception = t.Exception?.Flatten().InnerException ?? t.Exception;

            Debugger.fatalError(exception, ErrorCodes.ERROR_GENERIC);
        },
        CancellationToken.None,
        TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
        TaskScheduler.Default);
    }

    // Tasks for some reason THROW when they have been canceled and are awaited
    // This has got to be the dumbest thing ever conceived
    public static async Task AllowCanceled(this Task task) {
        try {
            await task.ConfigureAwait(false);
        }
        catch (OperationCanceledException) {
            // Expected
        }
    }
}