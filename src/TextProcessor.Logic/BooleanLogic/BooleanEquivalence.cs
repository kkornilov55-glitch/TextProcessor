namespace TextProcessor.Logic.BooleanLogic;

/// <summary>Первый набор, на котором две функции различаются.</summary>
public sealed record BooleanCounterExample(
    IReadOnlyList<string> Variables,
    IReadOnlyList<bool> Values,
    bool LeftValue,
    bool RightValue)
{
    /// <summary>Например: «p=0, q=1».</summary>
    public string AssignmentText => string.Join(
        ", ",
        this.Variables.Select((name, index) => $"{name}={(this.Values[index] ? 1 : 0)}"));

    /// <summary>Например: «(0, 1)» — значения по объединённому порядку переменных.</summary>
    public string ValuesText => $"({string.Join(", ", this.Values.Select(value => value ? 1 : 0))})";

    public string Text =>
        $"{this.AssignmentText}: слева {(this.LeftValue ? 1 : 0)}, справа {(this.RightValue ? 1 : 0)}";
}

/// <summary>Результат сравнения двух функций по объединению множеств переменных.</summary>
public sealed record BooleanEquivalenceResult(
    bool AreEquivalent,
    IReadOnlyList<string> Variables,
    BooleanCounterExample? CounterExample)
{
    public string VariablesText => string.Join(", ", this.Variables);

    public string AnswerText => this.AreEquivalent
        ? "Функции эквивалентны: контр-слова нет."
        : $"Функции не эквивалентны. Контр-слово: {this.CounterExample!.Text}.";
}

/// <summary>
/// Проверка эквивалентности по таблицам истинности. Функции могут зависеть от разных наборов
/// переменных, поэтому сравнение идёт по объединению имён (по алфавиту).
/// </summary>
public static class BooleanEquivalence
{
    public static BooleanEquivalenceResult Compare(BooleanFunction left, BooleanFunction right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        var names = new SortedSet<string>(StringComparer.Ordinal);
        foreach (string name in left.Variables)
            names.Add(name);
        foreach (string name in right.Variables)
            names.Add(name);

        string[] variables = names.ToArray();
        IReadOnlyList<bool> leftColumn = left.ColumnOver(variables);
        IReadOnlyList<bool> rightColumn = right.ColumnOver(variables);

        for (int t = 0; t < leftColumn.Count; t++)
        {
            if (leftColumn[t] == rightColumn[t])
                continue;

            bool[] values = BooleanFunction.Assignment(t, variables.Length);
            return new BooleanEquivalenceResult(
                AreEquivalent: false,
                variables,
                new BooleanCounterExample(
                    variables,
                    Array.AsReadOnly(values),
                    leftColumn[t],
                    rightColumn[t]));
        }

        return new BooleanEquivalenceResult(AreEquivalent: true, variables, CounterExample: null);
    }
}
