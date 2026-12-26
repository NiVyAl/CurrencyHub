using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using FinanceService.Domain;

namespace FinanceService.Infrastructure;

public static class CbrXmlParser
{
    public static IReadOnlyList<CurrencyRate> Parse(string xml, DateTimeOffset? fetchedAt = null)
    {
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
        using var stringReader = new StringReader(xml);
        using var xmlReader = XmlReader.Create(stringReader, settings);
        var document = XDocument.Load(xmlReader);
        var root = document.Root ?? throw new InvalidDataException("The CBR response has no root element.");
        var timestamp = fetchedAt ?? DateTimeOffset.UtcNow;
        var rates = new List<CurrencyRate>();
        var culture = CultureInfo.GetCultureInfo("ru-RU");

        foreach (var item in root.Elements("Valute"))
        {
            var id = (string?)item.Attribute("ID");
            var code = (string?)item.Element("CharCode");
            var name = (string?)item.Element("Name");
            var nominalText = (string?)item.Element("Nominal");
            var valueText = (string?)item.Element("Value");
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name) ||
                !decimal.TryParse(nominalText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var nominal) || nominal <= 0 ||
                !decimal.TryParse(valueText, NumberStyles.Number, culture, out var value) || value <= 0)
                throw new InvalidDataException("The CBR response contains an invalid currency record.");

            rates.Add(new CurrencyRate(id, code, name, value / nominal, timestamp));
        }

        if (rates.Count == 0)
            throw new InvalidDataException("The CBR response did not contain any currencies.");

        return rates;
    }
}
