using TextProcessor.Logic.AbstractSyntaxTree;

namespace TextProcessor.Logic.BooleanLogic;

/// <summary>
/// Результат полного разбора булевой формулы: AST, обратная польская запись (ОПЗ)
/// и отсортированный по алфавиту список переменных.
/// </summary>
public sealed record ParsedBoolFormula(
    BoolFormula Formula,
    IReadOnlyList<BoolToken> Rpn,
    IReadOnlyList<string> Variables);

/// <summary>
/// Парсер булевых формул на основе алгоритма сортировочной станции (ОПЗ).
/// Приоритеты операторов (от высшего к низшему): ! &gt; &amp; &gt; ^ &gt; | &gt; -&gt; &gt; =,
/// где ! и -&gt; правоассоциативны, остальные бинарные операторы левоассоциативны.
/// </summary>
public static class BoolParser
{
    public static int GetPrecedence(BoolTokenKind kind) => kind switch
    {
        BoolTokenKind.Eq => 1,
        BoolTokenKind.Imp => 2,
        BoolTokenKind.Or => 3,
        BoolTokenKind.Xor => 4,
        BoolTokenKind.And => 5,
        BoolTokenKind.Not => 6,
        _ => 0,
    };

    public static bool IsRightAssociative(BoolTokenKind kind) =>
        kind is BoolTokenKind.Not or BoolTokenKind.Imp;

    public static bool IsBinaryOperator(BoolTokenKind kind) =>
        kind is BoolTokenKind.And or BoolTokenKind.Or or BoolTokenKind.Xor or BoolTokenKind.Imp or BoolTokenKind.Eq;

    /// <summary>
    /// Выполняет лексический анализ и переводит формулу в обратную польскую запись (ОПЗ).
    /// </summary>
    public static ParseResult<IReadOnlyList<BoolToken>> ToRpn(string? source) =>
        ToRpn(BoolLexer.Tokenize(source));

    /// <summary>
    /// Переводит поток токенов в обратную польскую запись (ОПЗ) алгоритмом сортировочной станции.
    /// </summary>
    public static ParseResult<IReadOnlyList<BoolToken>> ToRpn(BoolLexResult lexResult)
    {
        ArgumentNullException.ThrowIfNull(lexResult);

        if (!lexResult.Ok)
        {
            var lexErrors = lexResult.Errors
                .Select(e => new ParseError(e.Message, e.Pos))
                .ToList();
            return new ParseResult<IReadOnlyList<BoolToken>>(null, lexErrors);
        }

        var tokens = lexResult.Tokens;
        var output = new List<BoolToken>(tokens.Count);
        var opStack = new Stack<BoolToken>();
        bool expectingOperand = true;
        BoolTokenKind? prevKind = null;

        foreach (var token in tokens)
        {
            switch (token.Kind)
            {
                case BoolTokenKind.Const:
                case BoolTokenKind.Var:
                    if (!expectingOperand)
                        return Fail($"Пропущен оператор перед '{token.Text}'", token.Pos);

                    output.Add(token);
                    expectingOperand = false;
                    break;

                case BoolTokenKind.Not:
                    if (!expectingOperand)
                        return Fail($"Пропущен оператор перед '{token.Text}'", token.Pos);

                    // Унарный префиксный оператор правоассоциативен и имеет наивысший приоритет
                    opStack.Push(token);
                    expectingOperand = true;
                    break;

                case BoolTokenKind.And:
                case BoolTokenKind.Or:
                case BoolTokenKind.Xor:
                case BoolTokenKind.Imp:
                case BoolTokenKind.Eq:
                {
                    if (expectingOperand)
                        return Fail($"Пропущен операнд перед оператором '{token.Text}'", token.Pos);

                    int prec = GetPrecedence(token.Kind);
                    bool rightAssoc = IsRightAssociative(token.Kind);

                    while (opStack.Count > 0 && opStack.Peek().Kind != BoolTokenKind.LParen)
                    {
                        var top = opStack.Peek();
                        int topPrec = GetPrecedence(top.Kind);
                        if (topPrec > prec || (topPrec == prec && !rightAssoc))
                        {
                            output.Add(opStack.Pop());
                        }
                        else
                        {
                            break;
                        }
                    }

                    opStack.Push(token);
                    expectingOperand = true;
                    break;
                }

                case BoolTokenKind.LParen:
                    if (!expectingOperand)
                        return Fail("Пропущен оператор перед '('", token.Pos);

                    opStack.Push(token);
                    expectingOperand = true;
                    break;

                case BoolTokenKind.RParen:
                    if (expectingOperand)
                    {
                        string msg = prevKind == BoolTokenKind.LParen
                            ? "Пустые скобки '()': ожидалась формула"
                            : "Пропущен операнд перед ')'";
                        return Fail(msg, token.Pos);
                    }

                    while (opStack.Count > 0 && opStack.Peek().Kind != BoolTokenKind.LParen)
                    {
                        output.Add(opStack.Pop());
                    }

                    if (opStack.Count == 0)
                        return Fail("Лишняя закрывающая скобка ')'", token.Pos);

                    opStack.Pop(); // удаляем '('
                    expectingOperand = false;
                    break;

                case BoolTokenKind.Eof:
                    if (expectingOperand)
                    {
                        string msg = tokens.Count <= 1
                            ? "Формула не может быть пустой"
                            : "Пропущен операнд в конце формулы";
                        return Fail(msg, token.Pos);
                    }

                    while (opStack.Count > 0)
                    {
                        var op = opStack.Pop();
                        if (op.Kind == BoolTokenKind.LParen)
                            return Fail("Незакрытая скобка '(' — отсутствует ')'", op.Pos);

                        output.Add(op);
                    }
                    break;

                default:
                    return Fail($"Неизвестный токен '{token.Text}'", token.Pos);
            }

            prevKind = token.Kind;
        }

        return new ParseResult<IReadOnlyList<BoolToken>>(output, Array.Empty<ParseError>());
    }

    /// <summary>
    /// Строит дерево <see cref="BoolFormula"/> из корректной обратной польской записи (ОПЗ).
    /// </summary>
    public static BoolFormula BuildTree(IReadOnlyList<BoolToken> rpn)
    {
        ArgumentNullException.ThrowIfNull(rpn);

        var stack = new Stack<BoolFormula>();
        foreach (var token in rpn)
        {
            switch (token.Kind)
            {
                case BoolTokenKind.Const:
                    stack.Push(new Const(token.Text == "1"));
                    break;

                case BoolTokenKind.Var:
                    stack.Push(new Var(token.Text));
                    break;

                case BoolTokenKind.Not:
                {
                    if (stack.Count < 1)
                        throw new ArgumentException($"Некорректная ОПЗ: недостаточно операндов для '{token.Text}'.", nameof(rpn));
                    var inner = stack.Pop();
                    stack.Push(new Not(inner));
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
                    BoolFormula node = token.Kind switch
                    {
                        BoolTokenKind.And => new And(left, right),
                        BoolTokenKind.Or => new Or(left, right),
                        BoolTokenKind.Xor => new Xor(left, right),
                        BoolTokenKind.Imp => new Imp(left, right),
                        BoolTokenKind.Eq => new Eq(left, right),
                        _ => throw new InvalidOperationException(),
                    };
                    stack.Push(node);
                    break;
                }

                default:
                    throw new ArgumentException($"Недопустимый токен в ОПЗ: {token.Kind}.", nameof(rpn));
            }
        }

        if (stack.Count != 1)
            throw new ArgumentException($"Некорректная ОПЗ: ожидался 1 корневой узел, получено {stack.Count}.", nameof(rpn));

        return stack.Pop();
    }

    /// <summary>
    /// Разбирает строку булевой формулы в дерево <see cref="BoolFormula"/>.
    /// </summary>
    public static ParseResult<BoolFormula> Parse(string? source) =>
        Parse(BoolLexer.Tokenize(source));

    /// <summary>
    /// Разбирает результат лексического анализа в дерево <see cref="BoolFormula"/>.
    /// </summary>
    public static ParseResult<BoolFormula> Parse(BoolLexResult lexResult)
    {
        var rpnResult = ToRpn(lexResult);
        if (!rpnResult.Ok || rpnResult.Value is null)
            return new ParseResult<BoolFormula>(null, rpnResult.Errors);

        var tree = BuildTree(rpnResult.Value);
        return new ParseResult<BoolFormula>(tree, Array.Empty<ParseError>());
    }

    /// <summary>
    /// Разбирает строку формулы и возвращает AST, ОПЗ и отсортированный по алфавиту список переменных.
    /// </summary>
    public static ParseResult<ParsedBoolFormula> ParseDetailed(string? source) =>
        ParseDetailed(BoolLexer.Tokenize(source));

    /// <summary>
    /// Разбирает поток токенов и возвращает AST, ОПЗ и отсортированный по алфавиту список переменных.
    /// </summary>
    public static ParseResult<ParsedBoolFormula> ParseDetailed(BoolLexResult lexResult)
    {
        var rpnResult = ToRpn(lexResult);
        if (!rpnResult.Ok || rpnResult.Value is null)
            return new ParseResult<ParsedBoolFormula>(null, rpnResult.Errors);

        var rpn = rpnResult.Value;
        var tree = BuildTree(rpn);
        var vars = BoolEvaluator.ExtractVariables(tree);
        return new ParseResult<ParsedBoolFormula>(
            new ParsedBoolFormula(tree, rpn, vars),
            Array.Empty<ParseError>());
    }

    private static ParseResult<IReadOnlyList<BoolToken>> Fail(string message, SourcePos pos) =>
        new(null, new[] { new ParseError(message, pos) });
}
