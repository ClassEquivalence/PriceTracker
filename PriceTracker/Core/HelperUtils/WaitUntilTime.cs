namespace PriceTracker.Core.HelperUtils
{
    public static class WaitUntilTime
    {
        public static async Task WaitUntil(DateTime timeToWaitUntil, 
            CancellationToken? cancellationToken = null) 
        {
            if(cancellationToken is not null)
            {
                CancellationToken token = cancellationToken ?? throw new InvalidCastException();
                await Task.Delay(timeToWaitUntil - DateTime.Now, token);
            }
            else
            {
                await Task.Delay(timeToWaitUntil - DateTime.Now);
            }
        }
    }
}
