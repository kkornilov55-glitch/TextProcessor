using TextProcessor.Logic.AbstractSyntaxTree;

namespace TextProcessor.Logic.BooleanLogic;

/// <summary>
/// Фасад Backend A: разбор булевой формулы, преобразование в ОПЗ, переписывание в базис {¬, ∧, ∨}
/// и компиляция в делегат <see cref="Func{T, TResult}"/>.
/// </summary>
public static class BoolFormulaFacade
{
    /// <summary>
    /// Разбирает формулу и возвращает готовый результат для UI / Backend B.
    /// </summary>
    public static BoolFormulaResult Analyze(string? formulaText)
    {
        if (string.IsNullOrWhiteSpace(formulaText))
            return Fail("Логическая формула не может быть пустой.");

        var lex = BoolLexer.Tokenize(formulaText);
        if (!lex.Ok)
        {
            var err = lex.Errors[0];
            return Fail($"Лексическая ошибка: {err.Message}", err.Pos);
        }

        var parse = BoolParser.ParseDetailed(lex);
        if (!parse.Ok || parse.Value is null)
        {
            var err = parse.Errors[0];
            return Fail($"Синтаксическая ошибка (строка {err.Pos.Line}, символ {err.Pos.Column}): {err.Message}", err.Pos);
        }

        var parsed = parse.Value;
        var originalText = BoolPrinter.Print(parsed.Formula, BoolNotation.Unicode);
        var basis = BasisRewriter.Rewrite(parsed.Formula, BoolNotation.Unicode);

        var evaluator = BoolEvaluator.Compile(parsed.Formula, parsed.Variables);
        var basisEvaluator = BoolEvaluator.Compile(basis.Basis, parsed.Variables);

        return new BoolFormulaResult
        {
            IsSuccess = true,
            OriginalFormula = originalText,
            BasisFormula = basis.BasisText,
            RpnText = BoolPrinter.PrintRpn(parsed.Rpn),
            Variables = parsed.Variables,
            RewriteSteps = basis.Steps,
            RewriteTraceText = basis.TraceText,
            Evaluate = evaluator,
            EvaluateBasis = basisEvaluator,
            Formula = parsed.Formula,
            BasisFormulaAst = basis.Basis,
            Rpn = parsed.Rpn,
        };
    }

    /// <summary>
    /// Строит читаемое сообщение о несоответствии таблиц истинности (контр-пример) для двух формул.
    /// Используется как помощь для интеграционных сценариев с Backend B.
    /// </summary>
    public static string? FindMismatch(
        Func<bool[], bool> left,
        Func<bool[], bool> right,
        IReadOnlyList<string> variables)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        ArgumentNullException.ThrowIfNull(variables);

        int n = variables.Count;
        if (n > BoolEvaluator.MaxExhaustiveVariables)
            return $"Нельзя сравнить исчерпывающе: {n} переменных (лимит {BoolEvaluator.MaxExhaustiveVariables}).";

        int rowCount = 1 << n;
        for (int t = 0; t < rowCount; t++)
        {
            var assignment = BoolVariableNaming.AssignmentForRow(t, n);
            bool lv = left(assignment);
            bool rv = right(assignment);
            if (lv != rv)
            {
                var parts = new List<string>(n);
                for (int i = 0; i < n; i++)
                    parts.Add($"{variables[i]}={(assignment[i] ? 1 : 0)}");
                return $"Контр-пример на наборе t={t} ({string.Join(", ", parts)}): левая={ToBit(lv)}, правая={ToBit(rv)}.";
            }
        }

        return null;
    }

    private static string ToBit(bool value) => value ? "1" : "0";

    private static BoolFormulaResult Fail(string message, SourcePos? pos = null) => new()
    {
        IsSuccess = false,
        ErrorMessage = message,
        ErrorPosition = pos,
    };
}
