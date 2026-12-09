namespace HNCApp.Application.Common.Exceptions;

public sealed class ValidationException(string message) : Exception(message);
