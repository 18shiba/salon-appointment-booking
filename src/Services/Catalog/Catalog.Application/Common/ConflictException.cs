namespace Catalog.Application.Common;

/// <summary>Thrown when a request conflicts with existing data, e.g. a duplicate service name. Maps to 409.</summary>
public sealed class ConflictException(string message) : Exception(message);
