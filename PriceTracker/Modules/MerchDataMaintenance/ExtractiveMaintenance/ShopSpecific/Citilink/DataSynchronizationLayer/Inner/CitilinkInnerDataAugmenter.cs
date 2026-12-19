using PriceTracker.Modules.MerchDataMaintenance.Adapters.Repository;
using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.ShopSpecific.Citilink.DataSynchronizationLayer.Upsertion;
using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.ShopSpecific.Citilink.ParsingLayer;
using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.ShopSpecific.Citilink.ParsingLayer.Inner;
using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.ShopSpecific.Citilink.ParsingLayer.Models;
using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.ShopSpecific.Citilink.ScrapingLayer.Models;
using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.ShopSpecific.Citilink.UpsertionInvocationLayer.Models;

namespace PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.ShopSpecific.Citilink.DataSynchronizationLayer.Inner
{
    public class CitilinkInnerDataAugmenter
    {
        private readonly IInnerCitilinkMerchUpserter _merchUpserter;
        private readonly ILogger? _logger;
        private readonly ICitilinkCatalogTreeRepositoryAdapter _catalogTreeRepository;

        private const int _perPage = 36;
        public CitilinkInnerDataAugmenter(IInnerCitilinkMerchUpserter merchUpserter,
            ICitilinkCatalogTreeRepositoryAdapter catalogTreeRepository, 
            ILogger<CitilinkInnerDataAugmenter>? logger = null)
        {
            _merchUpserter = merchUpserter;
            _logger = logger;
            _catalogTreeRepository = catalogTreeRepository;
        }


        public async Task CompleteAsync()
        {
            await _merchUpserter.CompleteAsync();
        }


        public async Task AugmentNodeAsync(CitilinkNode node, CitilinkParsingSnapshot nodeDataSnapshot)
        {
            _logger?.LogTrace("{AugmentNodeAsync}: Node ({Url}) data's being augmented.",
                nameof(AugmentNodeAsync), node.DefaultLocation.Url);

            var purgedSnapshot = PurgeRepetitions(nodeDataSnapshot);

            await TryAugmentWithType(node, purgedSnapshot);
            await TryAugmentWithDescendants(node, purgedSnapshot);
            await TryAugmentWithMerchesAsync(node, purgedSnapshot);
            await TryAugmentWithScrapeTargets(node, purgedSnapshot);
        }

        private async Task TryAugmentWithType(CitilinkNode node, CitilinkParsingSnapshot snapshot)
        {
            node.NodeType = NodeTypeByParsableType(snapshot.Type ?? ParsableType.Unknown);
            await _catalogTreeRepository.UpdateNodeAsync(node);
        }
        private async Task TryAugmentWithDescendants(CitilinkNode node, CitilinkParsingSnapshot snapshot)
        {
            List<string>? childrenUrls;
            if ((childrenUrls = snapshot.DescendantNodeUrls) != null && childrenUrls.Count > 0)
            {
                var webLocationDataList = childrenUrls.Select<string, CitilinkScrapeTarget>
                    (url => new CitilinkScrapeTarget(url)).ToList();
                await _catalogTreeRepository.AppendBranchesAsync(node, webLocationDataList);
            }
        }
        private async Task TryAugmentWithMerchesAsync(CitilinkNode node, CitilinkParsingSnapshot snapshot)
        {
            List<CitilinkMerchParsingDto>? merches;
            if ((merches = snapshot.Merches) != null && merches.Count > 0)
            {
                _logger?.LogTrace($"Merches of {merches.Count} are augmented");
                foreach (var merchDto in merches)
                {
                    await _merchUpserter.EnqueueForUpsertionAsync(merchDto);
                }

            }
        }

        // Try Augment with... scrape targets/web locations?
        private async Task TryAugmentWithScrapeTargets(CitilinkNode node, CitilinkParsingSnapshot snapshot)
        {
            // Проверить не добавлена ли локация уже, затем добавить.
            // Если парсер должен знать о структуре сайта то почему добавлением
            // занимается датасинк-слой?

            switch (node.NodeType)
            {
                case CitilinkNodeType.MerchCatalog:
                    TryAugmentMerchNodeWithScrapeTargets(node, snapshot);
                    await _catalogTreeRepository.UpdateNodeAsync(node);
                    break;
                default:
                    break;
            }
        }

        private void TryAugmentMerchNodeWithScrapeTargets(CitilinkNode node,
            CitilinkParsingSnapshot snapshot)
        {
            if (node.NodeType != CitilinkNodeType.MerchCatalog)
                throw new ArgumentException();
            _logger?.LogTrace("Trying to augment merch node ({Url}) with scrape targets.", 
                node.DefaultLocation.Url);

            _logger?.LogTrace("Merch node scrape targets augmentation state is " +
                "{MerchNodeScrapeTargetsAugmentationState}, " +
                "snapshot's NodeMerchesCount is {NodeMerchesCount}",
                node.MerchNodeScrapeTargetsAugmentationState, snapshot.NodeMerchesCount);

            switch (node.MerchNodeScrapeTargetsAugmentationState)
            {
                case CitilinkMerchNodeScrapeTargetsAugmentationState.NotAugmented:
                    if (snapshot.NodeMerchesCount != null && snapshot.NodeMerchesCount > 0)
                    {
                        FullyAugment();
                        node.MerchNodeScrapeTargetsAugmentationState =
                            CitilinkMerchNodeScrapeTargetsAugmentationState.AllTargetsPresent;
                    }
                    else
                    {
                        AugmentOneJson();
                        node.MerchNodeScrapeTargetsAugmentationState =
                            CitilinkMerchNodeScrapeTargetsAugmentationState.AtLeastOneJsonTargetPresent;
                    }
                    break;
                case CitilinkMerchNodeScrapeTargetsAugmentationState.AtLeastOneJsonTargetPresent:
                    if (snapshot.NodeMerchesCount != null && snapshot.NodeMerchesCount > 0)
                    {
                        FullyAugment();
                        node.MerchNodeScrapeTargetsAugmentationState =
                            CitilinkMerchNodeScrapeTargetsAugmentationState.AllTargetsPresent;
                    }
                    break;
                case CitilinkMerchNodeScrapeTargetsAugmentationState.AllTargetsPresent:
                    break;
            }

            void FullyAugment()
            {
                _logger?.LogTrace("Merch node scrape targets get fully augmented");
                var mainTarget = node.DefaultLocation;
                string categorySlug = node.CategorySlug;
                var merchPages = Math.Ceiling((double)snapshot.NodeMerchesCount / _perPage);

                int addedLocationCounter = 0;

                for (int i = 1; i < merchPages; i++)
                {
                    CitilinkScrapeTarget target = new CitilinkScrapeMerchJsonTarget
                        (categorySlug, page: i, perPage: _perPage);

                    if (!node.LocationsList.Any
                        (t => t is CitilinkScrapeMerchJsonTarget &&
                        (t as CitilinkScrapeMerchJsonTarget).Page == i))
                    {
                        node.AddWebLocation(target);
                        addedLocationCounter++;
                    }
                }
                _logger?.LogTrace("Added {addedLocationCounter} locations", addedLocationCounter);
            }

            void AugmentOneJson()
            {
                _logger?.LogTrace("Merch node gets augmented with one json");
                var mainTarget = node.DefaultLocation;
                string categorySlug = node.CategorySlug;
                CitilinkScrapeTarget target = new CitilinkScrapeMerchJsonTarget
                        (categorySlug, page: 1, perPage: _perPage);
                node.AddWebLocation(target);
            }
        }

        private CitilinkNodeType NodeTypeByParsableType(ParsableType parsableType)
        {
            return parsableType switch
            {
                ParsableType.MerchCatalog => CitilinkNodeType.MerchCatalog,
                ParsableType.CatalogsCatalog => CitilinkNodeType.CatalogsCatalog,
                ParsableType.MerchesJson => CitilinkNodeType.MerchCatalog,
                ParsableType.RootCatalog => CitilinkNodeType.RootCatalog,
                ParsableType.Unknown => CitilinkNodeType.Unknown,
                _ => throw new InvalidOperationException()
            };
        }

        private CitilinkParsingSnapshot PurgeRepetitions(CitilinkParsingSnapshot snapshot)
        {
            CitilinkParsingSnapshot purged = new();
            purged.Type = snapshot.Type;
            purged.DescendantNodeUrls = snapshot.DescendantNodeUrls?.DistinctBy(dn => dn).ToList();
            purged.Merches = snapshot.Merches?.DistinctBy(m => m.CitilinkId).ToList();
            purged.NodeMerchesCount = snapshot.NodeMerchesCount;

            var snapshotMerchesCount = snapshot.Merches?.Count ?? 0;
            var purgedSnapshotMerchesCount = purged.Merches?.Count ?? 0;
            var snapshotDescendantCount = snapshot.DescendantNodeUrls?.Count ?? 0;
            var purgedSnapshotDescendantCount = purged.DescendantNodeUrls?.Count ?? 0;

            if (snapshotMerchesCount > purgedSnapshotMerchesCount)
            {
                _logger?.LogInformation($"snapshot of {snapshotMerchesCount} merches got rid of" +
                    $" {snapshotMerchesCount - purgedSnapshotMerchesCount} repetitions");
            }
            if (snapshotDescendantCount > purgedSnapshotDescendantCount)
            {
                _logger?.LogInformation($"snapshot of {snapshotDescendantCount} descendants got rid of" +
                    $" {snapshotDescendantCount - purgedSnapshotDescendantCount} repetitions");
            }

            return purged;
        }
    }
}
