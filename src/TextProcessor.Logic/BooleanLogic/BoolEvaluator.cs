namespace TextProcessor.Logic.BooleanLogic;

/// <summary>
/// Скомпилированная булева формула: упорядоченный по алфавиту список переменных
/// и делегат вычисления по массиву значений переменных.
/// </summary>
/// <param name="Variables">Переменные формулы в алфавитном порядке (x₁ — старший индекс 0)</param>
/// <param name="Evaluate">Делегат вычисления значения формулы на наборе длины не меньше <see cref="Variables"/>.Count</param>
public sealed record CompiledBoolFormula(
    IReadOnlyList<string> Variables,
    Func<bool[], bool> Evaluate);

/// <summary>
/// Вычислитель булевых формул и ОПЗ через делегаты <see cref="Func{T, TResult}"/>.
/// </summary>
public static class BoolEvaluator
{
    /// <summary>
    /// Максимальное число переменных для полного перебора <see cref="EvaluateAll(Func{bool[], bool}, int)"/>.
    /// </summary>
    public const int MaxExhaustiveVariables = 20;

    /// <summary>
    /// Извлекает уникальные имена переменных из дерева формулы в алфавитном порядке.
    /// </summary>
    public static IReadOnlyList<string> ExtractVariables(BoolFormula formula)
    {
        ArgumentNullException.ThrowIfNull(formula);

        var set = new SortedSet<string>(StringComparer.Ordinal);
        CollectVariables(formula, set);
        return set.ToArray();
    }

    /// <summary>
    /// Извлекает уникальные имена переменных из потока токенов (или ОПЗ) в алфавитном порядке.
    /// </summary>
    public static IReadOnlyList<string> ExtractVariables(IEnumerable<BoolToken> tokens)
    {
        ArgumentNullException.ThrowIfNull(tokens);

        var set = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var token in tokens)
        {
            if (token.Kind == BoolTokenKind.Var)
                set.Add(token.Text);
        }
        return set.ToArray();
    }

    /// <summary>
    /// Компилирует дерево формулы в делегат <see cref="Func{T, TResult}"/> со списком переменных по алфавиту.
    /// </summary>
    public static CompiledBoolFormula Compile(BoolFormula formula)
    {
        var variables = ExtractVariables(formula);
        var evaluate = Compile(formula, variables);
        return new CompiledBoolFormula(variables, evaluate);
    }

    /// <summary>
    /// Компилирует дерево формулы в делегат <see cref="Func{T, TResult}"/> для заданного порядка переменных.
    /// </summary>
    public static Func<bool[], bool> Compile(BoolFormula formula, IReadOnlyList<string> variableOrder)
    {
        ArgumentNullException.ThrowIfNull(formula);
        ArgumentNullException.ThrowIfNull(variableOrder);

        var indexMap = BuildIndexMap(variableOrder);
        var root = CompileNode(formula, indexMap);
        int required = variableOrder.Count;

        return env =>
        {
            ArgumentNullException.ThrowIfNull(env);
            if (env.Length < required)
                throw new ArgumentException($"Ожидалось не менее {required} значений переменных, получено {env.Length}.", nameof(env));
            return root(env);
        };
    }

    /// <summary>
    /// Компилирует ОПЗ в делегат <see cref="Func{T, TResult}"/> со списком переменных по алфавиту.
    /// </summary>
    public static CompiledBoolFormula CompileRpn(IReadOnlyList<BoolToken> rpn)
    {
        var variables = ExtractVariables(rpn);
        var evaluate = CompileRpn(rpn, variables);
        return new CompiledBoolFormula(variables, evaluate);
    }

    /// <summary>
    /// Компилирует ОПЗ в делегат <see cref="Func{T, TResult}"/> для заданного порядка переменных.
    /// </summary>
    public static Func<bool[], bool> CompileRpn(IReadOnlyList<BoolToken> rpn, IReadOnlyList<string> variableOrder)
    {
        ArgumentNullException.ThrowIfNull(rpn);
        ArgumentNullException.ThrowIfNull(variableOrder);

        var indexMap = BuildIndexMap(variableOrder);
        var stack = new Stack<Func<bool[], bool>>();

        foreach (var token in rpn)
        {
            switch (token.Kind)
            {
                case BoolTokenKind.Const:
                {
                    bool value = token.Text == "1";
                    stack.Push(_ => value);
                    break;
                }

                case BoolTokenKind.Var:
                {
                    if (!indexMap.TryGetValue(token.Text, out int idx))
                        throw new ArgumentException($"Переменная '{token.Text}' отсутствует в переданном списке переменных.", nameof(variableOrder));
                    stack.Push(env => env[idx]);
                    break;
                }

                case BoolTokenKind.Not:
                {
                    if (stack.Count < 1)
                        throw new ArgumentException($"Некорректная ОПЗ: недостаточно операндов для '{token.Text}'.", nameof(rpn));
                    var inner = stack.Pop();
                    stack.Push(env => !inner(env));
                    break;
                }

                case BoolTokenKind.And:
                case BoolTokenKind.Or:
                case BoolTokenKind.Xor:
                case BoolTokenKind.Imp:
                case BoolTokenKind.Eq:
                {
                    if (stack.Count < 2)
                        throw new ArgumentException($"Некорректная ОПЗ: недостаточно операндов для '{token.Text}'.", nameof(rpn));
                    var right = stack.Pop();
                    var left = stack.Pop();

                    Func<bool[], bool> combined = token.Kind switch
                    {
                        BoolTokenKind.And => env => left(env) && right(env),
                        BoolTokenKind.Or => env => left(env) || right(env),
                        BoolTokenKind.Xor => env => left(env) ^ right(env),
                        BoolTokenKind.Imp => env => !left(env) || right(env),
                        BoolTokenKind.Eq => env => left(env) == right(env),
                        _ => throw new InvalidOperationException(),
                    };
                    stack.Push(combined);
                    break;
                }

                default:
                    throw new ArgumentException($"Недопустимый токен в ОПЗ: {token.Kind}.", nameof(rpn));
            }
        }

        if (stack.Count != 1)
            throw new ArgumentException($"Некорректная ОПЗ: ожидался 1 корневой узел, получено {stack.Count}.", nameof(rpn));

        var root = stack.Pop();
        int required = variableOrder.Count;

        return env =>
        {
            ArgumentNullException.ThrowIfNull(env);
            if (env.Length < required)
                throw new ArgumentException($"Ожидалось не менее {required} значений переменных, получено {env.Length}.", nameof(env));
            return root(env);
        };
    }

    /// <summary>
    /// Прогоняет делегат на всех <c>2^n</c> наборах значений переменных.
    /// Строка <c>t</c> соответствует двоичной записи набора, где <c>args[0]</c> — старший бит.
    /// </summary>
    public static bool[] EvaluateAll(Func<bool[], bool> evaluator, int variableCount)
    {
        ArgumentNullException.ThrowIfNull(evaluator);
        if (variableCount < 0 || variableCount > MaxExhaustiveVariables)
            throw new ArgumentOutOfRangeException(
                nameof(variableCount),
                $"Количество переменных должно быть в диапазоне [0, {MaxExhaustiveVariables}].");

        int rowCount = 1 << variableCount;
        var results = new bool[rowCount];
        var args = new bool[variableCount];

        for (int t = 0; t < rowCount; t++)
        {
            for (int i = 0; i < variableCount; i++)
            {
                args[i] = ((t >> (variableCount - 1 - i)) & 1) == 1;
            }
            results[t] = evaluator(args);
        }

        return results;
    }

    /// <summary>
    /// Прогоняет дерево формулы на всех <c>2^n</c> наборах значений её переменных.
    /// </summary>
    public static bool[] EvaluateAll(BoolFormula formula)
    {
        var compiled = Compile(formula);
        return EvaluateAll(compiled.Evaluate, compiled.Variables.Count);
    }

    /// <summary>
    /// Прогоняет ОПЗ на всех <c>2^n</c> наборах значений её переменных.
    /// </summary>
    public static bool[] EvaluateAll(IReadOnlyList<BoolToken> rpn)
    {
        var compiled = CompileRpn(rpn);
        return EvaluateAll(compiled.Evaluate, compiled.Variables.Count);
    }

    private static void CollectVariables(BoolFormula formula, SortedSet<string> target)
    {
        switch (formula)
        {
            case Const:
                break;
            case Var v:
                target.Add(v.Name);
                break;
            case Not n:
                CollectVariables(n.Inner, target);
                break;
            case And a:
                CollectVariables(a.Left, target);
                CollectVariables(a.Right, target);
                break;
            case Or o:
                CollectVariables(o.Left, target);
                CollectVariables(o.Right, target);
                break;
            case Xor x:
                CollectVariables(x.Left, target);
                CollectVariables(x.Right, target);
                break;
            case Imp i:
                CollectVariables(i.Left, target);
                CollectVariables(i.Right, target);
                break;
            case Eq e:
                CollectVariables(e.Left, target);
                CollectVariables(e.Right, target);
                break;
            default:
                throw new ArgumentException($"Неизвестный узел формулы: {formula.GetType().Name}", nameof(formula));
        }
    }

    private static Dictionary<string, int> BuildIndexMap(IReadOnlyList<string> variableOrder)
    {
        var map = new Dictionary<string, int>(variableOrder.Count, StringComparer.Ordinal);
        for (int i = 0; i < variableOrder.Count; i++)
        {
            string name = variableOrder[i];
            if (string.IsNullOrEmpty(name))
                throw new ArgumentException("Имя переменной не может быть пустым.", nameof(variableOrder));
            if (!map.TryAdd(name, i))
                throw new ArgumentException($"Список переменных содержит дубликат '{name}'.", nameof(variableOrder));
        }
        return map;
    }

    private static Func<bool[], bool> CompileNode(BoolFormula formula, Dictionary<string, int> indexMap)
    {
        switch (formula)
        {
            case Const c:
                return _ => c.Value;

            case Var v:
                if (!indexMap.TryGetValue(v.Name, out int idx))
                    throw new ArgumentException($"Переменная '{v.Name}' отсутствует в переданном списке переменных.");
                return env => env[idx];

            case Not n:
            {
                var inner = CompileNode(n.Inner, indexMap);
                return env => !inner(env);
            }

            case And a:
            {
                var left = CompileNode(a.Left, indexMap);
                var right = CompileNode(a.Right, indexMap);
                return env => left(env) && right(env);
            }

            case Or o:
            {
                var left = CompileNode(o.Left, indexMap);
                var right = CompileNode(o.Right, indexMap);
                return env => left(env) || right(env);
            }

            case Xor x:
            {
                var left = CompileNode(x.Left, indexMap);
                var right = CompileNode(x.Right, indexMap);
                return env => left(env) ^ right(env);
            }

            case Imp i:
            {
                var left = CompileNode(i.Left, indexMap);
                var right = CompileNode(i.Right, indexMap);
                return env => !left(env) || right(env);
            }

            case Eq e:
            {
                var left = CompileNode(e.Left, indexMap);
                var right = CompileNode(e.Right, indexMap);
                return env => left(env) == right(env);
            }

            default:
                throw new ArgumentException($"Неизвестный узел формулы: {formula.GetType().Name}", nameof(formula));
        }
    }
}
