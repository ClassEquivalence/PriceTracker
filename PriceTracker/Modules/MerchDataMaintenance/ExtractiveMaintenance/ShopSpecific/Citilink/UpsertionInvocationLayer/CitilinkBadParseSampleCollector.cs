using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.ShopSpecific.Citilink.ScrapingLayer.Models;
using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.ShopSpecific.Citilink.UpsertionInvocationLayer.Models;
using System.Text.Json;

namespace PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.ShopSpecific.Citilink.UpsertionInvocationLayer
{
    public class CitilinkBadParseSampleCollector
    {
        const string sampleDirPath = "samples";
        private readonly ILogger? _logger;
        public CitilinkBadParseSampleCollector(ILogger<CitilinkBadParseSampleCollector> logger)
        {
            _logger = logger;
        }

        // потом ес че подогнать сигнатуру под реальность...
        public async Task CollectParsableAsync(string responseContent,
            CitilinkScrapeEpisodeDescriptor scrapeEpisodeDescriptor)
        {
            DateTime currentTime = DateTime.UtcNow;
            string currentDateTime = $"D{currentTime.Day}{currentTime.Month}{currentTime.Year}" +
                $"_T{currentTime.Hour}{currentTime.Minute}{currentTime.Second}";

            string descriptorDataFullName = $@"{sampleDirPath}\Descriptor_{currentDateTime}.log";
            string contentDataFullName = $@"{sampleDirPath}\Content_{currentDateTime}.log";

            File.WriteAllText(descriptorDataFullName, scrapeEpisodeDescriptor.ToString());
            File.WriteAllText(contentDataFullName, responseContent);
            _logger?.LogInformation($"Response sample got stored.");
        }
    }
}
