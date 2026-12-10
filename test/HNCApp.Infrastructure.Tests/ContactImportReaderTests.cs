using System.Text;
using ClosedXML.Excel;
using HNCApp.Application.Contacts.Import;
using HNCApp.Infrastructure.Import;

namespace HNCApp.Infrastructure.Tests;

public sealed class ContactImportReaderTests
{
    private readonly ContactImportReader _reader = new();

    [Fact]
    public async Task Reads_csv_with_accents_aliases_and_semicolon_delimiter()
    {
        const string csv = """
            Nombres;Apellidos;Tipo Documento;Número Documento;Teléfonos;Correos;Tipo;FotoUrl
            Ana;Pérez;DNI;12345678;+51987654321;ana@example.com;Cliente;
            Luis;Torres;CE;AB1234567;+51912345678;luis@example.com;Proveedor;https://example.com/luis.jpg
            """;

        var rows = await _reader.ReadAsync(ToStream(csv), ContactImportFormat.Csv);

        Assert.Equal(2, rows.Count);
        Assert.Equal(2, rows[0].RowNumber);
        Assert.Equal("Ana", rows[0].Names);
        Assert.Equal("Pérez", rows[0].Surnames);
        Assert.Equal("DNI", rows[0].DocumentType);
        Assert.Equal("12345678", rows[0].DocumentNumber);
        Assert.Equal("+51987654321", rows[0].Phones);
        Assert.Equal("ana@example.com", rows[0].Emails);
        Assert.Equal("Cliente", rows[0].Type);
        Assert.Equal(3, rows[1].RowNumber);
        Assert.Equal("AB1234567", rows[1].DocumentNumber);
    }

    [Fact]
    public async Task Reads_csv_with_quoted_comma_values()
    {
        const string csv = """
            Nombres,Apellidos,TipoDocumento,NumeroDocumento,Telefonos,Correos,Tipo,FotoUrl
            Ana,Pérez,DNI,12345678,"+51987654321,+12025550123","ana@example.com,otra@example.com",Cliente,
            """;

        var rows = await _reader.ReadAsync(ToStream(csv), ContactImportFormat.Csv);

        var row = Assert.Single(rows);
        Assert.Equal("+51987654321,+12025550123", row.Phones);
        Assert.Equal("ana@example.com,otra@example.com", row.Emails);
    }

    [Fact]
    public async Task Reads_excel_first_worksheet()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Contactos");
        var headers = new[]
        {
            "Nombres", "Apellidos", "TipoDocumento", "NumeroDocumento",
            "Telefonos", "Correos", "Tipo"
        };

        for (var index = 0; index < headers.Length; index++)
        {
            sheet.Cell(1, index + 1).Value = headers[index];
        }

        sheet.Cell(2, 1).Value = "Ana";
        sheet.Cell(2, 2).Value = "Pérez";
        sheet.Cell(2, 3).Value = "DNI";
        sheet.Cell(2, 4).Value = "12345678";
        sheet.Cell(2, 5).Value = "+51987654321";
        sheet.Cell(2, 6).Value = "ana@example.com";
        sheet.Cell(2, 7).Value = "Cliente";

        sheet.Cell(3, 1).Value = "Luis";
        sheet.Cell(3, 2).Value = "Torres";
        sheet.Cell(3, 3).Value = "CE";
        sheet.Cell(3, 4).Value = "AB1234567";
        sheet.Cell(3, 5).Value = "+51912345678";
        sheet.Cell(3, 6).Value = "luis@example.com";
        sheet.Cell(3, 7).Value = "Proveedor";

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        var rows = await _reader.ReadAsync(stream, ContactImportFormat.Excel);

        Assert.Equal(2, rows.Count);
        Assert.Equal(2, rows[0].RowNumber);
        Assert.Equal("Ana", rows[0].Names);
        Assert.Equal("+51987654321", rows[0].Phones);
        Assert.Equal(3, rows[1].RowNumber);
        Assert.Equal("AB1234567", rows[1].DocumentNumber);
        Assert.Equal("Proveedor", rows[1].Type);
    }

    [Fact]
    public async Task Header_only_csv_returns_no_rows()
    {
        const string csv = """
            Nombres,Apellidos,TipoDocumento,NumeroDocumento,Telefonos,Correos,Tipo,FotoUrl
            """;

        var rows = await _reader.ReadAsync(ToStream(csv), ContactImportFormat.Csv);

        Assert.Empty(rows);
    }

    [Fact]
    public async Task Missing_required_header_throws_a_clear_error()
    {
        const string csv = """
            Nombres,Apellidos,TipoDocumento,NumeroDocumento,Telefonos,Tipo,FotoUrl
            Ana,Pérez,DNI,12345678,+51987654321,Cliente,
            """;

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _reader.ReadAsync(ToStream(csv), ContactImportFormat.Csv));

        Assert.Contains("Correos", exception.Message);
    }

    [Fact]
    public async Task Unknown_format_is_rejected()
    {
        await Assert.ThrowsAsync<NotSupportedException>(
            () => _reader.ReadAsync(ToStream(""), (ContactImportFormat)99));
    }

    [Fact]
    public async Task Reads_prepared_csv_sample()
    {
        var rows = await ReadFixtureAsync("contactos-ejemplo.csv", ContactImportFormat.Csv);

        Assert.Equal(9, rows.Count);
        Assert.Equal(2, rows[0].RowNumber);
        Assert.Equal("Ana", rows[0].Names);
        Assert.Equal("12345678", rows[0].DocumentNumber);
    }

    [Fact]
    public async Task Reads_prepared_excel_sample()
    {
        var rows = await ReadFixtureAsync("contactos-ejemplo.xlsx", ContactImportFormat.Excel);

        Assert.Equal(9, rows.Count);
        Assert.Equal(2, rows[0].RowNumber);
        Assert.Equal("Ana", rows[0].Names);
        Assert.Equal("+51987654321;+12025550123", rows[0].Phones);
    }

    [Fact]
    public async Task Excel_stream_without_synchronous_reads_is_supported()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "contactos-ejemplo.xlsx");
        Assert.True(File.Exists(path), $"No se encontró la planilla: {path}");

        await using var file = File.OpenRead(path);
        using var browserLike = new AsyncOnlyStream(file);

        var rows = await _reader.ReadAsync(browserLike, ContactImportFormat.Excel);

        Assert.Equal(9, rows.Count);
        Assert.Equal("Ana", rows[0].Names);
    }

    private async Task<IReadOnlyList<ContactImportRawRow>> ReadFixtureAsync(
        string fileName,
        ContactImportFormat format)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", fileName);
        Assert.True(File.Exists(path), $"No se encontró la planilla: {path}");

        await using var stream = File.OpenRead(path);
        return await _reader.ReadAsync(stream, format);
    }

    private static MemoryStream ToStream(string value)
    {
        return new MemoryStream(Encoding.UTF8.GetBytes(value));
    }

    /// <summary>
    /// Simula el stream que entrega el navegador: solo permite lecturas asíncronas.
    /// </summary>
    private sealed class AsyncOnlyStream(Stream inner) : Stream
    {
        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count)
            => throw new NotSupportedException("Synchronous reads are not supported.");

        public override int Read(Span<byte> buffer)
            => throw new NotSupportedException("Synchronous reads are not supported.");

        public override int ReadByte()
            => throw new NotSupportedException("Synchronous reads are not supported.");

        public override ValueTask<int> ReadAsync(
            Memory<byte> buffer,
            CancellationToken cancellationToken = default)
            => inner.ReadAsync(buffer, cancellationToken);

        public override Task<int> ReadAsync(
            byte[] buffer,
            int offset,
            int count,
            CancellationToken cancellationToken)
            => inner.ReadAsync(buffer, offset, count, cancellationToken);

        public override long Seek(long offset, SeekOrigin origin)
            => throw new NotSupportedException();

        public override void SetLength(long value)
            => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count)
            => throw new NotSupportedException();
    }
}
