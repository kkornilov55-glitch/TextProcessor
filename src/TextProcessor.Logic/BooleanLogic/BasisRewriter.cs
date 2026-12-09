using System.Text;

namespace TextProcessor.Logic.BooleanLogic;

/// <summary>
/// Правило переписывания в базис {¬, ∧, ∨}.
/// </summary>
public enum BasisRewriteRule
{
    Implication,
    Xor,
    Equivalence,
}

/// <summary>
/// Один шаг переписывания формулы в базис {¬, ∧, ∨}.
/// </summary>
public sealed record BasisRewriteStep(
    int StepNumber,
    BasisRewriteRule Rule,
    string RuleTitle,
    string OriginalSubformula,
    string RewrittenSubformula,
    string FormulaBefore,
    string FormulaAfter);

/// <summary>
/// Результат переписывания формулы в базис {¬, ∧, ∨} с журналом шагов.
/// </summary>
public sealed record BasisRewriteResult(
    BoolFormula Original,
    BoolFormula Basis,
    IReadOnlyList<BasisRewriteStep> Steps,
    string OriginalText,
    string BasisText,
    string TraceText)
{
    public bool AlreadyInBasis => Steps.Count == 0;
}

/// <summary>
/// Переписывает булеву формулу в базис {¬, ∧, ∨}, раскрывая →, ⊕ и ↔
/// с сохранением пошагового журнала преобразований.
/// </summary>
public static class BasisRewriter
{
    /// <summary>
    /// Проверяет, находится ли формула уже в базисе {¬, ∧, ∨} (без →, ⊕, ↔).
    /// </summary>
    public static bool IsInBasis(BoolFormula formula)
    {
        ArgumentNullException.ThrowIfNull(formula);
        return formula switch
        {
            Var or Const => true,
            Not n => IsInBasis(n.Inner),
            And a => IsInBasis(a.Left) && IsInBasis(a.Right),
            Or o => IsInBasis(o.Left) && IsInBasis(o.Right),
            Xor or Imp or Eq => false,
            _ => throw new ArgumentException($"Неизвестный узел формулы: {formula.GetType().Name}", nameof(formula)),
        };
    }

    /// <summary>
    /// Переписывает формулу в базис {¬, ∧, ∨} и формирует журнал шагов.
    /// </summary>
    public static BasisRewriteResult Rewrite(BoolFormula formula, BoolNotation notation = BoolNotation.Unicode)
    {
        ArgumentNullException.ThrowIfNull(formula);

        var steps = new List<BasisRewriteStep>();
        BoolFormula current = formula;
        string currentText = BoolPrinter.Print(current, notation);
        string originalText = currentText;

        while (TryRewriteOneBottomUp(current, out var next, out var stepInfo))
        {
            string nextText = BoolPrinter.Print(next, notation);
            steps.Add(new BasisRewriteStep(
                StepNumber: steps.Count + 1,
                Rule: stepInfo.Rule,
                RuleTitle: stepInfo.RuleTitle,
                OriginalSubformula: BoolPrinter.Print(stepInfo.BeforeNode, notation),
                RewrittenSubformula: BoolPrinter.Print(stepInfo.AfterNode, notation),
                FormulaBefore: currentText,
                FormulaAfter: nextText));

            current = next;
            currentText = nextText;
        }

        string traceText = FormatTrace(originalText, currentText, steps);
        return new BasisRewriteResult(
            Original: formula,
            Basis: current,
            Steps: steps,
            OriginalText: originalText,
            BasisText: currentText,
            TraceText: traceText);
    }

    private readonly record struct RewriteHit(
        BasisRewriteRule Rule,
        string RuleTitle,
        BoolFormula BeforeNode,
        BoolFormula AfterNode);

    /// <summary>
    /// Выполняет ровно одно переписывание (самое внутреннее слева направо),
    /// чтобы избежать дублирования ещё не раскрытых подформул в ⊕ и ↔.
    /// </summary>
    private static bool TryRewriteOneBottomUp(
        BoolFormula node,
        out BoolFormula rewritten,
        out RewriteHit hit)
    {
        switch (node)
        {
            case Var or Const:
                rewritten = node;
                hit = default;
                return false;

            case Not n:
                if (TryRewriteOneBottomUp(n.Inner, out var innerNext, out hit))
                {
                    rewritten = new Not(innerNext);
                    return true;
                }
                rewritten = node;
                return false;

            case And a:
                if (TryRewriteOneBottomUp(a.Left, out var andLeft, out hit))
                {
                    rewritten = new And(andLeft, a.Right);
                    return true;
                }
                if (TryRewriteOneBottomUp(a.Right, out var andRight, out hit))
                {
                    rewritten = new And(a.Left, andRight);
                    return true;
                }
                rewritten = node;
                return false;

            case Or o:
                if (TryRewriteOneBottomUp(o.Left, out var orLeft, out hit))
                {
                    rewritten = new Or(orLeft, o.Right);
                    return true;
                }
                if (TryRewriteOneBottomUp(o.Right, out var orRight, out hit))
                {
                    rewritten = new Or(o.Left, orRight);
                    return true;
                }
                rewritten = node;
                return false;

            case Imp i:
                if (TryRewriteOneBottomUp(i.Left, out var impLeft, out hit))
                {
                    rewritten = new Imp(impLeft, i.Right);
                    return true;
                }
                if (TryRewriteOneBottomUp(i.Right, out var impRight, out hit))
                {
                    rewritten = new Imp(i.Left, impRight);
                    return true;
                }
                rewritten = new Or(new Not(i.Left), i.Right);
                hit = new RewriteHit(
                    BasisRewriteRule.Implication,
                    "Разворачивание импликации (A → B ≡ ¬A ∨ B)",
                    i,
                    rewritten);
                return true;

            case Xor x:
                if (TryRewriteOneBottomUp(x.Left, out var xorLeft, out hit))
                {
                    rewritten = new Xor(xorLeft, x.Right);
                    return true;
                }
                if (TryRewriteOneBottomUp(x.Right, out var xorRight, out hit))
                {
                    rewritten = new Xor(x.Left, xorRight);
                    return true;
                }
                rewritten = new Or(
                    new And(x.Left, new Not(x.Right)),
                    new And(new Not(x.Left), x.Right));
                hit = new RewriteHit(
                    BasisRewriteRule.Xor,
                    "Разворачивание исключающего ИЛИ (A ⊕ B ≡ (A ∧ ¬B) ∨ (¬A ∧ B))",
                    x,
                    rewritten);
                return true;

            case Eq e:
                if (TryRewriteOneBottomUp(e.Left, out var eqLeft, out hit))
                {
                    rewritten = new Eq(eqLeft, e.Right);
                    return true;
                }
                if (TryRewriteOneBottomUp(e.Right, out var eqRight, out hit))
                {
                    rewritten = new Eq(e.Left, eqRight);
                    return true;
                }
                rewritten = new Or(
                    new And(e.Left, e.Right),
                    new And(new Not(e.Left), new Not(e.Right)));
                hit = new RewriteHit(
                    BasisRewriteRule.Equivalence,
                    "Разворачивание эквивалентности ((A = B) ≡ (A ∧ B) ∨ (¬A ∧ ¬B))",
                    e,
                    rewritten);
                return true;

            default:
                throw new ArgumentException($"Неизвестный узел формулы: {node.GetType().Name}", nameof(node));
        }
    }

    private static string FormatTrace(string originalText, string basisText, IReadOnlyList<BasisRewriteStep> steps)
    {
        if (steps.Count == 0)
            return $"Формула уже записана в базисе {{¬, ∧, ∨}}: {basisText}";

        var sb = new StringBuilder();
        sb.AppendLine($"Исходная формула: {originalText}");
        sb.AppendLine(new string('-', 50));

        foreach (var step in steps)
        {
            sb.AppendLine($"Шаг {step.StepNumber}. {step.RuleTitle}:");
            sb.AppendLine($"  • Замена: {step.OriginalSubformula}  ⇒  {step.RewrittenSubformula}");
            sb.AppendLine($"  • Итог:   {step.FormulaAfter}");
            sb.AppendLine();
        }

        sb.Append($"В базисе {{¬, ∧, ∨}}: {basisText}");
        return sb.ToString();
    }
}
