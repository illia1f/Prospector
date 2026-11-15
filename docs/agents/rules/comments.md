# Comments

Applies to C# XML documentation comments (`///`), in `.cs` files and in `.razor` `@code` blocks.
Plain `//` comments and CSS comments are not covered.

## Block tags span three or more lines

Put the opening tag, the text, and the closing tag of a block tag on separate lines.
This holds even when the text is short enough to fit on one line.

```csharp
// ✗
/// <summary>Renames the company.</summary>
public void Rename(string name)

// ✓
/// <summary>
/// Renames the company.
/// </summary>
/// <param name="name">
/// The new name, trimmed before it is stored.
/// </param>
public void Rename(string name)
```

- **Block tags:** `summary`, `remarks`, `returns`, `param`, `typeparam`, `value`, `exception`, `example`.
- **Inline tags stay inline,** inside the text: `<see cref="..."/>`, `<paramref name="..."/>`, `<typeparamref name="..."/>`, `<c>`.
- **Self-closing tags** (`<inheritdoc />`) stay on one line.
- **Lists:** `<list>` and `</list>` each go on their own line. Each `<item>` stays on one line unless its text wraps.
- **Generated code** (EF Core migrations under `Persistence/Migrations/`) is exempt. Never edit it by hand to follow this rule.
