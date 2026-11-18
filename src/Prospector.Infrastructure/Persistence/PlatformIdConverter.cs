using Prospector.Domain.Platforms;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Prospector.Infrastructure.Persistence;

/// <summary>
/// Stores a <see cref="PlatformId"/> as its text value, e.g. <c>clay</c>.
/// </summary>
internal sealed class PlatformIdConverter() : ValueConverter<PlatformId, string>(id => id.Value, value => PlatformId.From(value));
