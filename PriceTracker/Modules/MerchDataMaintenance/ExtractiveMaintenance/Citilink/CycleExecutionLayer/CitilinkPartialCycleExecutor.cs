using PriceTracker.Modules.MerchDataMaintenance.Adapters.Repository;
using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.Citilink.CycleExecutionLayer.Models;

namespace PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.Citilink.CycleExecutionLayer
{
    public enum PartialCycleStopReason
    {
        NoUnprocessedNodesRemain, RequestQuotaExhausted, UnallowedResponse, CancellationRequested
    }

    public class CitilinkPartialCycleExecutor
    {
        private readonly ILogger? _logger;
        private readonly ICitilinkCatalogTreeRepositoryAdapter _treeRepository;

        private readonly CitilinkNodeProcessor _nodeProcessor;

        public CitilinkPartialCycleExecutor(
            ICitilinkCatalogTreeRepositoryAdapter catalogTreeRepository,
            CitilinkNodeProcessor nodeProcessor, ILogger<CitilinkPartialCycleExecutor>? logger)
        {
            _treeRepository = catalogTreeRepository;
            _nodeProcessor = nodeProcessor;
            _logger = logger;
        }

        public async Task<(PartialCycleStopReason stopReason, int requestsSpent)>
            ExecutePartialCycleAsync(int requestsLimitPerCycle, CancellationToken cancellationToken)
        {
            _logger?.LogInformation($"Partial cycle's starting now");
            RequestsQuota quota = new(requestsLimitPerCycle);

            while (quota.RequestsRemainingCount > 0)
            {
                var unprocessedNode = await _treeRepository.GetUnprocessedNodeAsync();

                if (unprocessedNode == null)
                {
                    _logger?.LogInformation("Partial cycle ends: no unprocessed node can be taken");
                    return (PartialCycleStopReason.NoUnprocessedNodesRemain,
                        requestsLimitPerCycle - quota.RequestsRemainingCount);
                }
                if (cancellationToken.IsCancellationRequested)
                {
                    _logger?.LogInformation("Partial cycle ends: cycle cancellation was requested");
                    return (PartialCycleStopReason.CancellationRequested,
                        requestsLimitPerCycle - quota.RequestsRemainingCount);
                }

                var nodeProcessingResult = await _nodeProcessor.
                    ProcessNodeAsync(unprocessedNode, quota, cancellationToken);


                switch (nodeProcessingResult)
                {
                    case NodeProcessingStatus.Processed:
                        break;
                    case NodeProcessingStatus.RequestsQuotaExhausted:
                        _logger?.LogInformation("Partial cycle ends: requests quota exhausted");
                        return (PartialCycleStopReason.RequestQuotaExhausted,
                        requestsLimitPerCycle - quota.RequestsRemainingCount);
                        break;
                    case NodeProcessingStatus.UnexpectedResponse:
                        _logger?.LogInformation("Partial cycle ends: unallowed response has been received");
                        return (PartialCycleStopReason.UnallowedResponse,
                        requestsLimitPerCycle - quota.RequestsRemainingCount);
                        break;
                    case NodeProcessingStatus.CancellationRequested:
                        _logger?.LogInformation("Partial cycle ends: cycle cancellation was requested");
                        return (PartialCycleStopReason.CancellationRequested,
                        requestsLimitPerCycle - quota.RequestsRemainingCount);
                    case not NodeProcessingStatus.Processed:
                        throw new InvalidOperationException();
                        break;
                }
            }
            _logger?.LogInformation("Partial cycle ends: requests quota exhausted");
            return (PartialCycleStopReason.RequestQuotaExhausted,
                requestsLimitPerCycle - quota.RequestsRemainingCount);
        }
    }
}
