namespace PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.Citilink.CycleExecutionLayer.Models
{
    public class RequestsQuota
    {
        public int RequestsRemainingCount;
        public RequestsQuota(int allowedRequestsCount)
        {
            RequestsRemainingCount = allowedRequestsCount;
        }
    }
}
