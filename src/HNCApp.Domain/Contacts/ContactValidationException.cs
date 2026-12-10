namespace HNCApp.Domain.Contacts;

public sealed class ContactValidationException(string message) : Exception(message);
