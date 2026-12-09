using System.Globalization;
using System.Numerics;

namespace TextProcessor.Logic.BooleanLogic;

public enum BooleanSourceKind
{
    Number,
    Formula
}

public enum BooleanPresetKind
{
    ByNumber,
    ByFormula,
    Compare
}

/// <summary>
/// Вход для фасада: функция, заданная номером или формулой. UI создаёт спецификацию
/// после разбора ввода (для формул — парсером части A) и передаёт её в <see cref="BooleanLogicFacade"/>.
/// </summary>
public sealed class BooleanFunctionSpec
{
    private BooleanFunctionSpec(BooleanFunction function, BooleanSourceKind kind, string sourceText)
    {
        this.Function = function;
        this.Kind = kind;
        this.SourceText = sourceText;
    }

    public BooleanFunction Function { get; }

    public BooleanSourceKind Kind { get; }

    public string SourceText { get; }

    public int VariableCount => this.Function.VariableCount;

    public string VariablesText => this.Function.VariablesText;

    public BigInteger Number => this.Function.Number;

    public static BooleanFunctionSpec FromNumber(int variableCount, BigInteger number)
    {
        BooleanFunction function = BooleanFunction.FromNumber(variableCount, number);
        return new BooleanFunctionSpec(function, BooleanSourceKind.Number, $"n = {variableCount}, num = {number}");
    }

    public static BooleanFunctionSpec FromFormula(BoolFormula formula, string? sourceText = null)
    {
        BooleanFunction function = BooleanFunction.FromFormula(formula, sourceText);
        return new BooleanFunctionSpec(
            function,
            BooleanSourceKind.Formula,
            sourceText ?? BoolPrinter.Print(formula));
    }
}

/// <summary>Готовый пресет для выпадающего списка в UI.</summary>
public sealed record BooleanPreset(
    string Title,
    string Description,
    BooleanPresetKind Kind,
    int VariableCount = 0,
    string NumberText = "",
    string FormulaText = "",
    BoolFormula? Formula = null,
    BooleanFunctionSpec? Left = null,
    BooleanFunctionSpec? Right = null);

/// <summary>Результат расчёта одной функции — все строки готовы для привязки в WPF.</summary>
public sealed class BooleanProcessResult
{
    public bool IsSuccess { get; init; }
    public string ErrorMessage { get; init; } = string.Empty;

    public BooleanFunctionSpec? Spec { get; init; }
    public int VariableCount { get; init; }
    public string VariablesText { get; init; } = string.Empty;
    public string SourceText { get; init; } = string.Empty;

    public string FormulaText { get; init; } = string.Empty;
    public string FormulaHuman { get; init; } = string.Empty;
    public string BasisText { get; init; } = string.Empty;
    public string UnfoldingLog { get; init; } = string.Empty;

    public string NumberText { get; init; } = string.Empty;
    public string NumberBinaryText { get; init; } = string.Empty;
    public string ColumnText { get; init; } = string.Empty;
    public string BinaryNote { get; init; } = string.Empty;

    public IReadOnlyList<BooleanTruthTableRow> TruthTable { get; init; } = Array.Empty<BooleanTruthTableRow>();
    public string TruthTableText { get; init; } = string.Empty;

    public string Dnf { get; init; } = string.Empty;
    public string Cnf { get; init; } = string.Empty;
    public string DnfCostText { get; init; } = string.Empty;
    public string CnfCostText { get; init; } = string.Empty;
    public int DnfClauseCount { get; init; }
    public int DnfLiteralCount { get; init; }
    public int CnfClauseCount { get; init; }
    public int CnfLiteralCount { get; init; }

    public string Warning { get; init; } = string.Empty;

    public bool HasWarning => !string.IsNullOrEmpty(this.Warning);
}

/// <summary>Результат сравнения двух функций.</summary>
public sealed class BooleanComparisonResult
{
    public bool IsSuccess { get; init; }
    public string ErrorMessage { get; init; } = string.Empty;

    public BooleanProcessResult? Left { get; init; }
    public BooleanProcessResult? Right { get; init; }

    public bool AreEquivalent { get; init; }
    public string AnswerText { get; init; } = string.Empty;
    public string VariablesText { get; init; } = string.Empty;
    public string CounterExampleText { get; init; } = string.Empty;
    public string CounterExampleValuesText { get; init; } = string.Empty;
}

/// <summary>Результат запуска пресета: либо одна функция, либо сравнение.</summary>
public sealed record BooleanPresetResult(
    BooleanPreset Preset,
    BooleanProcessResult? Function,
    BooleanComparisonResult? Comparison);

/// <summary>
/// Единая точка входа для UI и тестов: строит функцию по номеру или формуле,
/// отдаёт таблицу, ДНФ/КНФ, счётчики, предупреждение и журнал разворачивания.
/// </summary>
public static class BooleanLogicFacade
{
    public static IReadOnlyList<BooleanPreset> Presets { get; } = new List<BooleanPreset>
    {
        new(
            Title: "1. По номеру: n = 3, num = 11",
            Description: "Разобранный пример 4.2: n = 3, переменные p, q, r, num = 11. Показаны таблица, ДНФ и КНФ.",
            Kind: BooleanPresetKind.ByNumber,
            VariableCount: 3,
            NumberText: "11"),
        new(
            Title: "2. Формула с импликацией: p ∨ q → r",
            Description: "Разбор формулы с импликацией: таблица, ДНФ, КНФ и разворачивание по правилу ¬A ∨ B.",
            Kind: BooleanPresetKind.ByFormula,
            FormulaText: "p | q -> r",
            Formula: new Imp(
                new Or(new Var("p"), new Var("q")),
                new Var("r"))),
        new(
            Title: "3. Эквивалентность: (p ∧ q) ∨ (p ∧ ¬q) ≡ p",
            Description: "Сравнение двух записей одного условия: функции эквивалентны, контр-слова нет.",
            Kind: BooleanPresetKind.Compare,
            Left: BooleanFunctionSpec.FromFormula(
                new Or(
                    new And(new Var("p"), new Var("q")),
                    new And(new Var("p"), new Not(new Var("q")))),
                "p ∧ q ∨ p ∧ ¬q"),
            Right: BooleanFunctionSpec.FromFormula(new Var("p"), "p"))
    };

    /// <summary>Ввод по номеру из текстовых полей UI.</summary>
    public static BooleanProcessResult ByNumber(string? variableCountText, string? numberText)
    {
        if (string.IsNullOrWhiteSpace(variableCountText))
            return Fail("Введите число переменных n.");

        if (!int.TryParse(variableCountText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int variableCount))
            return Fail("Число переменных n должно быть целым числом.");

        if (string.IsNullOrWhiteSpace(numberText))
            return Fail("Введите номер функции num.");

        if (!BigInteger.TryParse(numberText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out BigInteger number))
            return Fail("Номер функции num должен быть целым числом.");

        return ByNumber(variableCount, number);
    }

    /// <summary>Ввод по номеру без разбора строк.</summary>
    public static BooleanProcessResult ByNumber(int variableCount, BigInteger number)
    {
        if (variableCount < 1)
            return Fail("Число переменных n должно быть не меньше 1.");

        if (variableCount > BooleanFunctionLimits.NumberModeMaxVariables)
            return Fail(
                $"Для ввода по номеру n не должно превышать {BooleanFunctionLimits.NumberModeMaxVariables}: " +
                "иначе номер функции достигает 2^(2^n) и таблица становится слишком большой. " +
                "Используйте вкладку «По формуле».");

        BigInteger limit = BooleanFunctionLimits.NumberCount(variableCount);
        if (number < 0 || number >= limit)
            return Fail($"Номер функции должен быть в диапазоне от 0 до {limit - 1}, получено {number}.");

        BooleanFunctionSpec spec = BooleanFunctionSpec.FromNumber(variableCount, number);
        return Describe(spec);
    }

    /// <summary>Ввод по формуле (дерево строит парсер части A).</summary>
    public static BooleanProcessResult ByFormula(BoolFormula? formula, string? sourceText = null)
    {
        if (formula is null)
            return Fail("Формула не задана.");

        int variableCount = BoolEvaluator.ExtractVariables(formula).Count;
        if (variableCount > BooleanFunctionLimits.MaxVariables)
            return Fail(
                $"В формуле {variableCount} переменных, допустимо не больше {BooleanFunctionLimits.MaxVariables}: " +
                "таблица истинности растёт как 2^n.");

        BooleanFunctionSpec spec = BooleanFunctionSpec.FromFormula(formula, sourceText);
        return Describe(spec, formula);
    }

    /// <summary>
    /// Ввод строкой: формулу разбирает бэкенд A (<see cref="BoolFormulaFacade"/>),
    /// а таблицу, ДНФ/КНФ и сравнение считает B.
    /// </summary>
    public static BooleanProcessResult ByFormulaText(string? formulaText)
    {
        BoolFormulaResult analyzed = BoolFormulaFacade.Analyze(formulaText);
        if (!analyzed.IsSuccess || analyzed.Formula is null)
            return Fail(analyzed.ErrorMessage);

        return ByFormula(analyzed.Formula, analyzed.OriginalFormula);
    }

    /// <summary>
    /// Сравнение двух функций по объединению переменных. Возвращает контр-слово,
    /// если столбцы различаются.
    /// </summary>
    public static BooleanComparisonResult Compare(BooleanFunctionSpec? left, BooleanFunctionSpec? right)
    {
        if (left is null || right is null)
            return CompareFail("Для сравнения нужны две функции.");

        var equivalence = BooleanEquivalence.Compare(left.Function, right.Function);
        return new BooleanComparisonResult
        {
            IsSuccess = true,
            Left = Describe(left),
            Right = Describe(right),
            AreEquivalent = equivalence.AreEquivalent,
            AnswerText = equivalence.AnswerText,
            VariablesText = equivalence.VariablesText,
            CounterExampleText = equivalence.CounterExample?.Text ?? string.Empty,
            CounterExampleValuesText = equivalence.CounterExample?.ValuesText ?? string.Empty
        };
    }

    /// <summary>Запуск пресета: UI заполняет поля и получает готовый результат.</summary>
    public static BooleanPresetResult Run(BooleanPreset preset)
    {
        ArgumentNullException.ThrowIfNull(preset);

        switch (preset.Kind)
        {
            case BooleanPresetKind.ByNumber:
            {
                BooleanProcessResult result = BigInteger.TryParse(
                    preset.NumberText,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out BigInteger number)
                    ? ByNumber(preset.VariableCount, number)
                    : Fail("В пресете некорректно задан номер функции.");
                return new BooleanPresetResult(preset, result, Comparison: null);
            }

            case BooleanPresetKind.ByFormula:
            {
                BooleanProcessResult result = preset.Formula is null
                    ? Fail("В пресете нет формулы.")
                    : ByFormula(preset.Formula, preset.FormulaText);
                return new BooleanPresetResult(preset, result, Comparison: null);
            }

            case BooleanPresetKind.Compare:
            {
                BooleanComparisonResult comparison = Compare(preset.Left, preset.Right);
                return new BooleanPresetResult(preset, Function: null, comparison);
            }

            default:
                throw new ArgumentOutOfRangeException(nameof(preset), preset.Kind, "Неизвестный вид пресета.");
        }
    }

    private static BooleanProcessResult Describe(BooleanFunctionSpec spec, BoolFormula? formula = null)
    {
        BooleanFunction function = spec.Function;
        (BooleanNormalForm dnf, BooleanNormalForm cnf) = BooleanNormalForms.Build(function);
        BasisRewriteResult? rewrite = formula is null ? null : BasisRewriter.Rewrite(formula);

        return new BooleanProcessResult
        {
            IsSuccess = true,
            Spec = spec,
            VariableCount = function.VariableCount,
            VariablesText = function.VariablesText,
            SourceText = spec.SourceText,
            FormulaText = formula is null ? string.Empty : BoolPrinter.Print(formula),
            FormulaHuman = formula is null ? string.Empty : BoolFormulaHuman.Describe(formula),
            BasisText = rewrite?.BasisText ?? string.Empty,
            UnfoldingLog = rewrite?.TraceText ?? string.Empty,
            NumberText = function.Number.ToString(),
            NumberBinaryText = function.NumberBinaryText,
            ColumnText = function.ColumnText,
            BinaryNote = BinaryNote(function),
            TruthTable = function.Table(),
            TruthTableText = function.TableText(),
            Dnf = dnf.Text,
            Cnf = cnf.Text,
            DnfCostText = dnf.CostText,
            CnfCostText = cnf.CostText,
            DnfClauseCount = dnf.ClauseCount,
            DnfLiteralCount = dnf.LiteralCount,
            CnfClauseCount = cnf.ClauseCount,
            CnfLiteralCount = cnf.LiteralCount,
            Warning = ComplexityWarning(function.VariableCount)
        };
    }

    private static string BinaryNote(BooleanFunction function)
    {
        int bits = function.RowCount;
        string bitWord = BooleanText.Plural(bits, "бит", "бита", "бит");
        return $"Двоичная запись num = {function.NumberBinaryText} ({bits} {bitWord}). " +
               "Строка t = 0 читает младший (правый) бит, поэтому столбец f сверху вниз — " +
               $"{function.ColumnText}.";
    }

    private static string ComplexityWarning(int variableCount) => variableCount < BooleanFunctionLimits.WarningVariables
        ? string.Empty
        : $"Внимание: при n = {variableCount} таблица содержит {1 << variableCount} строк, " +
          "а построение ДНФ и КНФ имеет экспоненциальную сложность O(2^n).";

    private static BooleanProcessResult Fail(string message) => new()
    {
        IsSuccess = false,
        ErrorMessage = message
    };

    private static BooleanComparisonResult CompareFail(string message) => new()
    {
        IsSuccess = false,
        ErrorMessage = message
    };
}
