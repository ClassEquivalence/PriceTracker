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

        public MerchDataProviderFacade(ILogger<Program> logger,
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
                _logger?.LogInformation($"{nameof(MerchDataProviderFacade)}: Merch upsertion" +
                 $" gets started.");
                processingTask = Task.Run(ProcessMerchUpsertion, cancellationToken);
            }
            else
            {
                _logger?.LogInformation($"{nameof(MerchDataProviderFacade)}: Merch upsertion" +
                $" inactive.");
            }
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger?.LogInformation($"{nameof(MerchDataProviderFacade)}: shutdown" +
                $"process started.");
            if (_options.UpsertionActive && processingTask != null)
            {
                await _scheduledUpserter.StopUpsertionProcessing();
                await processingTask.WaitAsync(cancellationToken);
            }
            _logger?.LogInformation($"{nameof(MerchDataProviderFacade)}: shutdown" +
                   $"process completed.");
        }

        private async Task ProcessMerchUpsertion()
        {
            _logger.LogInformation($"{nameof(MerchDataProviderFacade)}: " +
                $"Запущен процесс upsert'а товаров.");
            await _scheduledUpserter.ProcessUpsertion();
        }
    }
}
