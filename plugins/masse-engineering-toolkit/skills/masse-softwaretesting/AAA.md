# Minimal-test phase comments

Use [Software Testing](SKILL.md#arrange-act-assert) for the shared AAA rules. Choose labels by logical phases, not the number of physical lines. The illustrative C# bodies below assume a fixture-provided `parser` that rejects invalid input with `FormatException` and parses `"42"` as `42`. Use the repository's assertion APIs and equivalent comment syntax in other languages.

## Assertion only

Omit AAA comments even when the assertion spans multiple lines.

```csharp
Assert.ThrowsExactly<FormatException>(
    () => parser.Parse("invalid"));
```

## Preparation followed by combined Act and Assert

Do not execute the operation separately just to create an Act section.

```csharp
// Arrange
const string input = "invalid";

// Act & Assert
Assert.ThrowsExactly<FormatException>(
    () => parser.Parse(input));
```

## Separate Act and Assert

Keep the phases separate even in a two-statement test. Do not invent an Arrange section when no preparation is needed.

```csharp
// Act
var result = parser.Parse("42");

// Assert
Assert.AreEqual(42, result);
```
