using PriceTracker.Modules.MerchDataMaintenance.Adapters.Repository;
using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.ShopSpecific.Citilink.DataSynchronizationLayer.Inner;
using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.ShopSpecific.Citilink.ParsingLayer;
using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.ShopSpecific.Citilink.ScrapingLayer;
using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.ShopSpecific.Citilink.ScrapingLayer.Models;
using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.ShopSpecific.Citilink.UpsertionInvocationLayer.Models;

namespace PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.ShopSpecific.Citilink.UpsertionInvocationLayer
{
    public enum NodeProcessingStatus
    {
        Processed, RequestsQuotaExhausted, UnexpectedResponse, CancellationRequested
    }

    public class CitilinkNodeProcessor
    {
        private readonly ILogger? _logger;
        private readonly ICitilinkScraper _scraper;
        private readonly IInnerCitilinkParser _parser;
        private readonly CitilinkInnerDataAugmenter _dataAugmenter;
        private readonly ICitilinkCatalogTreeRepositoryAdapter _treeRepository;
        private readonly CitilinkBadParseSampleCollector _badSampleCollector;

        public CitilinkNodeProcessor(ICitilinkScraper scraper,
            IInnerCitilinkParser parser, CitilinkInnerDataAugmenter dataAugmenter,
            ICitilinkCatalogTreeRepositoryAdapter catalogTreeRepository,
            CitilinkBadParseSampleCollector badSampleCollector,
            ILogger<CitilinkNodeProcessor>? logger)
        {
            _scraper = scraper;
            _parser = parser;
            _dataAugmenter = dataAugmenter;
            _treeRepository = catalogTreeRepository;
            _badSampleCollector = badSampleCollector;

            _logger = logger;
        }
        

        public async Task<NodeProcessingStatus>
            ProcessNodeAsync(CitilinkNode unprocessedNode, RequestsQuota quota, CancellationToken cancellationToken)
        {
            _logger?.LogTrace($"Starting processing node {unprocessedNode.DefaultLocation.Url}");

            var unprocessedLocations = unprocessedNode.LocationsList.
                Where(l => !l.IsProcessed).ToList();
            while (unprocessedLocations.Count > 0)
            {
                var locationsProcessingResult = await ProcessLocationsToNodeAsync
                    (unprocessedNode, unprocessedNode.LocationsList.ToList(), quota,
                    cancellationToken);
                switch (locationsProcessingResult)
                {
                    case LocationsProcessingStatus.Processed:
                        break;

                    case LocationsProcessingStatus.RequestsQuotaExhausted:
                        _logger?.LogInformation($"Node {unprocessedNode.DefaultLocation.Url}" +
                            $" processing stopped: Requests quota's been exhausted.");
                        return NodeProcessingStatus.RequestsQuotaExhausted;
                        break;

                    case LocationsProcessingStatus.UnexpectedResponse:
                        _logger?.LogWarning($"Node {unprocessedNode.DefaultLocation.Url}" +
                            $" processing stopped: unexpected response's been received.");
                        return NodeProcessingStatus.UnexpectedResponse;
                        break;

                    case LocationsProcessingStatus.CancellationRequested:
                        _logger?.LogInformation($"Node {unprocessedNode.DefaultLocation.Url}" +
                            $" processing stopped: process cancellation requested.");
                        return NodeProcessingStatus.CancellationRequested;

                    case not LocationsProcessingStatus.Processed:
                        throw new InvalidOperationException();
                        break;
                }
                unprocessedLocations = unprocessedNode.LocationsList.
                Where(l => !l.IsProcessed).ToList();
            }

            await _treeRepository.MarkNodeAsProcessedAsync(unprocessedNode);

            _logger?.LogDebug($"Node {unprocessedNode.DefaultLocation.Url}" +
                $" processing completed.");
            return NodeProcessingStatus.Processed;
        }


        protected enum LocationsProcessingStatus
        {
            Processed, RequestsQuotaExhausted, UnexpectedResponse, CancellationRequested
        }
        private async Task<LocationsProcessingStatus> ProcessLocationsToNodeAsync
            (CitilinkNode locationsOwnerNode, List<CitilinkScrapeTarget> unprocessedLocations,
            RequestsQuota quota, CancellationToken cancellationToken)
        {
            foreach (var location in unprocessedLocations)
            {
                if (cancellationToken.IsCancellationRequested)
                    return LocationsProcessingStatus.CancellationRequested;

                // Stage 1: scraping
                var scrapeResult = await _scraper.ScrapeAsync(location, quota);
                var scrapeState = scrapeResult.state;
                switch (scrapeState)
                {
                    case ScrapeState.RequestsQuotaExhausted:
                        _logger?.LogInformation("Couldn't process locations to node: " +
                            "requests quota exhausted.");
                        return LocationsProcessingStatus.RequestsQuotaExhausted;
                        break;

                    case ScrapeState.UnallowedStatus:
                        _logger?.LogInformation("Couldn't process locations to node: " +
                            "status code's not in the list of the allowed ones.");
                        return LocationsProcessingStatus.UnexpectedResponse;
                        break;

                    case not ScrapeState.Success:
                        throw new InvalidOperationException();
                        break;
                }
                var scrapable = scrapeResult.scrapable ?? throw new InvalidOperationException();

                // Stage 2: parsing
                var parseResult = await _parser.ParseUnitAsync(scrapable);
                switch (parseResult.Info.State)
                {
                    case ParsingLayer.Models.ParseCompletionState.Failure_PreviousLayer:
                        // TODO: такого кейса в перспективе быть не должно т.к. идёт уход от
                        // слоистой модели.
                        throw new InvalidOperationException();
                        break;

                    case ParsingLayer.Models.ParseCompletionState.Unsuccess_UnknownParsable:
                        _logger?.LogInformation("Couldn't process locations to node: " +
                            "parsable data is weird.");
                        await _badSampleCollector.CollectParsableAsync
                            (scrapable, location.CreateDescriptor());

                        return LocationsProcessingStatus.UnexpectedResponse;
                        break;

                    case not ParsingLayer.Models.ParseCompletionState.Success:
                        throw new InvalidOperationException();
                        break;
                }
                var parseSnapshot = parseResult.Result ?? throw new InvalidOperationException();

                // Stage 3: Data augmentation
                await _dataAugmenter.AugmentNodeAsync(locationsOwnerNode, parseSnapshot);
                await _treeRepository.MarkNodeLocationAsProcessedAsync(locationsOwnerNode, location);
            }
            
            return LocationsProcessingStatus.Processed;
        }
    }
}
