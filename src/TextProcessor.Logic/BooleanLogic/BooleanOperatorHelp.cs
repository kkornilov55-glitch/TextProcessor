namespace TextProcessor.Logic.BooleanLogic;

/// <summary>Описание одного оператора для справки в UI и таблицы приоритетов.</summary>
public sealed record BooleanOperatorInfo(
    string Symbol,
    string Aliases,
    string Name,
    string Words,
    int Precedence,
    string Associativity);

/// <summary>
/// Знаки по-русски и приоритеты. Приоритет задан числом: чем больше, тем выше связывает.
/// </summary>
public static class BooleanOperatorHelp
{
    public static IReadOnlyList<BooleanOperatorInfo> All { get; } = new List<BooleanOperatorInfo>
    {
        new("¬", "! not", "отрицание", "«не A»", 6, "унарный"),
        new("∧", "& and", "конъюнкция", "«A и B»", 5, "левоассоциативный"),
        new("⊕", "^", "сложение по модулю два", "«A или B, но не оба»", 4, "левоассоциативный"),
        new("∨", "| or", "дизъюнкция", "«A или B»", 3, "левоассоциативный"),
        new("→", "->", "импликация", "«если A, то B»", 2, "правоассоциативный"),
        new("↔", "=", "эквивалентность", "«A тогда и только тогда, когда B»", 1, "левоассоциативный")
    };

    /// <summary>Порядок старшинства от самого сильного к самому слабому.</summary>
    public static IReadOnlyList<BooleanOperatorInfo> ByPrecedence => All
        .OrderByDescending(operatorInfo => operatorInfo.Precedence)
        .ToArray();

    public static BooleanOperatorInfo Get(string symbol) => All.First(operatorInfo =>
        operatorInfo.Symbol == symbol
        || operatorInfo.Aliases.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(symbol));
}
