namespace PriceTracker.Core.HelperUtils
{
    public static class WaitUntilTime
    {
        public static async Task WaitUntil(DateTime timeToWaitUntil, 
            CancellationToken? cancellationToken = null) 
        {
            var nowTime = DateTime.UtcNow;
            timeToWaitUntil = timeToWaitUntil.ToUniversalTime();
            if(cancellationToken is not null)
            {
                CancellationToken token = cancellationToken ?? throw new InvalidCastException();
                if(timeToWaitUntil > nowTime)
                    await Task.Delay(timeToWaitUntil - nowTime, token);
            }
            else
            {
                if(timeToWaitUntil > nowTime)
                    await Task.Delay(timeToWaitUntil - nowTime);
            }
        }
    }
}
