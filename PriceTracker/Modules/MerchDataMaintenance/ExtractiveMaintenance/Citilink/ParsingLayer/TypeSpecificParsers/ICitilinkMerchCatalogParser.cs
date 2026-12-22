using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.Citilink.ParsingLayer.Models;

namespace PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.Citilink.ParsingLayer.TypeSpecificParsers
{
    public interface ICitilinkMerchCatalogParser
    {
        Task<List<CitilinkMerchParsingDto>> ParseMerchesAsync(string parsableJson);
        public Task<int> ParseMerchCountAsync(string parsableJson);
    }
}
