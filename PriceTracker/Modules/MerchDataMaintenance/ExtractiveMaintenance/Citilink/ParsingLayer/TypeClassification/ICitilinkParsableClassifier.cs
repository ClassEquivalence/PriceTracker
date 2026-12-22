namespace PriceTracker.Modules.MerchDataMaintenance.ExtractiveMaintenance.Citilink.ParsingLayer.TypeClassification
{


    public interface ICitilinkParsableClassifier
    {
        ParsableType Classify(string parsable);
    }
}
