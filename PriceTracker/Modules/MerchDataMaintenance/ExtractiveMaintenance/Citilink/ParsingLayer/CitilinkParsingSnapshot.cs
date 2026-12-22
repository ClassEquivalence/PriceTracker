using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.Citilink.ParsingLayer.Models;
using PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.Citilink.ParsingLayer.TypeClassification;

namespace PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.Citilink.ParsingLayer
{
    public class CitilinkParsingSnapshot
    {
        public ParsableType? Type;
        public List<string>? DescendantNodeUrls;
        public List<CitilinkMerchParsingDto>? Merches;
        public int? NodeMerchesCount;
    }
}
