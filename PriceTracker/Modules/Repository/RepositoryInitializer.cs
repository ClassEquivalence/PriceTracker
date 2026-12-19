using Microsoft.EntityFrameworkCore;
using PriceTracker.Modules.MerchDataMaintenance.Adapters.Repository;
using PriceTracker.Modules.Repository.DataAccess.EFCore;
using PriceTracker.Modules.Repository.Facade.FacadeInterfaces;

namespace PriceTracker.Modules.Repository
{
    public class RepositoryInitializer
    {
        private readonly IShopRepositoryFacade _shopRepository;
        private readonly IDbContextFactory<PriceTrackerContext> _factory;
        private readonly ICitilinkCycleControlRepositoryAdapter _cycleControlRepository;
        public RepositoryInitializer(IShopRepositoryFacade repository,
            ICitilinkCycleControlRepositoryAdapter cycleControlRepository,
            IDbContextFactory<PriceTrackerContext> factory)
        {
            _shopRepository = repository;
            _cycleControlRepository = cycleControlRepository;
            _factory = factory;
        }
        public void EnsureInitialized()
        {
            using (var context = _factory.CreateDbContext())
            {
                context.Database.EnsureCreated();
            }
            // Костыль! Wait лучше не использовать обычно!
            var ensureShopRepositoryTask = _shopRepository.EnsureCitilinkInitializedAsync();
            var ensureCycleControlRepositoryTask = _cycleControlRepository.EnsureInitializedAsync();
            ensureShopRepositoryTask.Wait();
            ensureCycleControlRepositoryTask.Wait();
        }
    }
}
