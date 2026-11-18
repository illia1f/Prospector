using Prospector.Domain.People;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Prospector.Infrastructure.Persistence;

/// <summary>
/// Stores a <see cref="ProfileKey"/> as its text value, e.g. <c>linkedin:john-doe-123</c>.
/// </summary>
internal sealed class ProfileKeyConverter() : ValueConverter<ProfileKey, string>(key => key.Value, value => ProfileKey.Parse(value));
