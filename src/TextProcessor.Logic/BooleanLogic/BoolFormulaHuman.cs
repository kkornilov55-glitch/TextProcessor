namespace TextProcessor.Logic.BooleanLogic;

/// <summary>Пояснение формулы словами по-русски (как в ЛР-1 и ЛР-2).</summary>
public static class BoolFormulaHuman
{
    public static string Describe(BoolFormula formula)
    {
        ArgumentNullException.ThrowIfNull(formula);
        return Render(formula);
    }

    private static string Render(BoolFormula formula) => formula switch
    {
        Var variable => variable.Name,
        Const constant => constant.Value ? "истина" : "ложь",
        Not not => $"не {Wrap(not.Inner)}",
        And and => $"{Wrap(and.Left)} и {Wrap(and.Right)}",
        Or or => $"{Wrap(or.Left)} или {Wrap(or.Right)}",
        Xor xor => $"{Wrap(xor.Left)} или {Wrap(xor.Right)}, но не оба",
        Imp imp => $"если {Wrap(imp.Left)}, то {Wrap(imp.Right)}",
        Eq eq => $"{Wrap(eq.Left)} тогда и только тогда, когда {Wrap(eq.Right)}",
        _ => throw new ArgumentException($"Неизвестный узел формулы: {formula.GetType().Name}.", nameof(formula))
    };

    private static string Wrap(BoolFormula formula) => formula is And or Or or Xor or Imp or Eq
        ? $"({Render(formula)})"
        : Render(formula);
}
