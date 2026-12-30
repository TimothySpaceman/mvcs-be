namespace Tests.Infrastructure;

public static class Retry
{
    private const int MaxAttempts = 60;

    public static async Task UntilSucceedsAsync(Func<Task> action)
    {
        for (var attempt = 1;; attempt++)
        {
            try
            {
                await action();
                return;
            }
            catch when (attempt < MaxAttempts)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(500));
            }
        }
    }
}
