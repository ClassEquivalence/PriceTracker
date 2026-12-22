namespace PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.Citilink.ParsingLayer.TypeSpecificParsers
{
    public interface ICitilinkCatalogsCatalogParser
    {
        Task<List<string>> ParseUnitAsync(string parsable);
    }
}
