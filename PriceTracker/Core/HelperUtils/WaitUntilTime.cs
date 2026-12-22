namespace PriceTracker.Core.HelperUtils
{
    public static class WaitUntilTime
    {
        public static async Task WaitUntil(DateTime timeToWaitUntil,
            CancellationToken? cancellationToken = null)
        {
            var nowTime = DateTime.UtcNow;
            timeToWaitUntil = timeToWaitUntil.ToUniversalTime();
            if (cancellationToken is not null)
            {
                CancellationToken token = cancellationToken ?? throw new InvalidCastException();
                if (timeToWaitUntil > nowTime)
                {
                    try
                    {
                        await Task.Delay(timeToWaitUntil - nowTime, token);
                    }
                    catch (TaskCanceledException)
                    {
                        return;
                    }
                }
            }
            else
            {
                if (timeToWaitUntil > nowTime)
                    await Task.Delay(timeToWaitUntil - nowTime);
            }
        }
    }
}
