using PriceTracker.Core.HelperUtils;
using PriceTracker.Modules.MerchDataMaintenance.Adapters.Repository;
using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.ShopSpecific.Citilink.UpsertionInvocationLayer;

namespace PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.Common.CommonLayers.CoordinationLayer
{
    public enum FullCycleStopReason
    {
        SuccesfullyCompleted, UnhandleableError, CancellationWasRequested
    }
    public class FullCycleService
    {
        private readonly CitilinkPartialCycleExecutor _citilinkExecutor;
        private readonly ICitilinkCycleControlRepositoryAdapter _cycleControlRepository;
        private readonly ICitilinkCatalogTreeRepositoryAdapter _catalogTreeRepository;
        private readonly ILogger? _logger;
        public FullCycleService(CitilinkPartialCycleExecutor citilinkExecutor,
            ICitilinkCycleControlRepositoryAdapter cycleControlRepository,
            ICitilinkCatalogTreeRepositoryAdapter catalogTreeRepository,
            ILogger<FullCycleService>? logger)
        {
            _citilinkExecutor = citilinkExecutor;
            _cycleControlRepository = cycleControlRepository;
            _catalogTreeRepository = catalogTreeRepository;
            _logger = logger;
        }
        public async Task<FullCycleStopReason> StartFullCycleAnewAsync(CancellationToken cancellationToken)
        {
            _logger?.LogInformation("Full cycle just started anew");
            await _catalogTreeRepository.RecreateTreeAsync();
            if (cancellationToken.IsCancellationRequested)
                return FullCycleStopReason.CancellationWasRequested;

            return await ProcessFullCycle(cancellationToken);
        }

        public async Task<FullCycleStopReason> ContinueFullCycleAsync(CancellationToken cancellationToken)
        {
            _logger?.LogInformation("Full cycle just started continuing its previous work");
            return await ProcessFullCycle(cancellationToken);
        }

        private async Task<PartialCycleStopReason?> TryRunPartialCycleAsync(CancellationToken cancellationToken)
        {
            var quota = await _cycleControlRepository.TryGetPartialCycleRequestsQuotaAsync();
            if(quota <= 0)
            {
                _logger?.LogWarning("Partial cycle can't start: it lacks requests quota");
                return null;
            }
            else
            {
                var cycleResult = await _citilinkExecutor.ExecutePartialCycleAsync(quota, cancellationToken);
                await _cycleControlRepository.RegisterSpentRequestsAsync(cycleResult.requestsSpent);
                return cycleResult.stopReason;
            }
        }

        private async Task<FullCycleStopReason> ProcessFullCycle(CancellationToken cancellationToken)
        {
            while (true)
            {
                _logger?.LogDebug("Trying to run partial cycle...");
                var partialStopReason = await TryRunPartialCycleAsync(cancellationToken);
                _logger?.LogTrace("partial cycle just completed. Its stop reason is {partialStopReason}", 
                    partialStopReason);
                switch (partialStopReason)
                {
                    case null or PartialCycleStopReason.RequestQuotaExhausted:
                        if (partialStopReason is null)
                        {
                            _logger?.LogInformation("Partial cycle didn't even ran");
                        }
                        else
                        {
                            _logger?.LogInformation("Partial cycle stopped running");
                        }
                            var (partialAvailableAt, _) =
                                await _cycleControlRepository.GetAllowedCycleStartTime();
                        _logger?.LogInformation
                            ("Partial cycle will have started at {partialAvailableAt}", 
                            partialAvailableAt.ToUniversalTime());
                        await WaitUntilTime.WaitUntil(partialAvailableAt, cancellationToken);
                        break;

                    case PartialCycleStopReason.NoUnprocessedNodesRemain:
                        return FullCycleStopReason.SuccesfullyCompleted;

                    case PartialCycleStopReason.UnallowedResponse:
                        return FullCycleStopReason.UnhandleableError;

                    case PartialCycleStopReason.CancellationRequested:
                        return FullCycleStopReason.CancellationWasRequested;

                    default:
                        throw new InvalidOperationException();
                }
            }
        }
    }
}