using Serilog.Core;
using Serilog.Events;

namespace PriceTracker.Core.Logging
{
    public class ShortTypeNameEnricher : ILogEventEnricher
    {
        public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
        {
            // Достаем стандартное свойство SourceContext
            if (logEvent.Properties.TryGetValue("SourceContext", out var sourceContext) &&
                sourceContext is ScalarValue { Value: string fullName })
            {
                // Берем всё, что после последней точки
                string shortName = fullName.Split('.').Last();

                // Добавляем новое свойство в лог
                logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("ShortTypeName", shortName));
            }
        }
    }
}
