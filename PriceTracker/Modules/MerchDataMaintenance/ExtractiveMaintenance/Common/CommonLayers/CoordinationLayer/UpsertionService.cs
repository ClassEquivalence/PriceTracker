using PriceTracker.Core.HelperUtils;
using PriceTracker.Modules.MerchDataMaintenance.Adapters.Repository;

namespace PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.Common.CommonLayers.CoordinationLayer
{
    public class UpsertionService
    {
        private readonly FullCycleService _citilinkExecutor;
        private readonly ICitilinkCycleControlRepositoryAdapter _cycleControlRepository;
        private Task? upsertionProcessingTask;
        private CancellationTokenSource _cancellationTokenController;

        public UpsertionService(FullCycleService citilinkExecutor,
            ICitilinkCycleControlRepositoryAdapter cycleControlRepository)
        {
            _citilinkExecutor = citilinkExecutor;
            _cycleControlRepository = cycleControlRepository;
            _cancellationTokenController = new();
        }

        public async Task ProcessUpsertion()
        {
            _cancellationTokenController = new();
            var token = _cancellationTokenController.Token;
            upsertionProcessingTask = ProcessUpsertionInnerlyAsync(token);
            await upsertionProcessingTask;
        }
        


        private async Task ProcessUpsertionInnerlyAsync(CancellationToken cancellationToken)
        {
            bool cycleFinished = false;
            while (true)
            {
                FullCycleStopReason stopReason;
                if (cycleFinished)
                {
                    var allowedTime = await _cycleControlRepository.GetAllowedCycleStartTime();
                    await WaitUntilTime.WaitUntil(allowedTime.fullAvailableAt);
                    stopReason = await _citilinkExecutor.StartFullCycleAnewAsync(cancellationToken);
                }
                else
                {
                    stopReason = await _citilinkExecutor.ContinueFullCycleAsync(cancellationToken);
                }
                switch (stopReason)
                {
                    case FullCycleStopReason.SuccesfullyCompleted:
                        break;

                    case FullCycleStopReason.UnhandleableError:
                        throw new InvalidOperationException();
                }
            }
        }

        public async Task StopUpsertionProcessing()
        {
            _cancellationTokenController.Cancel();
            if(upsertionProcessingTask != null && !upsertionProcessingTask.IsCanceled
                && !upsertionProcessingTask.IsCompleted && !upsertionProcessingTask.IsFaulted)
            {
                await upsertionProcessingTask;
            }
        }

    }
}
