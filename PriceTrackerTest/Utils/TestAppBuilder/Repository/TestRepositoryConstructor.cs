using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PriceTracker.Modules.MerchDataMaintenance.Adapters.Repository;
using PriceTracker.Modules.Repository;
using PriceTracker.Modules.Repository.DataAccess.EFCore;
using PriceTracker.Modules.Repository.Facade.FacadeInterfaces;
using PriceTracker.Modules.Repository.Facade.Implementations;
using PriceTracker.Modules.Repository.Mapping.Domain;
using PriceTracker.Modules.Repository.Mapping.ShopSpecific.Citilink;
using PriceTracker.Modules.WebInterface.Adapters.Repository;

namespace PriceTrackerTest.Utils.TestAppBuilder.Repository
{
    public class TestRepositoryConstructor<DbContextType>
        where DbContextType : PriceTrackerContext
    {
        public TestRepositoryConstructor()
        {

        }

        public IServiceCollection AddRepository(IServiceCollection services)
        {
            var connectionStringBuilder = new SqliteConnectionStringBuilder
            {
                DataSource = "TestDatabase",
                Mode = SqliteOpenMode.Memory,
                Cache = SqliteCacheMode.Shared
            };
            var connectionString = connectionStringBuilder.ToString();

            // Пока эта переменная жива, база данных существует в памяти
            var connection = new SqliteConnection(connectionString);
            connection.Open();

            services.AddSingleton(connection);
            services.AddDbContextFactory<DbContextType>();
            services.AddSingleton<IDbContextFactory<PriceTrackerContext>,
                TestDbContextFactory<PriceTrackerContext, DbContextType>>();

            services = AddEntityRepositories(services);
            services = AddMappers(services);
            services = AddRepositories(services);
            services = AddFacades(services);
            services = AddAdapters(services);

            services.AddSingleton<RepositoryInitializer>();

            return services;
        }
        private static IServiceCollection AddEntityRepositories(IServiceCollection services)
        // completed (parent = repositories)
        {
            return services;

        }

        private static IServiceCollection AddMappers(IServiceCollection services) //completed?
        {

            services.AddSingleton<ITimestampedPriceMapper,
                TimestampedPriceMapper>();
            services.AddSingleton<IPriceHistoryMapper,
                PriceHistoryMapper>();
            services.AddSingleton<ICitilinkMerchCoreToEntityMapper,
                CitilinkMerchCoreToEntityMapper>();


            return services;

        }

        private static IServiceCollection AddRepositories(IServiceCollection services) //completed
        {
            return services;
        }

        private static IServiceCollection AddAdapters(IServiceCollection services) //completed
        {
            services.AddSingleton<ICitilinkCatalogTreeRepositoryAdapter,
                NewCitilinkCatalogTreeRepositoryAdapter>();
            services.AddSingleton<IMerchRepositoryAdapter, MerchRepositoryAdapter>();
            services.AddSingleton<IMerchDataMaintenanceRepositoryAdapter,
                MerchDataMaintenanceRepositoryAdapter>();
            services.AddSingleton<ICitilinkCycleControlRepositoryAdapter,
                CitilinkCycleControlRepositoryAdapter>();
            return services;
        }

        private static IServiceCollection AddFacades(IServiceCollection services)
        {
            services.AddSingleton<IShopRepositoryFacade, ShopRepositoryFacade>();

            return services;
        }
    }
}
