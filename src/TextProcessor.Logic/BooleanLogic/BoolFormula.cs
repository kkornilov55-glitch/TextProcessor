namespace TextProcessor.Logic.BooleanLogic;

/// <summary>
/// Базовый узел AST булевой формулы.
/// </summary>
public abstract record BoolFormula;

/// <summary>
/// Логическая переменная.
/// </summary>
/// <param name="Name">Имя переменной</param>
public sealed record Var(string Name) : BoolFormula;

/// <summary>
/// Логическая константа (<c>false</c> = 0, <c>true</c> = 1).
/// </summary>
/// <param name="Value">Значение константы</param>
public sealed record Const(bool Value) : BoolFormula;

/// <summary>
/// Логическое отрицание (¬A).
/// </summary>
/// <param name="Inner">Операнд</param>
public sealed record Not(BoolFormula Inner) : BoolFormula;

/// <summary>
/// Конъюнкция (A ∧ B).
/// </summary>
/// <param name="Left">Левый операнд</param>
/// <param name="Right">Правый операнд</param>
public sealed record And(BoolFormula Left, BoolFormula Right) : BoolFormula;

/// <summary>
/// Дизъюнкция (A ∨ B).
/// </summary>
/// <param name="Left">Левый операнд</param>
/// <param name="Right">Правый операнд</param>
public sealed record Or(BoolFormula Left, BoolFormula Right) : BoolFormula;

/// <summary>
/// Исключающее ИЛИ (A ⊕ B).
/// </summary>
/// <param name="Left">Левый операнд</param>
/// <param name="Right">Правый операнд</param>
public sealed record Xor(BoolFormula Left, BoolFormula Right) : BoolFormula;

/// <summary>
/// Импликация (A → B).
/// </summary>
/// <param name="Left">Посылка (A)</param>
/// <param name="Right">Следствие (B)</param>
public sealed record Imp(BoolFormula Left, BoolFormula Right) : BoolFormula;

/// <summary>
/// Эквивалентность (A ↔ B).
/// </summary>
/// <param name="Left">Левый операнд</param>
/// <param name="Right">Правый операнд</param>
public sealed record Eq(BoolFormula Left, BoolFormula Right) : BoolFormula;
