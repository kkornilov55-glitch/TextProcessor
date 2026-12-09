namespace TextProcessor.Logic.BooleanLogic;

/// <summary>
/// Нотация печати булевой формулы.
/// </summary>
public enum BoolNotation
{
    /// <summary>Символы логики: ¬, ∧, ∨, ⊕, →, ↔</summary>
    Unicode,

    /// <summary>ASCII-операторы: !, &amp;, |, ^, -&gt;, =</summary>
    Ascii,
}

/// <summary>
/// Форматирование булевых формул в строку с минимально необходимыми скобками
/// и сохранением точной структуры дерева при повторном разборе.
/// </summary>
public static class BoolPrinter
{
    private const int PEq = 1;
    private const int PImp = 2;
    private const int POr = 3;
    private const int PXor = 4;
    private const int PAnd = 5;
    private const int PNot = 6;
    private const int PAtom = 7;

    /// <summary>
    /// Печатает формулу с минимальным количеством скобок.
    /// </summary>
    public static string Print(BoolFormula formula, BoolNotation notation = BoolNotation.Unicode)
    {
        ArgumentNullException.ThrowIfNull(formula);
        return Format(formula, notation).Text;
    }

    /// <summary>
    /// Печатает поток токенов обратной польской записи (ОПЗ) через пробел.
    /// </summary>
    public static string PrintRpn(IReadOnlyList<BoolToken> rpn)
    {
        ArgumentNullException.ThrowIfNull(rpn);
        return string.Join(" ", rpn.Select(t => t.Text));
    }

    private static string Operand(BoolFormula formula, int minPrecedence, BoolNotation notation)
    {
        var (text, prec) = Format(formula, notation);
        return prec < minPrecedence ? $"({text})" : text;
    }

    private static (string Text, int Prec) Format(BoolFormula formula, BoolNotation notation) => formula switch
    {
        Const c => (c.Value ? "1" : "0", PAtom),
        Var v => (v.Name, PAtom),

        Not n => (
            $"{NotSymbol(notation)}{Operand(n.Inner, PNot, notation)}",
            PNot),

        And a => (
            $"{Operand(a.Left, PAnd, notation)} {AndSymbol(notation)} {Operand(a.Right, PAnd + 1, notation)}",
            PAnd),

        Xor x => (
            $"{Operand(x.Left, PXor, notation)} {XorSymbol(notation)} {Operand(x.Right, PXor + 1, notation)}",
            PXor),

        Or o => (
            $"{Operand(o.Left, POr, notation)} {OrSymbol(notation)} {Operand(o.Right, POr + 1, notation)}",
            POr),

        // Импликация правоассоциативна: (A -> B) -> C требует скобок слева, A -> (B -> C) — нет.
        Imp i => (
            $"{Operand(i.Left, PImp + 1, notation)} {ImpSymbol(notation)} {Operand(i.Right, PImp, notation)}",
            PImp),

        Eq e => (
            $"{Operand(e.Left, PEq, notation)} {EqSymbol(notation)} {Operand(e.Right, PEq + 1, notation)}",
            PEq),

        _ => throw new ArgumentException($"Неизвестный узел формулы: {formula.GetType().Name}", nameof(formula)),
    };

    private static string NotSymbol(BoolNotation notation) => notation == BoolNotation.Unicode ? "¬" : "!";
    private static string AndSymbol(BoolNotation notation) => notation == BoolNotation.Unicode ? "∧" : "&";
    private static string OrSymbol(BoolNotation notation) => notation == BoolNotation.Unicode ? "∨" : "|";
    private static string XorSymbol(BoolNotation notation) => notation == BoolNotation.Unicode ? "⊕" : "^";
    private static string ImpSymbol(BoolNotation notation) => notation == BoolNotation.Unicode ? "→" : "->";
    private static string EqSymbol(BoolNotation notation) => notation == BoolNotation.Unicode ? "↔" : "=";
}
