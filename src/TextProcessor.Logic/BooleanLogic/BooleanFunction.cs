using System.Numerics;
using System.Text;

namespace TextProcessor.Logic.BooleanLogic;

/// <summary>Ограничения, чтобы приложение не зависало на экспоненциальных таблицах.</summary>
public static class BooleanFunctionLimits
{
    /// <summary>Жёсткий предел числа переменных: 2^12 = 4096 строк таблицы.</summary>
    public const int MaxVariables = 12;

    /// <summary>Для ввода по номеру предел жёстче: номер влезает в BigInteger без гигантских сдвигов.</summary>
    public const int NumberModeMaxVariables = 6;

    /// <summary>С этого числа переменных показываем предупреждение о сложности O(2^n).</summary>
    public const int WarningVariables = 10;

    public static int MaxRows => 1 << MaxVariables;

    /// <summary>Количество различных функций от n переменных: 2^(2^n).</summary>
    public static BigInteger NumberCount(int variableCount)
    {
        if (variableCount < 0 || variableCount > MaxVariables)
            throw new ArgumentOutOfRangeException(nameof(variableCount), $"Число переменных должно быть от 0 до {MaxVariables}.");

        return BigInteger.Pow(2, 1 << variableCount);
    }
}

/// <summary>Строка таблицы истинности. t — номер набора, биты записаны как x1…xn (x1 — старший).</summary>
public sealed record BooleanTruthTableRow(int Index, IReadOnlyList<bool> Inputs, bool Value)
{
    public string IndexText => this.Index.ToString();

    public string Bits => string.Concat(this.Inputs.Select(input => input ? '1' : '0'));

    public string ValueText => this.Value ? "1" : "0";
}

/// <summary>
/// Булева функция, заданная столбцом значений. Номер функции хранится в BigInteger,
/// потому что при n переменных он достигает 2^(2^n) − 1.
/// </summary>
public sealed class BooleanFunction
{
    private readonly IReadOnlyList<bool> values;

    private BooleanFunction(
        IReadOnlyList<string> variables,
        IReadOnlyList<bool> values,
        BoolFormula? formula,
        string sourceText)
    {
        this.Variables = variables;
        this.values = values;
        this.Formula = formula;
        this.SourceText = sourceText;
        this.Number = ComputeNumber(values);
    }

    /// <summary>Имена переменных в порядке x1…xn.</summary>
    public IReadOnlyList<string> Variables { get; }

    /// <summary>Столбец значений: индекс t соответствует набору t, x1 — старший бит.</summary>
    public IReadOnlyList<bool> Values => this.values;

    /// <summary>Номер функции num = Σ f(t)·2^t.</summary>
    public BigInteger Number { get; }

    /// <summary>Исходная формула, если функция построена по формуле.</summary>
    public BoolFormula? Formula { get; }

    /// <summary>Что было на входе: «n = 3, num = 11» или текст формулы.</summary>
    public string SourceText { get; }

    public int VariableCount => this.Variables.Count;

    public int RowCount => 1 << this.VariableCount;

    public bool IsConstantZero => this.values.All(value => !value);

    public bool IsConstantOne => this.values.All(value => value);

    /// <summary>Двоичная запись номера длиной 2^n цифр, старший бит слева (как в ТЗ).</summary>
    public string NumberBinaryText => ToBinary(this.Number, this.RowCount);

    /// <summary>Столбец значений сверху вниз: строка t=0 первой.</summary>
    public string ColumnText => string.Concat(this.values.Select(value => value ? '1' : '0'));

    public string VariablesText => string.Join(", ", this.Variables);

    public static BooleanFunction FromNumber(int variableCount, BigInteger number)
    {
        if (variableCount < 1 || variableCount > BooleanFunctionLimits.MaxVariables)
            throw new ArgumentOutOfRangeException(
                nameof(variableCount),
                $"Число переменных должно быть от 1 до {BooleanFunctionLimits.MaxVariables}.");

        BigInteger limit = BooleanFunctionLimits.NumberCount(variableCount);
        if (number < 0 || number >= limit)
            throw new ArgumentOutOfRangeException(
                nameof(number),
                $"Номер функции должен быть в диапазоне от 0 до {limit - 1}, получено {number}.");

        var values = new bool[1 << variableCount];
        for (int t = 0; t < values.Length; t++)
            values[t] = !(number >> t).IsEven;

        return new BooleanFunction(
            BoolVariableNaming.ForCount(variableCount),
            Array.AsReadOnly(values),
            formula: null,
            sourceText: $"n = {variableCount}, num = {number}");
    }

    /// <summary>Функция по столбцу значений. Имена по умолчанию — p q r…, как у числовой функции.</summary>
    public static BooleanFunction FromColumn(IReadOnlyList<bool> column, IReadOnlyList<string>? variables = null)
    {
        ArgumentNullException.ThrowIfNull(column);

        if (variables is null)
        {
            int inferred = InferVariableCount(column.Count);
            variables = inferred == 0 ? Array.Empty<string>() : BoolVariableNaming.ForCount(inferred);
        }

        int variableCount = variables.Count;
        if (variableCount > BooleanFunctionLimits.MaxVariables)
            throw new ArgumentOutOfRangeException(
                nameof(variables),
                $"Число переменных должно быть не больше {BooleanFunctionLimits.MaxVariables}.");

        if (column.Count != 1 << variableCount)
            throw new ArgumentException(
                $"Для {variableCount} переменных нужен столбец из {1 << variableCount} значений, получено {column.Count}.",
                nameof(column));

        ValidateVariableNames(variables);

        return new BooleanFunction(
            Array.AsReadOnly(variables.ToArray()),
            Array.AsReadOnly(column.ToArray()),
            formula: null,
            sourceText: $"столбец из {column.Count} значений");
    }

    /// <summary>
    /// Функция по формуле. Порядок переменных — алфавитный (договорённость нулевого этапа).
    /// </summary>
    public static BooleanFunction FromFormula(BoolFormula formula, string? sourceText = null)
    {
        ArgumentNullException.ThrowIfNull(formula);

        CompiledBoolFormula compiled = BoolEvaluator.Compile(formula);
        int variableCount = compiled.Variables.Count;
        if (variableCount > BooleanFunctionLimits.MaxVariables)
            throw new ArgumentException(
                $"В формуле {variableCount} переменных, допустимо не больше {BooleanFunctionLimits.MaxVariables}.",
                nameof(formula));

        var values = new bool[1 << variableCount];
        for (int t = 0; t < values.Length; t++)
            values[t] = compiled.Evaluate(Assignment(t, variableCount));

        return new BooleanFunction(
            compiled.Variables,
            Array.AsReadOnly(values),
            formula,
            sourceText ?? BoolPrinter.Print(formula));
    }

    /// <summary>Значение на наборе в порядке <see cref="Variables"/>.</summary>
    public bool Evaluate(IReadOnlyList<bool> inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        if (inputs.Count != this.VariableCount)
            throw new ArgumentException(
                $"Ожидался набор из {this.VariableCount} значений, получено {inputs.Count}.",
                nameof(inputs));

        return this.values[IndexOf(inputs)];
    }

    /// <summary>Значение при назначении переменных по именам. Все переменные функции должны быть заданы.</summary>
    public bool Evaluate(IReadOnlyDictionary<string, bool> assignment)
    {
        ArgumentNullException.ThrowIfNull(assignment);

        var inputs = new bool[this.VariableCount];
        for (int i = 0; i < inputs.Length; i++)
        {
            if (!assignment.TryGetValue(this.Variables[i], out inputs[i]))
                throw new ArgumentException($"Не задано значение переменной '{this.Variables[i]}'.", nameof(assignment));
        }

        return this.Evaluate(inputs);
    }

    /// <summary>
    /// Столбец функции над расширенным набором переменных (объединение имён при сравнении).
    /// </summary>
    public IReadOnlyList<bool> ColumnOver(IReadOnlyList<string> variables)
    {
        ArgumentNullException.ThrowIfNull(variables);

        var positions = new int[this.VariableCount];
        for (int i = 0; i < positions.Length; i++)
        {
            int position = -1;
            for (int j = 0; j < variables.Count; j++)
            {
                if (string.Equals(variables[j], this.Variables[i], StringComparison.Ordinal))
                {
                    position = j;
                    break;
                }
            }

            if (position < 0)
                throw new ArgumentException($"В наборе нет переменной '{this.Variables[i]}'.", nameof(variables));

            positions[i] = position;
        }

        int unionCount = variables.Count;
        var column = new bool[1 << unionCount];
        var inputs = new bool[this.VariableCount];
        for (int t = 0; t < column.Length; t++)
        {
            bool[] unionValues = Assignment(t, unionCount);
            for (int i = 0; i < inputs.Length; i++)
                inputs[i] = unionValues[positions[i]];

            column[t] = this.Evaluate(inputs);
        }

        return Array.AsReadOnly(column);
    }

    /// <summary>Матрица строк для привязки в UI.</summary>
    public IReadOnlyList<BooleanTruthTableRow> Table()
    {
        var rows = new List<BooleanTruthTableRow>(this.RowCount);
        for (int t = 0; t < this.RowCount; t++)
        {
            bool[] inputs = Assignment(t, this.VariableCount);
            rows.Add(new BooleanTruthTableRow(t, Array.AsReadOnly(inputs), this.values[t]));
        }

        return rows.AsReadOnly();
    }

    /// <summary>Таблица истинности текстом (моноширинно, для копирования и тестов).</summary>
    public string TableText()
    {
        if (this.VariableCount == 0)
            return $"f{Environment.NewLine}{this.ColumnText}";

        int indexWidth = Math.Max(1, (this.RowCount - 1).ToString().Length);
        var builder = new StringBuilder();
        builder.Append("t".PadLeft(indexWidth)).Append(" | ");
        builder.Append(string.Join(' ', this.Variables));
        builder.Append(" | f").AppendLine();
        builder.Append('-', indexWidth + 3 + this.VariableCount * 2 + 1 + 1).AppendLine();

        foreach (BooleanTruthTableRow row in this.Table())
        {
            builder.Append(row.IndexText.PadLeft(indexWidth)).Append(" | ");
            builder.Append(string.Join(' ', row.Inputs.Select(input => input ? '1' : '0')));
            builder.Append(" | ").Append(row.ValueText).AppendLine();
        }

        return builder.ToString().TrimEnd();
    }

    public override string ToString() => $"{this.SourceText}: {this.ColumnText}";

    internal static bool[] Assignment(int t, int variableCount)
    {
        var values = new bool[variableCount];
        for (int i = 0; i < variableCount; i++)
            values[i] = ((t >> (variableCount - 1 - i)) & 1) == 1;

        return values;
    }

    private int IndexOf(IReadOnlyList<bool> inputs)
    {
        int index = 0;
        for (int i = 0; i < inputs.Count; i++)
        {
            if (inputs[i])
                index |= 1 << (inputs.Count - 1 - i);
        }

        return index;
    }

    private static BigInteger ComputeNumber(IReadOnlyList<bool> column)
    {
        BigInteger number = BigInteger.Zero;
        for (int t = 0; t < column.Count; t++)
        {
            if (column[t])
                number |= BigInteger.One << t;
        }

        return number;
    }

    private static int InferVariableCount(int valueCount)
    {
        if (valueCount < 1 || (valueCount & (valueCount - 1)) != 0)
            throw new ArgumentException(
                $"Длина столбца должна быть степенью двойки, получено {valueCount}.",
                nameof(valueCount));

        return BitOperations.Log2((uint)valueCount);
    }

    private static void ValidateVariableNames(IReadOnlyList<string> variables)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (string name in variables)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Имя переменной не может быть пустым.", nameof(variables));
            if (!seen.Add(name))
                throw new ArgumentException($"Переменная '{name}' указана дважды.", nameof(variables));
        }
    }

    private static string ToBinary(BigInteger value, int minLength)
    {
        var digits = new List<char>();
        BigInteger current = value;
        while (current > BigInteger.Zero)
        {
            digits.Add((char)('0' + (int)(current & BigInteger.One)));
            current >>= 1;
        }

        if (digits.Count == 0)
            digits.Add('0');

        while (digits.Count < minLength)
            digits.Add('0');

        digits.Reverse();
        return new string(digits.ToArray());
    }
}
