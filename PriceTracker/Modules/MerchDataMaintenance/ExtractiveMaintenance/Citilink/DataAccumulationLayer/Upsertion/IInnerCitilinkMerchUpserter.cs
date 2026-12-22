using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.Citilink.ParsingLayer.Models;

namespace PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.Citilink.DataAccumulationLayer.Upsertion
{
    public interface IInnerCitilinkMerchUpserter
    {
        Task EnqueueForUpsertionAsync(CitilinkMerchParsingDto dto);
        Task CompleteAsync();
    }
}
