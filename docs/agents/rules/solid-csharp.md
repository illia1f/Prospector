# SOLID for C#

Applies to all C# code. Use SOLID to keep code easy to change, not to add ceremony: **don't add an abstraction without a current reason** (YAGNI).

## S: Single Responsibility

A class has **one reason to change**, meaning it serves one actor/stakeholder.

- Test: describe the class in one sentence without "and" or "or".
- Smells: `*Manager` / `*Helper` / `*Utils` names with mixed duties; more than ~5 constructor dependencies; more than ~200 lines; groups of fields that only some methods use.
- Fix: extract each cohesive group into its own class.

## O: Open/Closed

Add behavior by **adding code**, not by editing working code.

```csharp
// ✗ every new job source edits this method
decimal Score(JobPosting posting) => posting.Source switch
{
    "LinkedIn" => ScoreLinkedIn(posting),
    "Indeed"   => ScoreIndeed(posting),
    _          => 0m,
};

// ✓ a new source means a new class + one DI registration
public interface IJobSourceScorer
{
    string Source { get; }
    decimal Score(JobPosting posting);
}
```

- Replace `switch`/`if` chains on a type or kind with polymorphism (strategy, keyed services, registered implementations).
- Apply it when the variation is real (2+ cases, or one is known to be coming). Don't build plugin points speculatively.

## L: Liskov Substitution

A subtype must work anywhere its base type or interface is expected, without surprising callers.

- Never implement or override a member by throwing `NotImplementedException` or `NotSupportedException`.
- Don't strengthen preconditions (require extra input), weaken postconditions, or throw new exception types.
- If a subtype can't honor the contract, it isn't a subtype. Split the abstraction (ISP) or use composition.
- Prefer composition to inheritance. Make classes `sealed` by default.

## I: Interface Segregation

Clients depend only on the members they use.

- Prefer small role interfaces (`IJobReader`, `IJobWriter`) to fat ones.
- A generic `IRepository<T>` with many members that implementations stub out is a violation.
- The **consumer owns the interface**: Application defines the port and Infrastructure implements it (see [separation-of-concerns.md](separation-of-concerns.md)).

## D: Dependency Inversion

High-level policy doesn't depend on low-level detail. Both depend on abstractions.

- Use constructor injection (primary constructors are fine). Never `new` a *service* inside business logic. Creating DTOs and value objects with `new` is fine.
- No service locator: no `IServiceProvider.GetService<T>()` outside the composition root or factories.
- Wire everything in the composition root (see the DI wiring row in [separation-of-concerns.md](separation-of-concerns.md)).
- Abstract volatile dependencies: time → `TimeProvider`; HTTP → typed `HttpClient` behind a port; DB, file system, environment → ports.
- **Don't create an interface for every class.** Add one only when the type crosses a layer boundary, has 2+ implementations, or must be faked in tests. Single-implementation services inside one layer can stay concrete.

## C# conventions that support SOLID

- `sealed` classes by default; `record` for DTOs and value objects; immutable where practical (`init`, `readonly`).
- `internal` by default; `public` only for what other projects consume.
- Async all the way down, with a `CancellationToken` parameter on async I/O methods.
- One top-level type per file; the file name matches the type name.
- Name methods with verbs (`Create`, `GetServers`, `FormatDate`), not nouns or prepositions (`For`, `Of`, `ColorOf`). Static factories use `Create`. The accepted exceptions follow the BCL: `ToX`/`FromX` conversions, `TryX`, and `Is`/`Can`/`Has` predicates. No analyzer checks this; `.editorconfig` covers casing and the `Async` suffix.
- Test names follow [testing.md](testing.md). Test methods themselves take no `Async` suffix.
- Nullable reference types enabled solution-wide via `Directory.Build.props` (see [single-source-of-truth.md](single-source-of-truth.md)).

## Review checklist

- [ ] Each new class can be described in one sentence without "and".
- [ ] Adding a new variant needs no edit to an existing `switch`/`if` chain.
- [ ] No `NotImplementedException` / `NotSupportedException` in implementations.
- [ ] No interface member goes unused by its consumers.
- [ ] Dependencies come through the constructor, and I/O is behind abstractions.
- [ ] No interface exists only "because every class gets one".

## Further reading

- [SOLID: Reasons to Change](https://dometrain.com/take/course/from-zero-to-hero-solid-principles-for-csharp-developers-2732589/reasons-to-change-54143101/)
- [SOLID: Responsibilities](https://dometrain.com/take/course/from-zero-to-hero-solid-principles-for-csharp-developers-2732589/responsibilities-54143109/)
- [SOLID: SRP example (FluentValidation moved out of controllers)](https://dometrain.com/take/course/from-zero-to-hero-solid-principles-for-csharp-developers-2732589/example-54143105/)
- [SOLID: Course Conclusion (SOLID + DRY/YAGNI/KISS recap)](https://dometrain.com/take/course/from-zero-to-hero-solid-principles-for-csharp-developers-2732589/course-conclusion-54143519/)
- [Clean Code with C#: Applying SRP](https://dometrain.com/take/course/from-zero-to-hero-clean-code-with-csharp-2732670/applying-the-single-responsibility-principle-54144849/)
