namespace TextProcessor.Logic.BooleanLogic;

/// <summary>
/// Соглашение об именовании переменных булевых функций.
/// </summary>
public static class BoolVariableNaming
{
    private static readonly string[] DefaultNames = ["p", "q", "r", "s", "t", "u", "v", "w"];

    /// <summary>
    /// Возвращает имена переменных для числовой функции от <paramref name="variableCount"/> аргументов.
    /// Первые 8 имён берутся из ряда <c>p, q, r, s, t, u, v, w</c>; при <c>n &gt; 8</c> используются <c>x1…xn</c>.
    /// </summary>
    public static IReadOnlyList<string> ForCount(int variableCount)
    {
        if (variableCount < 0)
            throw new ArgumentOutOfRangeException(nameof(variableCount), "Количество переменных не может быть отрицательным.");

        if (variableCount <= DefaultNames.Length)
            return DefaultNames.Take(variableCount).ToArray();

        var names = new string[variableCount];
        for (int i = 0; i < variableCount; i++)
            names[i] = $"x{i + 1}";
        return names;
    }

    /// <summary>
    /// Строит набор значений переменных для строки таблицы истинности с номером <paramref name="rowIndex"/>.
    /// Индекс 0 в массиве соответствует старшему биту (x₁).
    /// </summary>
    public static bool[] AssignmentForRow(int rowIndex, int variableCount)
    {
        if (variableCount < 0)
            throw new ArgumentOutOfRangeException(nameof(variableCount), "Количество переменных не может быть отрицательным.");
        if (rowIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(rowIndex), "Номер строки не может быть отрицательным.");

        int rowCount = 1 << variableCount;
        if (rowIndex >= rowCount)
            throw new ArgumentOutOfRangeException(nameof(rowIndex), $"Номер строки должен быть в диапазоне [0, {rowCount - 1}].");

        var values = new bool[variableCount];
        for (int i = 0; i < variableCount; i++)
            values[i] = ((rowIndex >> (variableCount - 1 - i)) & 1) == 1;

        return values;
    }
}
