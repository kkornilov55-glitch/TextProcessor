using TextProcessor.Logic.AbstractSyntaxTree;

namespace TextProcessor.Logic.BooleanLogic;

/// <summary>
/// Готовый результат разбора и анализа булевой формулы для привязки к UI.
/// </summary>
public sealed class BoolFormulaResult
{
    public bool IsSuccess { get; init; }
    public string ErrorMessage { get; init; } = string.Empty;
    public SourcePos? ErrorPosition { get; init; }

    /// <summary>Исходная формула (нормализованный текст).</summary>
    public string OriginalFormula { get; init; } = string.Empty;

    /// <summary>Формула в базисе {¬, ∧, ∨}.</summary>
    public string BasisFormula { get; init; } = string.Empty;

    /// <summary>Обратная польская запись (ОПЗ) исходной формулы.</summary>
    public string RpnText { get; init; } = string.Empty;

    /// <summary>Переменные формулы в алфавитном порядке.</summary>
    public IReadOnlyList<string> Variables { get; init; } = Array.Empty<string>();

    /// <summary>Журнал шагов переписывания в базис.</summary>
    public IReadOnlyList<BasisRewriteStep> RewriteSteps { get; init; } = Array.Empty<BasisRewriteStep>();

    /// <summary>Текстовый трейс переписывания для вывода в UI.</summary>
    public string RewriteTraceText { get; init; } = string.Empty;

    /// <summary>
    /// Скомпилированный делегат вычисления формулы.
    /// Принимает массив значений переменных в порядке <see cref="Variables"/> (index 0 = первая переменная в алфавитном порядке).
    /// </summary>
    public Func<bool[], bool>? Evaluate { get; init; }

    /// <summary>
    /// Скомпилированный делегат вычисления формулы в базисе {¬, ∧, ∨}.
    /// Принимает массив значений переменных в порядке <see cref="Variables"/>.
    /// </summary>
    public Func<bool[], bool>? EvaluateBasis { get; init; }

    /// <summary>Исходная AST формулы (для Backend B / внутренних сценариев).</summary>
    public BoolFormula? Formula { get; init; }

    /// <summary>AST формулы в базисе {¬, ∧, ∨} (для Backend B / внутренних сценариев).</summary>
    public BoolFormula? BasisFormulaAst { get; init; }

    /// <summary>ОПЗ исходной формулы (для Backend B / внутренних сценариев).</summary>
    public IReadOnlyList<BoolToken> Rpn { get; init; } = Array.Empty<BoolToken>();
}
