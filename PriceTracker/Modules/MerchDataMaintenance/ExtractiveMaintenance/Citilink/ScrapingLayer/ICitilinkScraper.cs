using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.Citilink.CycleExecutionLayer.Models;
using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.Citilink.ScrapingLayer.Models;

namespace PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.Citilink.ScrapingLayer
{
    public interface ICitilinkScraper
    {
        public Task<(string? scrapable, ScrapeState state, int requestsUsed)>
                ScrapeAsync(CitilinkScrapeTarget citilinkScrapeTarget, RequestsQuota quota);
    }
}
