using HNCApp.Application.Abstractions;
using HNCApp.Application.Common.Exceptions;
using HNCApp.Application.Contacts;
using HNCApp.Application.Contacts.Import;
using HNCApp.Application.Contacts.Models;
using HNCApp.Application.Users.Models;
using HNCApp.Domain.Contacts;
using HNCApp.Domain.Users;

namespace HNCApp.Application.Tests.Contacts;

public sealed class ContactImportServiceTests
{
    [Fact]
    public async Task Valid_dni_row_is_complete_and_normalized()
    {
        var reader = new FakeReader(Raw(
            phones: "+51987654321; +12025550123",
            emails: "ANA@EXAMPLE.COM; otra@example.com"));
        var service = CreateService(reader);

        var rows = await service.ImportAsync(Stream.Null, ContactImportFormat.Csv);

        var row = Assert.Single(rows);
        Assert.Equal(ContactImportStatus.Valid, row.Status);
        Assert.Empty(row.Errors);
        Assert.Equal("Ana", row.Names);
        Assert.Equal("Pérez", row.Surnames);
        Assert.Equal(DocumentType.Dni, row.DocumentType);
        Assert.Equal("12345678", row.DocumentNumber);
        Assert.Equal(["+51987654321", "+12025550123"], row.Phones);
        Assert.Equal(["ana@example.com", "otra@example.com"], row.Emails);
        Assert.Equal(ContactType.Client, row.Type);
    }

    [Fact]
    public async Task Valid_foreigner_card_is_normalized_to_uppercase()
    {
        var reader = new FakeReader(Raw(
            documentType: "Carnet de Extranjería",
            documentNumber: "ab1234567"));
        var service = CreateService(reader);

        var row = Assert.Single(await service.ImportAsync(Stream.Null, ContactImportFormat.Excel));

        Assert.Equal(ContactImportStatus.Valid, row.Status);
        Assert.Equal(DocumentType.ForeignerCard, row.DocumentType);
        Assert.Equal("AB1234567", row.DocumentNumber);
    }

    [Fact]
    public async Task Multiple_values_accept_semicolon_pipe_and_comma()
    {
        var reader = new FakeReader(Raw(
            phones: "+51987654321 | +12025550123",
            emails: "ana@example.com, otra@example.com"));
        var service = CreateService(reader);

        var row = Assert.Single(await service.ImportAsync(Stream.Null, ContactImportFormat.Csv));

        Assert.Equal(ContactImportStatus.Valid, row.Status);
        Assert.Equal(2, row.Phones.Count);
        Assert.Equal(2, row.Emails.Count);
    }

    [Fact]
    public async Task Supplier_is_valid()
    {
        var reader = new FakeReader(Raw(type: "Proveedor"));
        var service = CreateService(reader);

        var row = Assert.Single(await service.ImportAsync(Stream.Null, ContactImportFormat.Csv));

        Assert.Equal(ContactImportStatus.Valid, row.Status);
        Assert.Equal(ContactType.Supplier, row.Type);
    }

    [Fact]
    public async Task Empty_rows_are_skipped()
    {
        var reader = new FakeReader(
            new ContactImportRawRow(2, null, null, null, null, null, null, null),
            new ContactImportRawRow(3, "   ", "  ", " ", " ", " ", " ", " "),
            Raw(rowNumber: 4));
        var service = CreateService(reader);

        var rows = await service.ImportAsync(Stream.Null, ContactImportFormat.Csv);

        var row = Assert.Single(rows);
        Assert.Equal(4, row.RowNumber);
    }

    [Fact]
    public async Task Empty_file_returns_no_rows()
    {
        var service = CreateService(new FakeReader());

        var rows = await service.ImportAsync(Stream.Null, ContactImportFormat.Csv);

        Assert.Empty(rows);
    }

    [Fact]
    public async Task Reader_receives_requested_format_and_row_numbers_are_preserved()
    {
        var reader = new FakeReader(Raw(rowNumber: 17));
        var service = CreateService(reader);

        var row = Assert.Single(await service.ImportAsync(Stream.Null, ContactImportFormat.Excel));

        Assert.Equal(ContactImportFormat.Excel, reader.LastFormat);
        Assert.Equal(17, row.RowNumber);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task Missing_or_blank_names_mark_row_incomplete(string? names)
    {
        var reader = new FakeReader(Raw(names: names));
        var service = CreateService(reader);

        var row = Assert.Single(await service.ImportAsync(Stream.Null, ContactImportFormat.Csv));

        Assert.Equal(ContactImportStatus.Incomplete, row.Status);
        Assert.Contains(row.Errors, error => error.StartsWith("Ingresá el nombre."));
    }

    [Fact]
    public async Task Missing_document_type_marks_row_incomplete()
    {
        var reader = new FakeReader(Raw(documentType: null));
        var service = CreateService(reader);

        var row = Assert.Single(await service.ImportAsync(Stream.Null, ContactImportFormat.Csv));

        Assert.Equal(ContactImportStatus.Incomplete, row.Status);
        Assert.Null(row.DocumentType);
        Assert.Contains(row.Errors, error => error.Contains("tipo de documento"));
    }

    [Theory]
    [InlineData("1234ABCD")]
    [InlineData("1234567")]
    public async Task Invalid_dni_marks_row_incomplete(string documentNumber)
    {
        var reader = new FakeReader(Raw(documentNumber: documentNumber));
        var service = CreateService(reader);

        var row = Assert.Single(await service.ImportAsync(Stream.Null, ContactImportFormat.Csv));

        Assert.Equal(ContactImportStatus.Incomplete, row.Status);
        Assert.Contains(row.Errors, error => error.Contains("DNI"));
    }

    [Fact]
    public async Task Invalid_foreigner_card_marks_row_incomplete()
    {
        var reader = new FakeReader(Raw(documentType: "CE", documentNumber: "AB12"));
        var service = CreateService(reader);

        var row = Assert.Single(await service.ImportAsync(Stream.Null, ContactImportFormat.Csv));

        Assert.Equal(ContactImportStatus.Incomplete, row.Status);
        Assert.Contains(row.Errors, error => error.Contains("carnet de extranjería"));
    }

    [Fact]
    public async Task Missing_channels_mark_row_incomplete()
    {
        var reader = new FakeReader(Raw(phones: null, emails: " "));
        var service = CreateService(reader);

        var row = Assert.Single(await service.ImportAsync(Stream.Null, ContactImportFormat.Csv));

        Assert.Equal(ContactImportStatus.Incomplete, row.Status);
        Assert.Contains(row.Errors, error => error.Contains("al menos un teléfono o un correo"));
    }

    [Fact]
    public async Task Invalid_phone_keeps_valid_ones_and_marks_row_incomplete()
    {
        var reader = new FakeReader(Raw(phones: "+51987654321; ABC"));
        var service = CreateService(reader);

        var row = Assert.Single(await service.ImportAsync(Stream.Null, ContactImportFormat.Csv));

        Assert.Equal(ContactImportStatus.Incomplete, row.Status);
        Assert.Equal(["+51987654321"], row.Phones);
        Assert.Contains(row.Errors, error => error.Contains("ABC"));
    }

    [Fact]
    public async Task Invalid_email_marks_row_incomplete()
    {
        var reader = new FakeReader(Raw(emails: "no-es-email"));
        var service = CreateService(reader);

        var row = Assert.Single(await service.ImportAsync(Stream.Null, ContactImportFormat.Csv));

        Assert.Equal(ContactImportStatus.Incomplete, row.Status);
        Assert.Empty(row.Emails);
        Assert.Contains(row.Errors, error => error.Contains("no-es-email"));
    }

    [Fact]
    public async Task Duplicate_phones_mark_row_incomplete()
    {
        var reader = new FakeReader(Raw(phones: "+51987654321; +51987654321"));
        var service = CreateService(reader);

        var row = Assert.Single(await service.ImportAsync(Stream.Null, ContactImportFormat.Csv));

        Assert.Equal(ContactImportStatus.Incomplete, row.Status);
        Assert.Single(row.Phones);
        Assert.Contains(row.Errors, error => error.Contains("repetidos"));
    }

    [Fact]
    public async Task Duplicate_emails_mark_row_incomplete()
    {
        var reader = new FakeReader(Raw(emails: "ana@example.com; ANA@EXAMPLE.COM"));
        var service = CreateService(reader);

        var row = Assert.Single(await service.ImportAsync(Stream.Null, ContactImportFormat.Csv));

        Assert.Equal(ContactImportStatus.Incomplete, row.Status);
        Assert.Single(row.Emails);
        Assert.Contains(row.Errors, error => error.Contains("repetidos"));
    }

    [Fact]
    public async Task Invalid_type_marks_row_incomplete()
    {
        var reader = new FakeReader(Raw(type: "Otro"));
        var service = CreateService(reader);

        var row = Assert.Single(await service.ImportAsync(Stream.Null, ContactImportFormat.Csv));

        Assert.Equal(ContactImportStatus.Incomplete, row.Status);
        Assert.Null(row.Type);
        Assert.Contains(row.Errors, error => error.Contains("cliente o proveedor"));
    }

    [Fact]
    public async Task Existing_document_marks_row_incomplete()
    {
        var existing = ContactDocument.Create(DocumentType.Dni, "12345678");
        var service = CreateService(new FakeReader(Raw()), existing);

        var row = Assert.Single(await service.ImportAsync(Stream.Null, ContactImportFormat.Csv));

        Assert.Equal(ContactImportStatus.Incomplete, row.Status);
        Assert.Contains(row.Errors, error => error.Contains("Ya existe"));
    }

    [Fact]
    public async Task Duplicate_document_inside_file_marks_second_row_incomplete()
    {
        var service = CreateService(new FakeReader(
            Raw(rowNumber: 2),
            Raw(rowNumber: 3, emails: "otra@example.com")));

        var rows = await service.ImportAsync(Stream.Null, ContactImportFormat.Csv);

        Assert.Equal(2, rows.Count);
        Assert.Equal(ContactImportStatus.Valid, rows[0].Status);
        Assert.Equal(ContactImportStatus.Incomplete, rows[1].Status);
        Assert.Contains(rows[1].Errors, error => error.Contains("repetido en la planilla"));
    }

    [Theory]
    [InlineData("Carnet de Extranjeria")]
    [InlineData("CARNET DE EXTRANJERÍA")]
    [InlineData("ce")]
    public async Task Foreigner_card_type_accepts_case_and_accents(string documentType)
    {
        var service = CreateService(new FakeReader(Raw(
            documentType: documentType,
            documentNumber: "ab1234567")));

        var row = Assert.Single(await service.ImportAsync(Stream.Null, ContactImportFormat.Csv));

        Assert.Equal(ContactImportStatus.Valid, row.Status);
        Assert.Equal(DocumentType.ForeignerCard, row.DocumentType);
        Assert.Equal("AB1234567", row.DocumentNumber);
    }

    [Theory]
    [InlineData("Pérez")]
    [InlineData("Perez")]
    public async Task Names_accept_accented_and_unaccented_text(string surnames)
    {
        var service = CreateService(new FakeReader(Raw(surnames: surnames)));

        var row = Assert.Single(await service.ImportAsync(Stream.Null, ContactImportFormat.Csv));

        Assert.Equal(ContactImportStatus.Valid, row.Status);
        Assert.Equal(surnames, row.Surnames);
    }

    [Theory]
    [InlineData("cliente")]
    [InlineData("CLIENTE")]
    [InlineData("proveedor")]
    [InlineData("PROVEEDOR")]
    public async Task Contact_type_accepts_case_variants(string type)
    {
        var service = CreateService(new FakeReader(Raw(type: type)));

        var row = Assert.Single(await service.ImportAsync(Stream.Null, ContactImportFormat.Csv));

        Assert.Equal(ContactImportStatus.Valid, row.Status);
        Assert.NotNull(row.Type);
    }

    [Fact]
    public async Task Accepts_multiple_phones_and_emails()
    {
        var service = CreateService(new FakeReader(Raw(
            phones: "+51987654321; +12025550123 | +51912345678",
            emails: "ana@example.com; otra@example.com, tercera@example.com")));

        var row = Assert.Single(await service.ImportAsync(Stream.Null, ContactImportFormat.Csv));

        Assert.Equal(ContactImportStatus.Valid, row.Status);
        Assert.Equal(3, row.Phones.Count);
        Assert.Equal(3, row.Emails.Count);
    }

    [Fact]
    public async Task Preview_preserves_raw_values_and_validation()
    {
        var service = CreateService(new FakeReader(Raw(names: null)));

        var preview = await service.PreviewAsync(Stream.Null, ContactImportFormat.Csv);

        var item = Assert.Single(preview);
        Assert.Null(item.Raw.Names);
        Assert.Equal(ContactImportStatus.Incomplete, item.Validated.Status);
        Assert.Contains(item.Validated.Errors, error => error.StartsWith("Ingresá el nombre."));
    }

    [Fact]
    public async Task ValidateAsync_revalidates_edited_rows()
    {
        var service = CreateService(new FakeReader(Raw(names: null, surnames: null)));
        var raw = Raw(names: null, surnames: null);

        var before = Assert.Single(await service.ValidateAsync([raw]));
        Assert.Equal(ContactImportStatus.Incomplete, before.Status);

        var edited = raw with { Names = "Ana", Surnames = "Pérez" };
        var after = Assert.Single(await service.ValidateAsync([edited]));

        Assert.Equal(ContactImportStatus.Valid, after.Status);
        Assert.Empty(after.Errors);
    }

    [Fact]
    public async Task ContactExistsAsync_checks_document_type_and_number()
    {
        var existing = ContactDocument.Create(DocumentType.Dni, "12345678");
        var service = CreateService(new FakeReader(), existing);

        Assert.True(await service.ContactExistsAsync(DocumentType.Dni, "12345678"));
        Assert.False(await service.ContactExistsAsync(DocumentType.Dni, "87654321"));
        Assert.False(await service.ContactExistsAsync(DocumentType.ForeignerCard, "AB1234567"));
    }

    [Fact]
    public async Task ContactExistsAsync_rejects_invalid_document()
    {
        var service = CreateService(new FakeReader());

        await Assert.ThrowsAsync<ContactValidationException>(
            () => service.ContactExistsAsync(DocumentType.Dni, "123"));
    }

    [Fact]
    public void TryGetFormat_detects_supported_extensions()
    {
        Assert.True(ContactImportService.TryGetFormat("contactos.csv", out var csv));
        Assert.Equal(ContactImportFormat.Csv, csv);

        Assert.True(ContactImportService.TryGetFormat("CONTACTOS.XLSX", out var xlsx));
        Assert.Equal(ContactImportFormat.Excel, xlsx);

        Assert.False(ContactImportService.TryGetFormat("contactos.xls", out _));
        Assert.False(ContactImportService.TryGetFormat(null, out _));
    }

    [Fact]
    public async Task PreviewFileAsync_rejects_file_over_ten_megabytes()
    {
        var service = CreateService(new FakeReader(Raw()));

        await Assert.ThrowsAsync<ValidationException>(
            () => service.PreviewFileAsync(
                Stream.Null,
                "contactos.csv",
                ContactImportService.MaxFileSizeBytes + 1));
    }

    [Fact]
    public async Task PreviewFileAsync_rejects_unknown_extension()
    {
        var service = CreateService(new FakeReader(Raw()));

        await Assert.ThrowsAsync<ValidationException>(
            () => service.PreviewFileAsync(Stream.Null, "contactos.xls", 10));
    }

    [Fact]
    public async Task PreviewFileAsync_uses_extension_to_pick_format()
    {
        var reader = new FakeReader(Raw());
        var service = CreateService(reader);

        await service.PreviewFileAsync(Stream.Null, "contactos.XLSX", 10);

        Assert.Equal(ContactImportFormat.Excel, reader.LastFormat);
    }

    [Fact]
    public async Task AddAsync_creates_contact_and_uploads_photo()
    {
        var repository = new FakeContactRepository();
        var storage = new FakePhotoStorage();
        var service = CreateService(new FakeReader(), repository, storage);

        using var photo = new MemoryStream(new byte[16]);
        var id = await service.AddAsync(
            ValidRow(),
            new UploadContactPhotoRequest
            {
                Content = photo,
                FileName = "foto.jpg",
                ContentType = "image/jpeg",
                Length = photo.Length
            });

        var contact = Assert.Single(repository.Contacts);
        Assert.Equal(id, contact.Id);
        Assert.Equal(FakePhotoStorage.PhotoUrl, contact.PhotoUrl);
        Assert.True(storage.Called);
    }

    [Fact]
    public async Task AddAsync_rejects_incomplete_row()
    {
        var service = CreateService(new FakeReader());

        await Assert.ThrowsAsync<ValidationException>(
            () => service.AddAsync(Row(ContactImportStatus.Incomplete)));
    }

    [Fact]
    public async Task AddAllAsync_adds_valid_rows_and_reports_failures()
    {
        var repository = new FakeContactRepository();
        var service = CreateService(new FakeReader(), repository);

        var result = await service.AddAllAsync(
        [
            new ContactImportAddItem(ValidRow()),
            new ContactImportAddItem(Row(ContactImportStatus.Incomplete, rowNumber: 3))
        ]);

        Assert.Equal([2], result.AddedRowNumbers);
        Assert.Single(repository.Contacts);
        var error = Assert.Single(result.Errors);
        Assert.Equal(3, error.RowNumber);
        Assert.Contains("todavía tiene datos para revisar", error.Message);
    }

    [Fact]
    public async Task AddAllAsync_persists_each_valid_row()
    {
        var repository = new FakeContactRepository();
        var service = CreateService(new FakeReader(), repository);

        var result = await service.AddAllAsync(
        [
            new ContactImportAddItem(ValidRow(rowNumber: 2, documentNumber: "11111111")),
            new ContactImportAddItem(ValidRow(rowNumber: 3, documentNumber: "22222222"))
        ]);

        Assert.Equal([2, 3], result.AddedRowNumbers);
        Assert.Empty(result.Errors);
        Assert.Equal(2, repository.Contacts.Count);
    }

    private static ContactImportService CreateService(
        FakeReader reader,
        params ContactDocument[] existingDocuments)
    {
        return CreateService(reader, new FakeContactRepository(existingDocuments), new FakePhotoStorage());
    }

    private static ContactImportService CreateService(
        FakeReader reader,
        FakeContactRepository repository,
        FakePhotoStorage? storage = null)
    {
        var currentUser = new FakeCurrentUser(new CurrentUserInfo(
            Guid.NewGuid(),
            "Admin",
            "admin@hnc.local",
            [UserRoles.Administrator]));

        return new ContactImportService(
            reader,
            repository,
            new ContactService(repository, currentUser),
            new ContactPhotoService(storage ?? new FakePhotoStorage(), currentUser));
    }

    private static ContactImportRow ValidRow(
        int rowNumber = 2,
        string documentNumber = "12345678")
    {
        return new ContactImportRow(
            rowNumber,
            "Ana",
            "Pérez",
            DocumentType.Dni,
            documentNumber,
            ["+51987654321"],
            ["ana@example.com"],
            ContactType.Client,
            ContactImportStatus.Valid,
            []);
    }

    private static ContactImportRow Row(
        ContactImportStatus status,
        int rowNumber = 2)
    {
        return new ContactImportRow(
            rowNumber,
            "Ana",
            "Pérez",
            DocumentType.Dni,
            "12345678",
            ["+51987654321"],
            ["ana@example.com"],
            ContactType.Client,
            status,
            status == ContactImportStatus.Valid ? [] : ["Ingresá el nombre."]);
    }

    private static ContactImportRawRow Raw(
        int rowNumber = 2,
        string? names = "Ana",
        string? surnames = "Pérez",
        string? documentType = "DNI",
        string? documentNumber = "12345678",
        string? phones = "+51987654321",
        string? emails = "ana@example.com",
        string? type = "Cliente")
    {
        return new ContactImportRawRow(
            rowNumber,
            names,
            surnames,
            documentType,
            documentNumber,
            phones,
            emails,
            type);
    }

    private sealed class FakeContactRepository(params ContactDocument[] existingDocuments) : IContactRepository
    {
        private readonly HashSet<ContactDocument> _existing = [.. existingDocuments];

        public IReadOnlyList<Contact> Contacts => _contacts;

        private readonly List<Contact> _contacts = [];

        public Task<bool> ExistsByDocumentAsync(
            ContactDocument document,
            Guid? excludeContactId = null,
            CancellationToken cancellationToken = default)
        {
            var exists = _existing.Contains(document)
                         || _contacts.Any(contact =>
                             contact.Document == document
                             && (excludeContactId is null || contact.Id != excludeContactId));

            return Task.FromResult(exists);
        }

        public Task<Contact?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_contacts.SingleOrDefault(contact => contact.Id == id));

        public Task<IReadOnlyList<Contact>> ListAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Contact>>(_contacts);

        public Task AddAsync(Contact contact, CancellationToken cancellationToken = default)
        {
            _contacts.Add(contact);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Contact contact, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task DeleteAsync(Contact contact, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private sealed class FakePhotoStorage : IContactPhotoStorage
    {
        public const string PhotoUrl = "https://example.com/foto.jpg";

        public bool Called { get; private set; }

        public Task<string> UploadAsync(
            Stream content,
            string fileName,
            string contentType,
            CancellationToken cancellationToken = default)
        {
            Called = true;
            return Task.FromResult(PhotoUrl);
        }
    }

    private sealed class FakeCurrentUser(CurrentUserInfo info) : ICurrentUser
    {
        public Task<CurrentUserInfo> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(info);
    }

    private sealed class FakeReader(params ContactImportRawRow[] rows) : IContactImportReader
    {
        public ContactImportFormat? LastFormat { get; private set; }

        public Task<IReadOnlyList<ContactImportRawRow>> ReadAsync(
            Stream content,
            ContactImportFormat format,
            CancellationToken cancellationToken = default)
        {
            LastFormat = format;
            return Task.FromResult<IReadOnlyList<ContactImportRawRow>>(rows);
        }
    }
}
