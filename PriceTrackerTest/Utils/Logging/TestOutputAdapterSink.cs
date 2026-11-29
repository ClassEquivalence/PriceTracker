using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting;
using Serilog.Formatting.Display;
using Xunit.Abstractions;

namespace PriceTrackerTest.Utils.Logging
{
    public class TestOutputAdapterSink : ILogEventSink
    {
        private readonly ITestOutputHelper _output;
        private readonly ITextFormatter _formatter;

        // Задаем твой шаблон как значение по умолчанию (или передаем снаружи)
        public TestOutputAdapterSink(
            ITestOutputHelper output,
            string outputTemplate = "{Timestamp:HH:mm:ss} [{Level:u3}] [{ShortTypeName}] {Message:lj}")
        {
            _output = output;
            _formatter = new MessageTemplateTextFormatter(outputTemplate);
        }

        public void Emit(LogEvent logEvent)
        {
            using var writer = new StringWriter();

            // Serilog сам отформатирует logEvent по твоему шаблону и запишет в writer
            _formatter.Format(logEvent, writer);

            // Отправляем готовую строку в вывод теста (TrimEnd убирает лишний перенос строки, если есть)
            _output.WriteLine(writer.ToString().TrimEnd());
        }
    }
}
