using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.ShopSpecific.Citilink.ScrapingLayer.Models;
using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.ShopSpecific.Citilink.UpsertionInvocationLayer;
using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.ShopSpecific.Citilink.UpsertionInvocationLayer.Models;
using PriceTrackerTest.Utils.TestAppBuilder;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xunit.Abstractions;

namespace PriceTrackerTest.IntegrationTests.UpsertionInvocationIntegrationTests
{
    public class NodeProcessorIntegrationTests
    {
        ITestOutputHelper _testOutputHelper;
        TestApp app;
        public NodeProcessorIntegrationTests(ITestOutputHelper testOutputHelper)
        {
            _testOutputHelper = testOutputHelper;
            TestAppBuilder appBuilder = new TestAppBuilder();
            app = appBuilder.BuildTestApp(testOutputHelper);
            app.Initialize();
        }

        [Fact]
        public async Task ManualCheck_ProcessNode()
        {
            // Я чё-то тут нарушаю по чистоте но лень временно думать что именно.
            CancellationToken token = new();
            RequestsQuota quota = new(100);
            var processor = app.ProvideNodeProcessor();
            var repository = app.ProvideCatalogTreeRepository();
            await repository.RecreateTreeAsync();
            var unprocessedRoot = await repository.GetUnprocessedNodeAsync();
            CitilinkScrapeTarget testableLocation =
                new(@"https://www.citilink.ru/catalog/processory/?ref=mainmenu");
            await repository.AppendBranchesAsync(unprocessedRoot, [testableLocation]);
            CitilinkNode node = new(testableLocation);

            var status = await processor.ProcessNodeAsync(node, quota, token);
            _testOutputHelper.WriteLine($"Processing status: {status}");
        }

    }
}
