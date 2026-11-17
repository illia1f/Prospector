namespace Prospector.Application.Common;

public sealed class NotFoundException(string message) : Exception(message)
{
    public static NotFoundException Create(string entity, int id) => new($"{entity} {id} was not found.");
}
