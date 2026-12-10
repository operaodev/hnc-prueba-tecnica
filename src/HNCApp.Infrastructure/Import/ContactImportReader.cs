using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using CsvHelper;
using CsvHelper.Configuration;
using HNCApp.Application.Abstractions;
using HNCApp.Application.Contacts.Import;

namespace HNCApp.Infrastructure.Import;

public sealed class ContactImportReader : IContactImportReader
{
    private static readonly Dictionary<string, string> HeaderAliases = new(StringComparer.Ordinal)
    {
        ["nombres"] = "names",
        ["nombre"] = "names",
        ["names"] = "names",
        ["name"] = "names",
        ["apellidos"] = "surnames",
        ["apellido"] = "surnames",
        ["surnames"] = "surnames",
        ["surname"] = "surnames",
        ["tipodocumento"] = "documentType",
        ["tipodoc"] = "documentType",
        ["tipodedocumento"] = "documentType",
        ["documenttype"] = "documentType",
        ["numerodocumento"] = "documentNumber",
        ["numerodoc"] = "documentNumber",
        ["numerodedocumento"] = "documentNumber",
        ["nrodocumento"] = "documentNumber",
        ["documento"] = "documentNumber",
        ["documentnumber"] = "documentNumber",
        ["telefonos"] = "phones",
        ["telefono"] = "phones",
        ["celulares"] = "phones",
        ["celular"] = "phones",
        ["phones"] = "phones",
        ["phone"] = "phones",
        ["correos"] = "emails",
        ["correo"] = "emails",
        ["emails"] = "emails",
        ["email"] = "emails",
        ["tipo"] = "type",
        ["tipocontacto"] = "type",
        ["type"] = "type",
        ["contacttype"] = "type"
    };

    private static readonly (string Key, string Label)[] RequiredHeaders =
    [
        ("names", "Nombres"),
        ("surnames", "Apellidos"),
        ("documentType", "TipoDocumento"),
        ("documentNumber", "NumeroDocumento"),
        ("phones", "Telefonos"),
        ("emails", "Correos"),
        ("type", "Tipo")
    ];

    public Task<IReadOnlyList<ContactImportRawRow>> ReadAsync(
        Stream content,
        ContactImportFormat format,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        return format switch
        {
            ContactImportFormat.Csv => ReadCsvAsync(content, cancellationToken),
            ContactImportFormat.Excel => ReadExcelAsync(content, cancellationToken),
            _ => throw new NotSupportedException($"Formato de importación no soportado: {format}.")
        };
    }

    private static async Task<IReadOnlyList<ContactImportRawRow>> ReadCsvAsync(
        Stream content,
        CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);

        var delimiter = DetectDelimiter(buffer);
        buffer.Position = 0;

        using var reader = new StreamReader(
            buffer,
            Encoding.UTF8,
            detectEncodingFromByteOrderMarks: true,
            leaveOpen: true);

        var configuration = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            Delimiter = delimiter.ToString(),
            HasHeaderRecord = true,
            TrimOptions = TrimOptions.Trim,
            MissingFieldFound = null,
            BadDataFound = null
        };

        using var csv = new CsvReader(reader, configuration);

        if (!csv.Read())
        {
            return [];
        }

        csv.ReadHeader();
        var headers = (csv.HeaderRecord ?? [])
            .Select((header, index) => (Index: index, Value: header));

        var map = MapHeaders(headers);
        EnsureRequiredHeaders(map);

        var rows = new List<ContactImportRawRow>();

        while (csv.Read())
        {
            rows.Add(new ContactImportRawRow(
                csv.Parser.Row,
                GetCsvValue(csv, map, "names"),
                GetCsvValue(csv, map, "surnames"),
                GetCsvValue(csv, map, "documentType"),
                GetCsvValue(csv, map, "documentNumber"),
                GetCsvValue(csv, map, "phones"),
                GetCsvValue(csv, map, "emails"),
                GetCsvValue(csv, map, "type")));
        }

        return rows;
    }

    private static async Task<IReadOnlyList<ContactImportRawRow>> ReadExcelAsync(
        Stream content,
        CancellationToken cancellationToken)
    {
        // ClosedXML lee de forma síncrona; el stream del navegador no lo permite.
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        buffer.Position = 0;

        using var workbook = new XLWorkbook(buffer);
        var worksheet = workbook.Worksheets.FirstOrDefault();

        if (worksheet is null || worksheet.LastRowUsed() is null)
        {
            return [];
        }

        var headers = worksheet.Row(1)
            .CellsUsed()
            .Select(cell => (Index: cell.Address.ColumnNumber, Value: cell.GetString()));

        var map = MapHeaders(headers);
        EnsureRequiredHeaders(map);

        var rows = new List<ContactImportRawRow>();
        var lastRow = worksheet.LastRowUsed()!.RowNumber();

        for (var rowNumber = 2; rowNumber <= lastRow; rowNumber++)
        {
            rows.Add(new ContactImportRawRow(
                rowNumber,
                GetExcelValue(worksheet, rowNumber, map, "names"),
                GetExcelValue(worksheet, rowNumber, map, "surnames"),
                GetExcelValue(worksheet, rowNumber, map, "documentType"),
                GetExcelValue(worksheet, rowNumber, map, "documentNumber"),
                GetExcelValue(worksheet, rowNumber, map, "phones"),
                GetExcelValue(worksheet, rowNumber, map, "emails"),
                GetExcelValue(worksheet, rowNumber, map, "type")));
        }

        return rows;
    }

    private static Dictionary<string, int> MapHeaders(IEnumerable<(int Index, string Value)> headers)
    {
        var map = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var (index, value) in headers)
        {
            var normalized = NormalizeHeader(value);

            if (HeaderAliases.TryGetValue(normalized, out var key) && !map.ContainsKey(key))
            {
                map[key] = index;
            }
        }

        return map;
    }

    private static void EnsureRequiredHeaders(IReadOnlyDictionary<string, int> map)
    {
        var missing = RequiredHeaders
            .Where(header => !map.ContainsKey(header.Key))
            .Select(header => header.Label)
            .ToList();

        if (missing.Count > 0)
        {
            throw new InvalidOperationException(
                $"El archivo no contiene las columnas obligatorias: {string.Join(", ", missing)}.");
        }
    }

    private static string? GetCsvValue(CsvReader csv, IReadOnlyDictionary<string, int> map, string key)
    {
        if (!map.TryGetValue(key, out var index))
        {
            return null;
        }

        try
        {
            var value = csv.GetField(index);
            return string.IsNullOrWhiteSpace(value) ? null : value;
        }
        catch (CsvHelper.MissingFieldException)
        {
            return null;
        }
    }

    private static string? GetExcelValue(
        IXLWorksheet worksheet,
        int rowNumber,
        IReadOnlyDictionary<string, int> map,
        string key)
    {
        if (!map.TryGetValue(key, out var columnNumber))
        {
            return null;
        }

        var value = worksheet.Cell(rowNumber, columnNumber).GetString();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static char DetectDelimiter(MemoryStream buffer)
    {
        buffer.Position = 0;

        using var reader = new StreamReader(
            buffer,
            Encoding.UTF8,
            detectEncodingFromByteOrderMarks: true,
            leaveOpen: true);

        var headerLine = reader.ReadLine() ?? string.Empty;
        buffer.Position = 0;

        var candidates = new[] { ',', ';', '\t' };

        return candidates
            .OrderByDescending(candidate => headerLine.Count(character => character == candidate))
            .First();
    }

    private static string NormalizeHeader(string value)
    {
        var decomposed = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark
                && char.IsLetterOrDigit(character))
            {
                builder.Append(character);
            }
        }

        return builder.ToString();
    }
}
