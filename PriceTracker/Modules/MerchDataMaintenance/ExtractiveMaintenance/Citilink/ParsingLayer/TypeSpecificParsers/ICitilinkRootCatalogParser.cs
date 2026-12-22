namespace PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.Citilink.ParsingLayer.TypeSpecificParsers
{
    public interface ICitilinkRootCatalogParser
    {
        Task<List<string>> ParseUnitAsync(string parsable);
    }
}
