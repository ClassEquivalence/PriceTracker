using Microsoft.Extensions.Options;
using PriceTracker.Core.Configuration.ProvidedWithDI;
using PriceTracker.Core.Configuration.ProvidedWithDI.Options;
using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.Common.CommonLayers.CoordinationLayer;


/*
 Сделать передачу в репозиторий состояния выполнения
 Да и вообще зарефакторить весь модуль надо бы.
 */
namespace PriceTracker.Modules.MerchDataMaintenance.Facade
{
    /// <summary>
    /// Точка взаимодействия с модулем, и модуля - с внешним окружением.
    /// </summary>
    public class MerchDataProviderFacade : IMerchDataProviderFacade
    {
        private UpsertionService _scheduledUpserter;
        private readonly ILogger _logger;
        private readonly MerchUpsertionOptions _options;
        private readonly IAppEnvironment _appEnvironment;
        private Task? processingTask;

        public MerchDataProviderFacade(ILogger<MerchDataProviderFacade> logger,
            IOptions<MerchUpsertionOptions> options, IAppEnvironment appEnvironment,
            UpsertionService upsertionService)
        {
            _options = options.Value;
            _appEnvironment = appEnvironment;
            _logger = logger;
            _scheduledUpserter = upsertionService;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            if (_options.UpsertionActive)
            {
                _logger?.LogInformation($"Merch upsertion is active and getting started.");
                processingTask = Task.Run(ProcessMerchUpsertion, cancellationToken);
            }
            else
            {
                _logger?.LogInformation($"Merch upsertion's inactive (turned off via options), " +
                    $"so it won't turn on.");
            }
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger?.LogInformation($"Shutdown process started.");
            if (_options.UpsertionActive && processingTask != null)
            {
                await _scheduledUpserter.StopUpsertionProcessing();
                await processingTask.WaitAsync(cancellationToken);
            }
            _logger?.LogInformation($"Shutdown process completed.");
        }

        private async Task ProcessMerchUpsertion()
        {
            await _scheduledUpserter.ProcessUpsertion();
        }
    }
}
