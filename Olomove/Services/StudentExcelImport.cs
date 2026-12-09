using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Olomove.Services;

public static class StudentExcelImport
{
    public static readonly string[] RequiredHeaders = ["Křestní jméno", "Příjmení", "Datum narození", "Telefon žáka",
        "Zákonný zástupce", "Telefon zákonného zástupce", "E-mail zákonného zástupce", "Taneční role", "Střídání partnerů", "Poznámka"];
    public static readonly string[] Headers = [.. RequiredHeaders, "Kurz"];
    public record Row(int Number, Dictionary<string, string> Cells);
    public static string Normalize(string value) => string.Join(" ", value.Normalize(NormalizationForm.FormC).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
    public static string NameKey(string firstName, string lastName) => Normalize(firstName) + "|" + Normalize(lastName);

    public static List<Row> Read(Stream stream)
    {
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        if (zip.Entries.Count > 2000 || zip.Entries.Sum(e => e.Length) > 20 * 1024 * 1024)
            throw new InvalidDataException("Soubor je příliš velký po rozbalení.");
        XDocument Load(string path)
        {
            var entry = zip.GetEntry(path) ?? throw new InvalidDataException("Neplatný soubor XLSX.");
            using var input = entry.Open();
            using var reader = XmlReader.Create(input, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 10 * 1024 * 1024 });
            return XDocument.Load(reader);
        }
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        XNamespace rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        var workbook = Load("xl/workbook.xml");
        var firstSheet = workbook.Descendants(ns + "sheet").FirstOrDefault() ?? throw new InvalidDataException("Soubor nemá žádný list.");
        var relation = Load("xl/_rels/workbook.xml.rels").Root!.Elements().SingleOrDefault(e => (string?)e.Attribute("Id") == (string?)firstSheet.Attribute(rel + "id"));
        if (relation is null || (string?)relation.Attribute("TargetMode") == "External") throw new InvalidDataException("Neplatný list.");
        var uri = new Uri(new Uri("http://xlsx/xl/workbook.xml"), (string?)relation.Attribute("Target") ?? "");
        var sheet = Load(Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')));
        var shared = zip.GetEntry("xl/sharedStrings.xml") is null ? [] : Load("xl/sharedStrings.xml").Descendants(ns + "si").Select(e => string.Concat(e.Descendants(ns + "t").Select(t => t.Value))).ToArray();
        var rows = new List<(int Number, Dictionary<int, string> Cells)>();
        foreach (var row in sheet.Descendants(ns + "row"))
        {
            var cells = new Dictionary<int, string>();
            foreach (var cell in row.Elements(ns + "c"))
            {
                if (cell.Element(ns + "f") is not null) throw new InvalidDataException("Import nepodporuje vzorce. Vložte do Excelu pouze hodnoty.");
                var reference = (string?)cell.Attribute("r") ?? throw new InvalidDataException("Chybí adresa buňky.");
                var column = 0;
                foreach (var c in reference.TakeWhile(char.IsLetter)) column = checked(column * 26 + char.ToUpperInvariant(c) - 'A' + 1);
                if (column < 1) throw new InvalidDataException("Neplatná adresa buňky.");
                var value = (string?)cell.Element(ns + "v") ?? "";
                var type = (string?)cell.Attribute("t");
                if (type == "s") value = int.TryParse(value, out var i) && i >= 0 && i < shared.Length ? shared[i] : throw new InvalidDataException("Neplatná textová buňka.");
                if (type == "inlineStr") value = string.Concat(cell.Descendants(ns + "t").Select(t => t.Value));
                value = value.Trim();
                // Excel also saves empty cells carrying only formatting, sometimes far beyond the table.
                if (value.Length == 0) continue;
                if (column > 100) throw new InvalidDataException("Soubor má příliš mnoho sloupců s údaji.");
                cells[column] = value;
            }
            if (cells.Values.All(string.IsNullOrWhiteSpace)) continue;
            rows.Add((int.TryParse((string?)row.Attribute("r"), out var number) ? number : rows.Count + 1, cells));
            if (rows.Count > 1001) throw new InvalidDataException("Lze importovat nejvýše 1000 žáků najednou.");
        }
        if (rows.Count < 2) throw new InvalidDataException("Soubor neobsahuje žádné žáky.");
        var headers = rows[0].Cells.ToDictionary(c => c.Key, c => Normalize(c.Value));
        if (headers.Values.Distinct().Count() != headers.Count) throw new InvalidDataException("Hlavička obsahuje duplicitní sloupce.");
        foreach (var required in RequiredHeaders)
            if (!headers.ContainsValue(Normalize(required))) throw new InvalidDataException("Chybí sloupec: " + required);
        // Class metadata from the export never overrides the selected destination class.
        var supported = Headers.Concat(["Třída", "Třídní učitel", "Kurz"]).Select(Normalize).ToHashSet();
        var unknown = headers.Values.Where(header => !supported.Contains(header)).ToArray();
        if (unknown.Length > 0) throw new InvalidDataException("Neznámé sloupce: " + string.Join(", ", unknown) + ". Použijte názvy ze šablony importu.");
        var unnamed = rows.Skip(1).SelectMany(row => row.Cells.Keys).Distinct().Where(column => !headers.ContainsKey(column)).ToArray();
        if (unnamed.Length > 0) throw new InvalidDataException("Sloupce s údaji nemají název v hlavičce (čísla sloupců: " + string.Join(", ", unnamed) + "). Doplňte názvy podle šablony.");
        var importHeaders = headers.Where(header => Headers.Select(Normalize).Contains(header.Value)).ToDictionary();
        var result = rows.Skip(1).Select(row => new Row(row.Number, importHeaders.ToDictionary(h => h.Value, h => row.Cells.GetValueOrDefault(h.Key, ""))))
            .Where(row => row.Cells.Values.Any(value => !string.IsNullOrWhiteSpace(value))).ToList();
        if (result.Count == 0) throw new InvalidDataException("Soubor neobsahuje žádné žáky.");
        // Excel date cells can contain a serial number, including workbooks using the 1904 date system.
        var date1904 = (string?)workbook.Root?.Element(ns + "workbookPr")?.Attribute("date1904") is "1" or "true";
        foreach (var row in result)
        {
            var key = Normalize("Datum narození");
            if (row.Cells.TryGetValue(key, out var date) && double.TryParse(date, NumberStyles.Float, CultureInfo.InvariantCulture, out var serial))
            {
                try { row.Cells[key] = DateTime.FromOADate(serial + (date1904 ? 1462 : 0)).ToString("yyyy-MM-dd"); }
                catch (ArgumentException) { throw new InvalidDataException("Neplatné datum narození na řádku " + row.Number); }
            }
        }
        return result;
    }
}
