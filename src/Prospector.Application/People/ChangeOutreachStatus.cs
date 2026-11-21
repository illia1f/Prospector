using Prospector.Application.Common;
using Prospector.Domain.People;

namespace Prospector.Application.People;

/// <summary>
/// Records how far I got in reaching out to someone in my network (rules: <see cref="Person.ChangeOutreach"/>).
/// </summary>
public sealed class ChangeOutreachStatus(IPersonRepository people, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task HandleAsync(int personId, OutreachStatus status, CancellationToken cancellationToken)
    {
        var person = await people.FindAsync(personId, cancellationToken)
            ?? throw NotFoundException.Create("Person", personId);
        person.ChangeOutreach(status, clock.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
