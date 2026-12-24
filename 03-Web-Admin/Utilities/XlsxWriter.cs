using System.Globalization;
using System.IO.Compression;
using System.Security;
using System.Text;
using System.Xml;

namespace CoffeeShop.Admin.Utilities;

/// <summary>
/// Ghi file Excel .xlsx (một file zip chứa các file XML), không cần thư viện ngoài.
/// Có: nhiều trang tính, chữ / số / ngày / công thức, kiểu ô <see cref="XlsxStyle"/>, độ rộng cột, dòng gộp ô, cố định tiêu đề.
/// </summary>
public sealed class XlsxWriter
{
    private const string XmlHeader = """<?xml version="1.0" encoding="UTF-8" standalone="yes"?>""";
    private const string PackageNs = "http://schemas.openxmlformats.org/package/2006";
    private const string OfficeNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private const string SheetNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string PartType = "application/vnd.openxmlformats-officedocument.spreadsheetml";

    private readonly List<XlsxSheet> sheets = [];

    /// <param name="name">Tối đa 31 ký tự, không có : \ / ? * [ ] và không trùng.</param>
    public XlsxSheet AddSheet(string name)
    {
        var sheet = new XlsxSheet(name);
        sheets.Add(sheet);
        return sheet;
    }

    public byte[] ToBytes()
    {
        using var stream = new MemoryStream();

        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            AddFile(zip, "[Content_Types].xml", ContentTypes());
            AddFile(zip, "_rels/.rels",
                $"""<Relationships xmlns="{PackageNs}/relationships"><Relationship Id="rId1" Type="{OfficeNs}/officeDocument" Target="xl/workbook.xml"/></Relationships>""");
            AddFile(zip, "xl/workbook.xml", Workbook());
            AddFile(zip, "xl/_rels/workbook.xml.rels", WorkbookRels());
            AddFile(zip, "xl/styles.xml", XlsxStyles.Xml());

            for (int i = 0; i < sheets.Count; i++)
                AddFile(zip, $"xl/worksheets/sheet{i + 1}.xml", sheets[i].ToXml());
        }

        return stream.ToArray();
    }

    private static void AddFile(ZipArchive zip, string path, string xml)
    {
        using var writer = new StreamWriter(zip.CreateEntry(path).Open());
        writer.Write(XmlHeader + xml);
    }

    /// <summary>Ghép một đoạn XML cho mỗi trang tính, i đánh số từ 1.</summary>
    private string ForEachSheet(Func<int, string> xml) =>
        string.Concat(Enumerable.Range(1, sheets.Count).Select(xml));

    private string ContentTypes() =>
        $"""<Types xmlns="{PackageNs}/content-types">""" +
        """<Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/>""" +
        $"""<Override PartName="/xl/workbook.xml" ContentType="{PartType}.sheet.main+xml"/><Override PartName="/xl/styles.xml" ContentType="{PartType}.styles+xml"/>""" +
        ForEachSheet(i => $"""<Override PartName="/xl/worksheets/sheet{i}.xml" ContentType="{PartType}.worksheet+xml"/>""") +
        "</Types>";

    // fullCalcOnLoad: Excel tính lại công thức khi mở file
    private string Workbook() =>
        $"""<workbook xmlns="{SheetNs}" xmlns:r="{OfficeNs}"><bookViews><workbookView/></bookViews><sheets>""" +
        ForEachSheet(i => $"""<sheet name="{SecurityElement.Escape(sheets[i - 1].Name)}" sheetId="{i}" r:id="rId{i}"/>""") +
        """</sheets><calcPr calcId="191029" fullCalcOnLoad="1"/></workbook>""";

    private string WorkbookRels() =>
        $"""<Relationships xmlns="{PackageNs}/relationships">""" +
        ForEachSheet(i => $"""<Relationship Id="rId{i}" Type="{OfficeNs}/worksheet" Target="worksheets/sheet{i}.xml"/>""") +
        $"""<Relationship Id="rId{sheets.Count + 1}" Type="{OfficeNs}/styles" Target="styles.xml"/></Relationships>""";
}

/// <summary>Kiểu ô. Thứ tự phải khớp <see cref="XlsxStyles"/>.</summary>
public enum XlsxStyle
{
    Default, Title, Note, Header, Text, Integer, Money,
    TotalText, TotalInteger, TotalMoney, Section, Date, Month, Percent, TotalPercent
}

/// <summary>Nội dung xl/styles.xml: định dạng số, phông, nền, viền và các kiểu ô ghép từ chúng.</summary>
internal static class XlsxStyles
{
    private const int Money = 164, Date = 165, Month = 166, Percent = 167, Integer = 3;   // 3 = "#,##0" có sẵn của Excel
    private const int Bold = 1, TitleFont = 2, NoteFont = 3, SectionFont = 4;
    private const int HeaderFill = 2, TotalFill = 3;                                      // nền 0 và 1 do Excel quy định
    private const int Thin = 1;

    private const string Left = """<alignment horizontal="left"/>""";

    // Mỗi dòng là một XlsxStyle
    private static readonly (int Format, int Font, int Fill, int Border, string Align)[] Cells =
    [
        (0, 0, 0, 0, ""),                                                              // Default
        (0, TitleFont, 0, 0, ""),                                                      // Title
        (0, NoteFont, 0, 0, ""),                                                       // Note
        (0, Bold, HeaderFill, Thin, """<alignment vertical="center" wrapText="1"/>"""),   // Header
        (0, 0, 0, Thin, ""),                                                           // Text
        (Integer, 0, 0, Thin, ""),                                                     // Integer
        (Money, 0, 0, Thin, ""),                                                       // Money
        (0, Bold, TotalFill, Thin, ""),                                                // TotalText
        (Integer, Bold, TotalFill, Thin, ""),                                          // TotalInteger
        (Money, Bold, TotalFill, Thin, ""),                                            // TotalMoney
        (0, SectionFont, 0, 0, ""),                                                    // Section
        (Date, 0, 0, Thin, Left),                                                      // Date
        (Month, 0, 0, Thin, Left),                                                     // Month
        (Percent, 0, 0, Thin, ""),                                                     // Percent
        (Percent, Bold, TotalFill, Thin, "")                                           // TotalPercent
    ];

    public static string Xml() =>
        """<styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">""" +
        """<numFmts count="4"><numFmt numFmtId="164" formatCode="#,##0 &quot;đ&quot;"/><numFmt numFmtId="165" formatCode="dd/mm/yyyy"/><numFmt numFmtId="166" formatCode="mm/yyyy"/><numFmt numFmtId="167" formatCode="0.0%"/></numFmts>""" +
        """<fonts count="5">""" + Font("", 11) + Font("<b/>", 11) + Font("<b/>", 15, "FF5B3A29") + Font("<i/>", 10, "FF7A6A60") + Font("<b/>", 12, "FF5B3A29") + "</fonts>" +
        """<fills count="4"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill>""" + Fill("FFF1E4D6") + Fill("FFFAF5EF") + "</fills>" +
        """<borders count="2"><border><left/><right/><top/><bottom/><diagonal/></border><border>""" + Edge("left") + Edge("right") + Edge("top") + Edge("bottom") + "<diagonal/></border></borders>" +
        """<cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>""" +
        $"""<cellXfs count="{Cells.Length}">""" + string.Concat(Cells.Select(c => Cell(c.Format, c.Font, c.Fill, c.Border, c.Align))) + "</cellXfs>" +
        """<cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles></styleSheet>""";

    private static string Font(string weight, int size, string? color = null) =>
        $"""<font>{weight}<sz val="{size}"/>{(color is null ? "" : $"""<color rgb="{color}"/>""")}<name val="Calibri"/><family val="2"/></font>""";

    private static string Fill(string color) =>
        $"""<fill><patternFill patternType="solid"><fgColor rgb="{color}"/><bgColor indexed="64"/></patternFill></fill>""";

    private static string Edge(string side) => $"""<{side} style="thin"><color rgb="FFD9CBBE"/></{side}>""";

    private static string Cell(int format, int font, int fill, int border, string align)
    {
        string apply = Apply("NumberFormat", format > 0) + Apply("Font", font > 0) + Apply("Fill", fill > 0)
            + Apply("Border", border > 0) + Apply("Alignment", align != "");

        return $"""<xf numFmtId="{format}" fontId="{font}" fillId="{fill}" borderId="{border}" xfId="0"{apply}"""
            + (align == "" ? "/>" : $">{align}</xf>");
    }

    private static string Apply(string name, bool used) => used ? $" apply{name}=\"1\"" : "";
}

/// <summary>Một ô: chữ, số, hoặc công thức kèm giá trị tính sẵn (cho trình xem không tính công thức).</summary>
public readonly record struct XlsxCell(string? Text, decimal? Number, string? Formula, XlsxStyle Style)
{
    public static XlsxCell Str(string text, XlsxStyle style = XlsxStyle.Text) => new(text, null, null, style);

    public static XlsxCell Num(decimal value, XlsxStyle style = XlsxStyle.Integer) => new(null, value, null, style);

    /// <param name="formula">Công thức, không có dấu "=" ở đầu.</param>
    public static XlsxCell Calc(string formula, decimal cached, XlsxStyle style) => new(null, cached, formula, style);

    public static XlsxCell Sum(string range, decimal cached, XlsxStyle style) => Calc($"SUM({range})", cached, style);

    /// <summary>Ngày thật của Excel (số ngày tính từ 30/12/1899).</summary>
    public static XlsxCell Day(DateTime value, XlsxStyle style) => Num((decimal)value.Date.ToOADate(), style);

    public static XlsxCell Empty(XlsxStyle style = XlsxStyle.Text) => new(null, null, null, style);

    internal string ToXml(string reference)
    {
        string start = $"<c r=\"{reference}\" s=\"{(int)Style}\"";

        if (Text is not null)
            return $"""{start} t="inlineStr"><is><t xml:space="preserve">{Escape(Text)}</t></is></c>""";

        if (Number is null) return start + "/>";

        string formula = Formula is null ? "" : $"<f>{Escape(Formula)}</f>";
        return $"{start}>{formula}<v>{Number.Value.ToString(CultureInfo.InvariantCulture)}</v></c>";
    }

    /// <summary>Đổi ký tự đặc biệt của XML, bỏ ký tự XML không cho phép.</summary>
    private static string Escape(string value) =>
        SecurityElement.Escape(string.Concat(value.Where(c => XmlConvert.IsXmlChar(c) || char.IsSurrogate(c))));
}

public sealed class XlsxSheet
{
    private readonly List<XlsxCell[]> rows = [];
    private readonly List<string> merges = [];
    private double[] widths = [];
    private int frozenRows;

    internal XlsxSheet(string name) => Name = name;

    public string Name { get; }

    /// <summary>Số dòng đã ghi (Excel đánh số dòng từ 1).</summary>
    public int RowCount => rows.Count;

    /// <summary>Ghi một dòng; không có ô nào = dòng trống.</summary>
    public void Row(params XlsxCell[] cells) => rows.Add(cells);

    /// <summary>Ghi một dòng chữ, gộp ô từ cột A qua <paramref name="columns"/> cột.</summary>
    public void TextRow(string text, XlsxStyle style, int columns)
    {
        Row(XlsxCell.Str(text, style));
        merges.Add($"A{RowCount}:{Ref(columns, RowCount)}");
    }

    /// <summary>Độ rộng các cột, tính bằng số ký tự.</summary>
    public void Widths(params double[] columnWidths) => widths = columnWidths;

    /// <summary>Cố định các dòng đã ghi khi cuộn.</summary>
    public void FreezeRows() => frozenRows = RowCount;

    /// <summary>Tên ô: cột 1 dòng 1 → "A1" (tối đa 26 cột).</summary>
    private static string Ref(int column, int row) => $"{(char)('A' + column - 1)}{row}";

    internal string ToXml()
    {
        var xml = new StringBuilder(
            """<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">""");

        string top = $"A{frozenRows + 1}";
        xml.Append(frozenRows == 0
            ? """<sheetViews><sheetView workbookViewId="0"/></sheetViews>"""
            : $"""<sheetViews><sheetView workbookViewId="0"><pane ySplit="{frozenRows}" topLeftCell="{top}" activePane="bottomLeft" state="frozen"/><selection pane="bottomLeft" activeCell="{top}" sqref="{top}"/></sheetView></sheetViews>""");

        xml.Append("<cols>");
        for (int i = 0; i < widths.Length; i++)
            xml.Append(CultureInfo.InvariantCulture, $"""<col min="{i + 1}" max="{i + 1}" width="{widths[i]}" customWidth="1"/>""");
        xml.Append("</cols><sheetData>");

        for (int r = 0; r < rows.Count; r++)
        {
            xml.Append($"""<row r="{r + 1}">""");
            for (int c = 0; c < rows[r].Length; c++) xml.Append(rows[r][c].ToXml(Ref(c + 1, r + 1)));
            xml.Append("</row>");
        }

        xml.Append($"""</sheetData><mergeCells count="{merges.Count}">""");
        foreach (string range in merges) xml.Append($"""<mergeCell ref="{range}"/>""");

        return xml.Append("""</mergeCells><pageMargins left="0.5" right="0.5" top="0.6" bottom="0.6" header="0.3" footer="0.3"/></worksheet>""")
            .ToString();
    }
}
