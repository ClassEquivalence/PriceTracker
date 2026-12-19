using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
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
            var builder = Host.CreateApplicationBuilder();
            

            IServiceCollection services = builder.Services;
            UseTestStageRepository(services);

            UseTestLogger(services, testOutputHelper);

            UseMerchDataMaintenance(services);
            UseOptions(services);
            var provider = services.BuildServiceProvider();
            builder.Build();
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
            .ReadFrom.Configuration(sp.GetRequiredService<IConfiguration>())
                .Enrich.FromLogContext()
                .Enrich.With(new ShortTypeNameEnricher())
                .WriteTo.Sink(new TestOutputAdapterSink(helper)));

            services.AddLogging();
            services.AddSingleton<Microsoft.Extensions.Logging.ILogger>(s => s.GetService<ILogger<Program>>());
        }
    }
}
