using HNCApp.Application.Abstractions;
using HNCApp.Application.Common.Exceptions;
using HNCApp.Application.Contacts;
using HNCApp.Application.Contacts.Models;
using HNCApp.Application.Users.Models;
using HNCApp.Domain.Contacts;
using HNCApp.Domain.Users;

namespace HNCApp.Application.Tests.Contacts;

public sealed class ContactPhotoServiceTests
{
    private const string PhotoUrl = "https://res.cloudinary.com/demo/image/upload/foto.jpg";

    private static readonly Guid ActorId = Guid.NewGuid();

    [Theory]
    [InlineData(UserRoles.Administrator)]
    [InlineData(UserRoles.Supervisor)]
    [InlineData(UserRoles.Employee)]
    public async Task Known_roles_can_upload_photo(string role)
    {
        var storage = new FakePhotoStorage();
        var service = CreateService(role, storage);

        var url = await service.UploadPhotoAsync(NewRequest("foto.jpg", "image/jpeg"));

        Assert.Equal(PhotoUrl, url);
        Assert.True(storage.Called);
        Assert.Equal("foto.jpg", storage.FileName);
        Assert.Equal("image/jpeg", storage.ContentType);
    }

    [Fact]
    public async Task Unknown_role_cannot_upload_photo()
    {
        var storage = new FakePhotoStorage();
        var service = CreateService("Desconocido", storage);

        await Assert.ThrowsAsync<ContactPolicyException>(
            () => service.UploadPhotoAsync(NewRequest("foto.jpg", "image/jpeg")));

        Assert.False(storage.Called);
    }

    [Theory]
    [InlineData("foto.jpg", "image/jpeg")]
    [InlineData("foto.JPEG", "image/jpeg")]
    [InlineData("foto.png", "image/png")]
    [InlineData("foto.webp", "image/webp")]
    public async Task Accepts_allowed_file_types(string fileName, string contentType)
    {
        var storage = new FakePhotoStorage();
        var service = CreateService(UserRoles.Employee, storage);

        await service.UploadPhotoAsync(NewRequest(fileName, contentType));

        Assert.True(storage.Called);
    }

    [Fact]
    public async Task Rejects_empty_file()
    {
        var service = CreateService(UserRoles.Employee, new FakePhotoStorage());
        var request = NewRequest("foto.jpg", "image/jpeg");
        request.Length = 0;

        await Assert.ThrowsAsync<ValidationException>(() => service.UploadPhotoAsync(request));
    }

    [Fact]
    public async Task Rejects_file_over_five_megabytes()
    {
        var service = CreateService(UserRoles.Employee, new FakePhotoStorage());
        var request = NewRequest("foto.jpg", "image/jpeg");
        request.Length = ContactPhotoService.MaxFileSizeBytes + 1;

        await Assert.ThrowsAsync<ValidationException>(() => service.UploadPhotoAsync(request));
    }

    [Theory]
    [InlineData("documento.pdf", "application/pdf")]
    [InlineData("programa.exe", "application/octet-stream")]
    [InlineData("foto.gif", "image/gif")]
    [InlineData("foto", "image/jpeg")]
    public async Task Rejects_unsupported_file_types(string fileName, string contentType)
    {
        var service = CreateService(UserRoles.Employee, new FakePhotoStorage());

        await Assert.ThrowsAsync<ValidationException>(
            () => service.UploadPhotoAsync(NewRequest(fileName, contentType)));
    }

    [Fact]
    public async Task Rejects_content_type_that_does_not_match_extension()
    {
        var service = CreateService(UserRoles.Employee, new FakePhotoStorage());

        await Assert.ThrowsAsync<ValidationException>(
            () => service.UploadPhotoAsync(NewRequest("foto.png", "image/jpeg")));
    }

    private static ContactPhotoService CreateService(string role, IContactPhotoStorage storage)
    {
        var actor = new CurrentUserInfo(ActorId, "Actor", "actor@example.com", [role]);
        return new ContactPhotoService(storage, new FakeCurrentUser(actor));
    }

    private static UploadContactPhotoRequest NewRequest(string fileName, string contentType)
    {
        var content = new MemoryStream(new byte[16]);

        return new UploadContactPhotoRequest
        {
            Content = content,
            FileName = fileName,
            ContentType = contentType,
            Length = content.Length
        };
    }

    private sealed class FakeCurrentUser(CurrentUserInfo info) : ICurrentUser
    {
        public Task<CurrentUserInfo> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(info);
    }

    private sealed class FakePhotoStorage : IContactPhotoStorage
    {
        public bool Called { get; private set; }

        public string? FileName { get; private set; }

        public string? ContentType { get; private set; }

        public Task<string> UploadAsync(
            Stream content,
            string fileName,
            string contentType,
            CancellationToken cancellationToken = default)
        {
            Called = true;
            FileName = fileName;
            ContentType = contentType;
            return Task.FromResult(PhotoUrl);
        }
    }
}
