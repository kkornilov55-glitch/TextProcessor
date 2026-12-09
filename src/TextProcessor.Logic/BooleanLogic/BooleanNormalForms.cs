namespace TextProcessor.Logic.BooleanLogic;

public enum BooleanNormalFormKind
{
    Dnf,
    Cnf
}

/// <summary>
/// Совершенная нормальная форма: текст в базисе {¬, ∧, ∨}, дерево и счётчики по п. 4.4.
/// <see cref="ClauseCount"/> — конъюнкты для ДНФ и дизъюнкты для КНФ.
/// </summary>
public sealed record BooleanNormalForm(
    BooleanNormalFormKind Kind,
    BoolFormula Formula,
    string Text,
    int ClauseCount,
    int LiteralCount)
{
    public string ClauseNoun => this.Kind == BooleanNormalFormKind.Dnf
        ? BooleanText.Plural(this.ClauseCount, "конъюнкт", "конъюнкта", "конъюнктов")
        : BooleanText.Plural(this.ClauseCount, "дизъюнкт", "дизъюнкта", "дизъюнктов");

    public string ClausesText => $"{this.ClauseCount} {this.ClauseNoun}";

    public string LiteralsText =>
        $"{this.LiteralCount} {BooleanText.Plural(this.LiteralCount, "литерал", "литерала", "литералов")}";

    public string CostText => $"{this.ClausesText}, {this.LiteralsText}";
}

/// <summary>
/// Совершенные ДНФ и КНФ по таблице истинности.
/// ДНФ собирается по строкам f=1, КНФ — по строкам f=0.
/// </summary>
public static class BooleanNormalForms
{
    public static BooleanNormalForm Dnf(BooleanFunction function)
    {
        ArgumentNullException.ThrowIfNull(function);

        if (function.VariableCount == 0)
            return ConstantForm(BooleanNormalFormKind.Dnf, function.Values[0]);

        var terms = new List<BoolFormula>();
        for (int t = 0; t < function.RowCount; t++)
        {
            if (function.Values[t])
                terms.Add(Minterm(function.Variables, t));
        }

        if (terms.Count == 0)
            return new BooleanNormalForm(BooleanNormalFormKind.Dnf, new Const(false), "0", 0, 0);

        BoolFormula formula = Join(terms, conjunction: false, identity: false);
        return new BooleanNormalForm(
            BooleanNormalFormKind.Dnf,
            formula,
            BoolPrinter.Print(formula),
            terms.Count,
            terms.Count * function.VariableCount);
    }

    public static BooleanNormalForm Cnf(BooleanFunction function)
    {
        ArgumentNullException.ThrowIfNull(function);

        if (function.VariableCount == 0)
            return ConstantForm(BooleanNormalFormKind.Cnf, function.Values[0]);

        var clauses = new List<BoolFormula>();
        for (int t = 0; t < function.RowCount; t++)
        {
            if (!function.Values[t])
                clauses.Add(Maxterm(function.Variables, t));
        }

        if (clauses.Count == 0)
            return new BooleanNormalForm(BooleanNormalFormKind.Cnf, new Const(true), "1", 0, 0);

        BoolFormula formula = Join(clauses, conjunction: true, identity: true);
        return new BooleanNormalForm(
            BooleanNormalFormKind.Cnf,
            formula,
            BoolPrinter.Print(formula),
            clauses.Count,
            clauses.Count * function.VariableCount);
    }

    public static (BooleanNormalForm Dnf, BooleanNormalForm Cnf) Build(BooleanFunction function)
        => (Dnf(function), Cnf(function));

    /// <summary>Совершенный конъюнкт: переменная без отрицания при 1 и с отрицанием при 0.</summary>
    private static BoolFormula Minterm(IReadOnlyList<string> variables, int row)
    {
        var literals = new List<BoolFormula>(variables.Count);
        for (int i = 0; i < variables.Count; i++)
        {
            bool value = Bit(row, variables.Count, i);
            var variable = new Var(variables[i]);
            literals.Add(value ? variable : new Not(variable));
        }

        return Join(literals, conjunction: true, identity: true);
    }

    /// <summary>Совершенный дизъюнкт: переменная без отрицания при 0 и с отрицанием при 1.</summary>
    private static BoolFormula Maxterm(IReadOnlyList<string> variables, int row)
    {
        var literals = new List<BoolFormula>(variables.Count);
        for (int i = 0; i < variables.Count; i++)
        {
            bool value = Bit(row, variables.Count, i);
            var variable = new Var(variables[i]);
            literals.Add(value ? new Not(variable) : variable);
        }

        return Join(literals, conjunction: false, identity: false);
    }

    private static BoolFormula Join(IReadOnlyList<BoolFormula> parts, bool conjunction, bool identity)
    {
        if (parts.Count == 0)
            return new Const(identity);

        BoolFormula result = parts[0];
        for (int i = 1; i < parts.Count; i++)
            result = conjunction ? new And(result, parts[i]) : new Or(result, parts[i]);

        return result;
    }

    private static BooleanNormalForm ConstantForm(BooleanNormalFormKind kind, bool value) => new(
        kind,
        new Const(value),
        value ? "1" : "0",
        ClauseCountForConstant(kind, value),
        0);

    private static int ClauseCountForConstant(BooleanNormalFormKind kind, bool value) => kind switch
    {
        BooleanNormalFormKind.Dnf => value ? 1 : 0,
        BooleanNormalFormKind.Cnf => value ? 0 : 1,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Неизвестная нормальная форма.")
    };

    private static bool Bit(int row, int variableCount, int index)
        => ((row >> (variableCount - 1 - index)) & 1) == 1;
}
