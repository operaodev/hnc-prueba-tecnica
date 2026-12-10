using HNCApp.Application.Contacts.Models;

namespace HNCApp.Application.Contacts.Import;

public sealed record ContactImportAddItem(
    ContactImportRow Row,
    UploadContactPhotoRequest? Photo = null);
