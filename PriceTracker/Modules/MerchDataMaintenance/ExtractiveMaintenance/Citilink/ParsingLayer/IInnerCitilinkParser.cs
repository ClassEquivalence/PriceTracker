using PriceTracker.Core.HelperUtils;
using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.Citilink.ParsingLayer.Models;

namespace PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.Citilink.ParsingLayer
{
    public interface IInnerCitilinkParser
    {
        public Task<FunctionResult<CitilinkParsingSnapshot, CitilinkParseMetadata>>
            ParseUnitAsync(string parsable);
    }
}
