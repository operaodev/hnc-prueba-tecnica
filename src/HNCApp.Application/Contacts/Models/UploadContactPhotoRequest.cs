namespace HNCApp.Application.Contacts.Models;

public sealed class UploadContactPhotoRequest
{
    public Stream Content { get; set; } = Stream.Null;

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long Length { get; set; }
}
