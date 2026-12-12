using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PriceTracker.Core.Configuration.ProvidedWithDI.Options;
using PriceTracker.Modules.Repository.DataAccess.EFCore;
using PriceTracker.Modules.Repository.Entities.Process.ShopSpecific.Extraction;

namespace PriceTracker.Modules.MerchDataMaintenance.Adapters.Repository
{
    public class CitilinkCycleControlRepositoryAdapter :
        ICitilinkCycleControlRepositoryAdapter
    {
        private readonly IDbContextFactory<PriceTrackerContext> _contextFactory;
        private readonly CitilinkUpsertionOptions _options;
        private readonly ILogger? _logger;
        bool initializationEnsured;

        public CitilinkCycleControlRepositoryAdapter(IDbContextFactory<PriceTrackerContext> 
            contextFactory, IOptions<CitilinkUpsertionOptions> options,
            ILogger<CitilinkCycleControlRepositoryAdapter> logger)
        {
            _contextFactory = contextFactory;
            _options = options.Value;
            _logger = logger;
            initializationEnsured = false;
        }

        public async Task<(DateTime partialAvailableAt, DateTime fullAvailableAt)> 
            GetAllowedCycleStartTime()
        {
            await EnsureInitializedAsync();
            var context = await _contextFactory.CreateDbContextAsync();
            var execState = await context.CitilinkParsingExecutionStateEntity.SingleAsync();
            
            var whenPartialAvailable = execState.LastTimePartialStarted +
                TimeSpan.FromHours(_options.MaxPageRequestsPerTime);
            var whenFullAvailable = execState.LastTimeFullStarted +
                TimeSpan.FromDays(_options.CitilinkPriceUpdatePeriod);
            return (whenPartialAvailable ?? DateTime.UtcNow, 
                whenFullAvailable ?? DateTime.UtcNow);
        }

        public async Task<bool> IsFullCycleCompletedAsync()
        {
            await EnsureInitializedAsync();
            var context = await _contextFactory.CreateDbContextAsync();
            var execState = await context.CitilinkParsingExecutionStateEntity.SingleAsync();
            var isCompleted = execState.IsCompleted;
            _logger?.LogTrace("{nameof(IsFullCycleCompletedAsync)}: {isCompleted}",
                nameof(IsFullCycleCompletedAsync), isCompleted);
            return isCompleted;
        }

        public async Task MarkFullCycleCompletionAsync(bool isCompleted)
        {
            await EnsureInitializedAsync();
            var context = await _contextFactory.CreateDbContextAsync();
            var execState = await context.CitilinkParsingExecutionStateEntity.SingleAsync();
            execState.IsCompleted = isCompleted;
            await context.SaveChangesAsync();
        }

        public async Task RegisterSpentRequestsAsync(int spentRequestsCount)
        {
            await EnsureInitializedAsync();
            var context = await _contextFactory.CreateDbContextAsync();
            var execState = await context.CitilinkParsingExecutionStateEntity.SingleAsync();
            execState.PartialCycleRemainingRequestsQuota -= spentRequestsCount;
            if (execState.PartialCycleRemainingRequestsQuota < 0)
                execState.PartialCycleRemainingRequestsQuota = 0;
            await context.SaveChangesAsync();
        }
        public async Task<bool> TryGetFullCycleStartAllowanceAsync()
        {
            await EnsureInitializedAsync();
            using var dbContext = await _contextFactory.CreateDbContextAsync();
            var executionState = await dbContext.CitilinkParsingExecutionStateEntity
                .SingleAsync();

            var allowedFullStartTime = executionState.LastTimeFullStarted + 
                TimeSpan.FromHours(_options.CitilinkPriceUpdatePeriod) ?? DateTime.UtcNow;
            var allowedPartialStartTime = executionState.LastTimePartialStarted +
                TimeSpan.FromHours(_options.MaxPageRequestsPerTime) ?? DateTime.UtcNow;

            if (allowedFullStartTime <= DateTime.UtcNow)
            {
                executionState.LastTimeFullStarted = DateTime.UtcNow;
                await dbContext.SaveChangesAsync();
                return true;
            }
            else
            {
                return false;
            }
        }

        public async Task<int> TryGetPartialCycleRequestsQuotaAsync()
        {
            await EnsureInitializedAsync();
            using var dbContext = await _contextFactory.CreateDbContextAsync();
            var executionState = await dbContext.CitilinkParsingExecutionStateEntity
                .SingleAsync();
            var lastTimePartialStarted = executionState.LastTimePartialStarted;
            if (lastTimePartialStarted + TimeSpan.FromHours(_options.MinCooldownForPageRequests)
                < DateTime.UtcNow || lastTimePartialStarted is null)
            {
                executionState.LastTimePartialStarted = DateTime.UtcNow;
                executionState.PartialCycleRemainingRequestsQuota = 
                    _options.MaxPageRequestsPerTime;
                await dbContext.SaveChangesAsync();
                _logger?.LogDebug("Request quota got renewed and now it is {MaxPageRequestsPerTime}.",
                    _options.MaxPageRequestsPerTime);
                _logger?.LogDebug("The quota got renewed because last time partial cycle ran was" +
                    "{lastTimePartialStarted}, which is atleast {MinCooldownForPageRequests} " +
                    "hours ahead than now ({UtcNow}).", lastTimePartialStarted,
                    _options.MinCooldownForPageRequests, DateTime.UtcNow);
                return _options.MaxPageRequestsPerTime;
            }
            else
            {
                _logger?.LogTrace("Request quota got requested and now it's " +
                    "{PartialCycleRemainingRequestsQuota}", executionState.
                    PartialCycleRemainingRequestsQuota);
                return executionState.PartialCycleRemainingRequestsQuota;
            }
        }

        private async Task EnsureInitializedAsync()
        {
            if (initializationEnsured)
                return;

            _logger?.LogWarning("{nameofEntity} was not yet initialized. It'll get" +
                " initialized now.", nameof(CitilinkParsingExecutionStateEntity));

            using var dbContext = await _contextFactory.CreateDbContextAsync();
            var count = await dbContext.CitilinkParsingExecutionStateEntity.CountAsync();
            if (count <= 0)
            {
                CitilinkParsingExecutionStateEntity execState = new(false);
                dbContext.CitilinkParsingExecutionStateEntity.Add(execState);
                await dbContext.SaveChangesAsync();

            }
            else if(count != 1)
                throw new InvalidOperationException();

            initializationEnsured = true;
        }
    }
}
