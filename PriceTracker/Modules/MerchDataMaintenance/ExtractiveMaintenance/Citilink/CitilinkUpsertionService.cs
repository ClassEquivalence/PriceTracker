using PriceTracker.Core.HelperUtils;
using PriceTracker.Modules.MerchDataMaintenance.Adapters.Repository;
using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.Citilink.CycleExecutionLayer;

namespace PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.Citilink
{
    public class CitilinkUpsertionService
    {
        private readonly FullCycleService _citilinkExecutor;
        private readonly ICitilinkCycleControlRepositoryAdapter _cycleControlRepository;
        private Task? upsertionProcessingTask;
        private CancellationTokenSource _cancellationTokenController;
        private readonly ILogger? _logger;

        public CitilinkUpsertionService(FullCycleService citilinkExecutor,
            ICitilinkCycleControlRepositoryAdapter cycleControlRepository,
            ILogger<CitilinkUpsertionService>? logger)
        {
            _citilinkExecutor = citilinkExecutor;
            _cycleControlRepository = cycleControlRepository;
            _cancellationTokenController = new();
            _logger = logger;
        }

        public async Task ProcessUpsertion()
        {
            _cancellationTokenController = new();
            var token = _cancellationTokenController.Token;
            _logger?.LogInformation("Upsertion processing is now running");
            upsertionProcessingTask = ProcessUpsertionInnerlyAsync(token);
            await upsertionProcessingTask;
        }



        private async Task ProcessUpsertionInnerlyAsync(CancellationToken cancellationToken)
        {
            while (true)
            {
                bool cycleFinished = await _cycleControlRepository.IsFullCycleCompletedAsync();
                FullCycleStopReason stopReason;
                if (cycleFinished)
                {
                    var allowedTime = await _cycleControlRepository.GetAllowedCycleStartTime();
                    _logger?.LogInformation("Full cycle just completed. New one may start at {fullAvailableAt}." +
                        "Waiting until reached that time",
                        allowedTime.fullAvailableAt);
                    await WaitUntilTime.WaitUntil(allowedTime.fullAvailableAt,
                        cancellationToken);
                    if (cancellationToken.IsCancellationRequested)
                    {
                        _logger?.LogWarning("Upsertion processing got requested" +
                            " cancellation and stopped working");
                        return;
                    }
                    _logger?.LogInformation("Starting full cycle anew");
                    var isRunAllowed = await _cycleControlRepository.TryGetFullCycleStartAllowanceAsync();
                    if (!isRunAllowed)
                        throw new InvalidOperationException();

                    stopReason = await _citilinkExecutor.StartFullCycleAnewAsync(cancellationToken);
                }
                else
                {
                    _logger?.LogInformation("Continuing full cycle");
                    stopReason = await _citilinkExecutor.ContinueFullCycleAsync(cancellationToken);
                }
                switch (stopReason)
                {
                    case FullCycleStopReason.SuccesfullyCompleted:
                        await _cycleControlRepository.MarkFullCycleCompletionAsync(true);
                        _logger?.LogInformation("Full cycle completed succesfully");
                        break;

                    case FullCycleStopReason.UnhandleableError:
                        _logger?.LogError("Full cycle got an unhandleable error and stopped working");
                        throw new InvalidOperationException();

                    case FullCycleStopReason.CancellationWasRequested:
                        _logger?.LogWarning("Upsertion processing got requested" +
                            " cancellation and stopped working");
                        return;

                    default:
                        throw new NotImplementedException();
                }
            }
        }

        public async Task StopUpsertionProcessing()
        {
            _logger?.LogInformation("Upsertion processing is shutting down...");
            _cancellationTokenController.Cancel();
            if (upsertionProcessingTask != null && !upsertionProcessingTask.IsCanceled
                && !upsertionProcessingTask.IsCompleted && !upsertionProcessingTask.IsFaulted)
            {
                await upsertionProcessingTask;
                _logger?.LogInformation("Upsertion processing shut down");
            }
        }

    }
}
