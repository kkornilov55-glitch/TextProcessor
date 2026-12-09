using System.Text.RegularExpressions;
using TextProcessor.Logic.AbstractSyntaxTree;

namespace TextProcessor.Logic.BooleanLogic;

/// <summary>
/// Виды токенов булевой формулы.
/// </summary>
public enum BoolTokenKind
{
    Const,
    Var,
    Not,
    And,
    Or,
    Xor,
    Imp,
    Eq,
    LParen,
    RParen,
    Eof,
}

/// <summary>
/// Токен булевой формулы с позицией в исходном тексте.
/// </summary>
public readonly record struct BoolToken(BoolTokenKind Kind, string Text, SourcePos Pos);

/// <summary>
/// Результат лексического анализа булевой формулы.
/// </summary>
public sealed record BoolLexResult(IReadOnlyList<BoolToken> Tokens, IReadOnlyList<LexError> Errors)
{
    public bool Ok => Errors.Count == 0;
}

/// <summary>
/// Лексический анализатор булевых формул.
/// Поддерживает операторы !/not/¬, &amp;/and/∧, |/or/∨, ^/⊕, ->/→, =/↔,
/// константы 0/1, переменные и скобки. Собирает все лексические ошибки с позициями.
/// </summary>
public static class BoolLexer
{
    private static readonly Regex TokenRe = new(
        @"\G(?:\s+|\d+|[\p{L}_][\p{L}\p{Nd}_]*|->|[!&|^=()\u00AC\u2227\u2228\u2295\u2192\u2194])",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Dictionary<string, BoolTokenKind> Operators = new(StringComparer.Ordinal)
    {
        ["!"] = BoolTokenKind.Not,
        ["¬"] = BoolTokenKind.Not,
        ["&"] = BoolTokenKind.And,
        ["∧"] = BoolTokenKind.And,
        ["|"] = BoolTokenKind.Or,
        ["∨"] = BoolTokenKind.Or,
        ["^"] = BoolTokenKind.Xor,
        ["⊕"] = BoolTokenKind.Xor,
        ["->"] = BoolTokenKind.Imp,
        ["→"] = BoolTokenKind.Imp,
        ["="] = BoolTokenKind.Eq,
        ["↔"] = BoolTokenKind.Eq,
        ["("] = BoolTokenKind.LParen,
        [")"] = BoolTokenKind.RParen,
    };

    private static readonly Dictionary<string, BoolTokenKind> Keywords = new(StringComparer.OrdinalIgnoreCase)
    {
        ["not"] = BoolTokenKind.Not,
        ["and"] = BoolTokenKind.And,
        ["or"] = BoolTokenKind.Or,
    };

    private static string DescribeUnexpected(char c) => c switch
    {
        '-' => "Одиночный '-': импликация записывается как '->'",
        _ => $"Неожиданный символ '{c}'",
    };

    /// <summary>
    /// Разбирает входную строку на токены и собирает все лексические ошибки.
    /// </summary>
    public static BoolLexResult Tokenize(string? source)
    {
        source ??= string.Empty;

        var tokens = new List<BoolToken>();
        var errors = new List<LexError>();

        uint pos = 0, line = 1, lineStart = 0;
        while (pos < source.Length)
        {
            SourcePos here = new(pos, line, pos - lineStart + 1);
            var match = TokenRe.Match(source, (int)pos);

            if (!match.Success)
            {
                errors.Add(new LexError(DescribeUnexpected(source[(int)pos]), here));
                pos++;
                continue;
            }

            string matched = match.Value;

            if (string.IsNullOrWhiteSpace(matched))
            {
                for (uint i = 0; i < matched.Length; i++)
                {
                    if (matched[(int)i] == '\n')
                    {
                        line++;
                        lineStart = pos + i + 1;
                    }
                }
            }
            else if (char.IsDigit(matched[0]))
            {
                if (matched is "0" or "1")
                {
                    tokens.Add(new BoolToken(BoolTokenKind.Const, matched, here));
                }
                else
                {
                    errors.Add(new LexError(
                        $"Недопустимая константа '{matched}': в логических формулах допустимы только '0' и '1'",
                        here));
                }
            }
            else if (char.IsLetter(matched[0]) || matched[0] == '_')
            {
                var kind = Keywords.GetValueOrDefault(matched, BoolTokenKind.Var);
                tokens.Add(new BoolToken(kind, matched, here));
            }
            else if (Operators.TryGetValue(matched, out var opKind))
            {
                tokens.Add(new BoolToken(opKind, matched, here));
            }
            else
            {
                errors.Add(new LexError($"Неизвестный символ или оператор: '{matched}'", here));
            }

            pos += (uint)matched.Length;
        }

        tokens.Add(new BoolToken(BoolTokenKind.Eof, string.Empty, new SourcePos(pos, line, pos - lineStart + 1)));
        return new BoolLexResult(tokens, errors);
    }
}
