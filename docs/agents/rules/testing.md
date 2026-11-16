# Testing standards

Use xUnit, NSubstitute, and Shouldly. Versions live in `Directory.Packages.props`; `tests/Directory.Build.props` references them for every test project.

## Test behavior

- Name every test `Given_{Context}_When_{Action}_Then_{ExpectedResult}`. Use PascalCase words separated by underscores. `{Action}` is the member under test, spelled exactly, `Async` included (`When_HandleAsync`).
- Cover one behavior per test. Several assertions are fine when they describe the same behavior.
- Use Shouldly assertions. Do not use `Assert.*` or FluentAssertions.
- Pass `Case.Sensitive` to string `ShouldContain` / `ShouldNotContain`. Shouldly ignores case there by default.
- Use NSubstitute for a collaborator the test only stubs or verifies. Write a fake instead when the collaborator must keep state between calls (an in-memory repository). Do not substitute a type the test can use for real (entities, value objects, pure services).
- Use a real `ServiceCollection` and `BuildServiceProvider` when DI registration, resolution, lifetime, or validation is the behavior under test.
- Do not use nondeterministic input, real time, network calls, files, or unrelated I/O. Take time from `FixedTimeProvider`.
- Only `Prospector.Infrastructure.Tests` touches a database, and only in-memory SQLite through `SqliteDatabase`.

## Test structure

- Put test methods first in the class.
- Put `#region Initialization` (fields, constants, constructor) at the bottom, followed by `#region Helpers` (helper methods, nested fakes).
- Separate setup, action, and assertions with blank lines. Do not add AAA comments.
- Keep fakes and fixture types nested in the test class. Give one its own file only when several test classes share it (`FixedTimeProvider`, `SqliteDatabase`).
- Use `[Fact]` for one case and `[Theory]` with data for parameterized cases.
