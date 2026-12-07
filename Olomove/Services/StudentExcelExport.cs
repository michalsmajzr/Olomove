using System.IO.Compression;
using System.Text;
using System.Xml.Linq;

namespace Olomove.Services;

public static class StudentExcelExport
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public static byte[] Create(IReadOnlyList<string[]> rows)
    {
        XNamespace sheet = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        XNamespace relationships = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        XNamespace package = "http://schemas.openxmlformats.org/package/2006/relationships";
        XNamespace contentTypes = "http://schemas.openxmlformats.org/package/2006/content-types";
        using var buffer = new MemoryStream();
        using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, true))
        {
            void Write(string path, XElement document)
            {
                using var stream = archive.CreateEntry(path).Open();
                document.Save(stream);
            }
            Write("[Content_Types].xml", new XElement(contentTypes + "Types",
                new XElement(contentTypes + "Default", new XAttribute("Extension", "rels"), new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
                new XElement(contentTypes + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")),
                new XElement(contentTypes + "Override", new XAttribute("PartName", "/xl/workbook.xml"), new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml")),
                new XElement(contentTypes + "Override", new XAttribute("PartName", "/xl/worksheets/sheet1.xml"), new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"))));
            Write("_rels/.rels", new XElement(package + "Relationships",
                new XElement(package + "Relationship", new XAttribute("Id", "rId1"), new XAttribute("Type", relationships.NamespaceName + "/officeDocument"), new XAttribute("Target", "xl/workbook.xml"))));
            Write("xl/workbook.xml", new XElement(sheet + "workbook",
                new XAttribute(XNamespace.Xmlns + "r", relationships),
                new XElement(sheet + "sheets", new XElement(sheet + "sheet", new XAttribute("name", "Žáci"), new XAttribute("sheetId", 1), new XAttribute(relationships + "id", "rId1")))));
            Write("xl/_rels/workbook.xml.rels", new XElement(package + "Relationships",
                new XElement(package + "Relationship", new XAttribute("Id", "rId1"), new XAttribute("Type", relationships.NamespaceName + "/worksheet"), new XAttribute("Target", "worksheets/sheet1.xml"))));
            var data = new XElement(sheet + "sheetData");
            for (var index = 0; index < rows.Count; index++)
            {
                var row = new XElement(sheet + "row", new XAttribute("r", index + 1));
                for (var column = 0; column < rows[index].Length; column++)
                {
                    // Inline text preserves phone numbers and never interprets user input as a formula.
                    var text = new string(rows[index][column].Where(System.Xml.XmlConvert.IsXmlChar).ToArray());
                    row.Add(new XElement(sheet + "c", new XAttribute("r", Column(column) + (index + 1)), new XAttribute("t", "inlineStr"),
                        new XElement(sheet + "is", new XElement(sheet + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), text))));
                }
                data.Add(row);
            }
            var width = rows.Count == 0 ? 1 : rows[0].Length;
            Write("xl/worksheets/sheet1.xml", new XElement(sheet + "worksheet",
                new XElement(sheet + "sheetViews", new XElement(sheet + "sheetView", new XAttribute("workbookViewId", 0),
                    new XElement(sheet + "pane", new XAttribute("ySplit", 1), new XAttribute("topLeftCell", "A2"), new XAttribute("activePane", "bottomLeft"), new XAttribute("state", "frozen")))),
                new XElement(sheet + "cols", new XElement(sheet + "col", new XAttribute("min", 1), new XAttribute("max", width), new XAttribute("width", 24), new XAttribute("customWidth", 1))),
                data, new XElement(sheet + "autoFilter", new XAttribute("ref", "A1:" + Column(width - 1) + Math.Max(1, rows.Count)))));
        }
        return buffer.ToArray();
    }

    private static string Column(int index)
    {
        var name = "";
        for (index++; index > 0; index = (index - 1) / 26)
            name = (char)('A' + (index - 1) % 26) + name;
        return name;
    }
}

