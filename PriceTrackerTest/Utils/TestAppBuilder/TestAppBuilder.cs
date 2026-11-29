using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PriceTracker;
using PriceTracker.Core.App;
using PriceTracker.Core.Logging;
using PriceTrackerTest.Utils.Logging;
using PriceTrackerTest.Utils.TestAppBuilder.Repository;
using Serilog;
using Xunit.Abstractions;

namespace PriceTrackerTest.Utils.TestAppBuilder
{

    public class TestAppBuilder : AppBuilder
    {
        public TestAppBuilder()
        {
        }
        public TestApp BuildTestApp(ITestOutputHelper testOutputHelper)
        {
            IServiceCollection services = new ServiceCollection();
            UseTestStageRepository(services);

            UseTestLogger(services, testOutputHelper);

            UseMerchDataMaintenance(services);
            UseOptions(services);
            var provider = services.BuildServiceProvider();
            TestApp app = new(provider);
            return app;
        }

        private void UseTestStageRepository(IServiceCollection services)
        {
            var constructor = new TestRepositoryConstructor<PriceTrackerTestContext>();
            constructor.AddRepository(services);
        }

        protected void UseTestLogger(IServiceCollection services, ITestOutputHelper helper)
        {
            services.AddSerilog((sp, lc) => lc
            .MinimumLevel.Verbose()
                .Enrich.FromLogContext()
                .Enrich.With(new ShortTypeNameEnricher())
                .WriteTo.Sink(new TestOutputAdapterSink(helper)));

            services.AddLogging();
            services.AddSingleton<Microsoft.Extensions.Logging.ILogger>(s => s.GetService<ILogger<Program>>());
        }
    }
}
