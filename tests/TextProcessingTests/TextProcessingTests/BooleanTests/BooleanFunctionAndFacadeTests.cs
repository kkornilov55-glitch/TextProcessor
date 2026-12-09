using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using TextProcessor.Logic.BooleanLogic;

namespace TextProcessingTests.BooleanTests
{
    public sealed class BooleanFunctionAndFacadeTests
    {
        [Fact]
        public void Limits_NumberCountAndBounds_AreCorrect()
        {
            Assert.Equal(4096, BooleanFunctionLimits.MaxRows);
            Assert.Equal(new BigInteger(2), BooleanFunctionLimits.NumberCount(0));
            Assert.Equal(new BigInteger(16), BooleanFunctionLimits.NumberCount(2));
            Assert.Equal(new BigInteger(256), BooleanFunctionLimits.NumberCount(3));
            Assert.Equal(BigInteger.Pow(2, 4096), BooleanFunctionLimits.NumberCount(12));

            Assert.Throws<ArgumentOutOfRangeException>(() => BooleanFunctionLimits.NumberCount(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => BooleanFunctionLimits.NumberCount(13));
        }

        [Fact]
        public void VariableNaming_ForCountAndAssignmentForRow_WorkAndValidate()
        {
            Assert.Empty(BoolVariableNaming.ForCount(0));
            Assert.Equal(["p", "q", "r"], BoolVariableNaming.ForCount(3));
            Assert.Equal(["x1", "x2", "x3", "x4", "x5", "x6", "x7", "x8", "x9"], BoolVariableNaming.ForCount(9));
            Assert.Equal([true, false, true], BoolVariableNaming.AssignmentForRow(5, 3));

            Assert.Throws<ArgumentOutOfRangeException>(() => BoolVariableNaming.ForCount(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => BoolVariableNaming.AssignmentForRow(-1, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => BoolVariableNaming.AssignmentForRow(4, 2));
        }

        [Fact]
        public void BooleanFunction_FromNumber_Example3VarsNum11_IsCorrect()
        {
            var fn = BooleanFunction.FromNumber(3, 11);

            Assert.Equal(3, fn.VariableCount);
            Assert.Equal(8, fn.RowCount);
            Assert.Equal(["p", "q", "r"], fn.Variables);
            Assert.Equal("p, q, r", fn.VariablesText);
            Assert.Equal(new BigInteger(11), fn.Number);
            Assert.Equal("00001011", fn.NumberBinaryText);
            Assert.Equal("11010000", fn.ColumnText);
            Assert.Equal("n = 3, num = 11: 11010000", fn.ToString());
            Assert.False(fn.IsConstantZero);
            Assert.False(fn.IsConstantOne);
        }

        [Fact]
        public void BooleanFunction_FromNumber_OutOfRange_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => BooleanFunction.FromNumber(0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => BooleanFunction.FromNumber(13, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => BooleanFunction.FromNumber(2, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => BooleanFunction.FromNumber(2, 16));
        }

        [Fact]
        public void BooleanFunction_FromColumn_InfersVarsAndHandlesConstants()
        {
            var constOne = BooleanFunction.FromColumn([true]);
            Assert.Equal(0, constOne.VariableCount);
            Assert.True(constOne.IsConstantOne);
            Assert.Equal($"f{Environment.NewLine}1", constOne.TableText());

            var andFn = BooleanFunction.FromColumn([false, false, false, true]);
            Assert.Equal(["p", "q"], andFn.Variables);
            Assert.Equal(new BigInteger(8), andFn.Number);
        }

        [Fact]
        public void BooleanFunction_FromColumn_InvalidLengthOrNames_Throws()
        {
            Assert.Throws<ArgumentException>(() => BooleanFunction.FromColumn(Array.Empty<bool>()));
            Assert.Throws<ArgumentException>(() => BooleanFunction.FromColumn([true, false, true]));
            Assert.Throws<ArgumentException>(() => BooleanFunction.FromColumn([true, false], ["p", "q"]));
            Assert.Throws<ArgumentException>(() => BooleanFunction.FromColumn([true, false, false, false], ["p", "p"]));
            Assert.Throws<ArgumentException>(() => BooleanFunction.FromColumn([true, false, false, false], ["p", " "]));
        }

        [Fact]
        public void BooleanFunction_FromFormula_EvaluatesByArrayAndDictionary()
        {
            var formula = BoolParser.Parse("q -> p").Value!;
            var fn = BooleanFunction.FromFormula(formula);

            // Алфавитный порядок: p (старший), q (младший) => столбец 1011
            Assert.Equal(["p", "q"], fn.Variables);
            Assert.Equal("1011", fn.ColumnText);
            Assert.False(fn.Evaluate([false, true]));
            Assert.False(fn.Evaluate(new Dictionary<string, bool> { ["p"] = false, ["q"] = true }));
            Assert.True(fn.Evaluate(new Dictionary<string, bool> { ["p"] = true, ["q"] = false }));

            Assert.Throws<ArgumentException>(() => fn.Evaluate([true]));
            Assert.Throws<ArgumentException>(() => fn.Evaluate(new Dictionary<string, bool> { ["p"] = true }));
        }

        [Fact]
        public void BooleanFunction_ColumnOver_ExtendsFunctionAndRejectsMissingVar()
        {
            var fn = BooleanFunction.FromColumn([false, false, false, true]);

            var extended = fn.ColumnOver(["p", "q", "r"]);
            Assert.Equal([false, false, false, false, false, false, true, true], extended);

            Assert.Throws<ArgumentException>(() => fn.ColumnOver(["p", "r"]));
        }

        [Fact]
        public void BooleanFunction_TableAndTableText_FormatCorrectly()
        {
            var fn = BooleanFunction.FromColumn([false, false, false, true]);

            var rows = fn.Table();
            Assert.Equal(4, rows.Count);
            Assert.Equal("11", rows[3].Bits);
            Assert.Equal("1", rows[3].ValueText);

            string expected = string.Join(
                Environment.NewLine,
                "t | p q | f",
                "----------",
                "0 | 0 0 | 0",
                "1 | 0 1 | 0",
                "2 | 1 0 | 0",
                "3 | 1 1 | 1");

            Assert.Equal(expected, fn.TableText());
        }

        [Fact]
        public void NormalForms_Example3VarsNum11_EquivalentToOriginalWithExactCounts()
        {
            var fn = BooleanFunction.FromNumber(3, 11);
            var (dnf, cnf) = BooleanNormalForms.Build(fn);

            Assert.Equal(3, dnf.ClauseCount);
            Assert.Equal(9, dnf.LiteralCount);
            Assert.Equal("3 конъюнкта, 9 литералов", dnf.CostText);
            Assert.True(BasisRewriter.IsInBasis(dnf.Formula));

            Assert.Equal(5, cnf.ClauseCount);
            Assert.Equal(15, cnf.LiteralCount);
            Assert.Equal("5 дизъюнктов, 15 литералов", cnf.CostText);
            Assert.True(BasisRewriter.IsInBasis(cnf.Formula));

            Assert.True(BooleanEquivalence.Compare(fn, BooleanFunction.FromFormula(dnf.Formula)).AreEquivalent);
            Assert.True(BooleanEquivalence.Compare(fn, BooleanFunction.FromFormula(cnf.Formula)).AreEquivalent);
        }

        [Fact]
        public void NormalForms_ConstantFunctionsWithAndWithoutVariables_HandledCorrectly()
        {
            var (zeroDnf, zeroCnf) = BooleanNormalForms.Build(BooleanFunction.FromNumber(2, 0));
            Assert.Equal("0", zeroDnf.Text);
            Assert.Equal(0, zeroDnf.ClauseCount);
            Assert.Equal(4, zeroCnf.ClauseCount);

            var (oneDnf, oneCnf) = BooleanNormalForms.Build(BooleanFunction.FromNumber(2, 15));
            Assert.Equal(4, oneDnf.ClauseCount);
            Assert.Equal("1", oneCnf.Text);
            Assert.Equal(0, oneCnf.ClauseCount);

            var (constTrueDnf, constTrueCnf) = BooleanNormalForms.Build(BooleanFunction.FromFormula(new Const(true)));
            Assert.Equal((1, 0), (constTrueDnf.ClauseCount, constTrueDnf.LiteralCount));
            Assert.Equal((0, 0), (constTrueCnf.ClauseCount, constTrueCnf.LiteralCount));

            var (constFalseDnf, constFalseCnf) = BooleanNormalForms.Build(BooleanFunction.FromFormula(new Const(false)));
            Assert.Equal((0, 0), (constFalseDnf.ClauseCount, constFalseDnf.LiteralCount));
            Assert.Equal((1, 0), (constFalseCnf.ClauseCount, constFalseCnf.LiteralCount));
        }

        [Fact]
        public void Equivalence_EquivalentWithFictitiousVariable_HasNoCounterExample()
        {
            var left = BooleanFunction.FromFormula(BoolParser.Parse("(p & q) | (p & !q)").Value!);
            var right = BooleanFunction.FromFormula(BoolParser.Parse("p").Value!);

            var result = BooleanEquivalence.Compare(left, right);

            Assert.True(result.AreEquivalent);
            Assert.Null(result.CounterExample);
            Assert.Equal("p, q", result.VariablesText);
            Assert.Equal("Функции эквивалентны: контр-слова нет.", result.AnswerText);
        }

        [Fact]
        public void Equivalence_NonEquivalentFunctions_ReturnsFirstCounterExample()
        {
            var left = BooleanFunction.FromFormula(BoolParser.Parse("p -> q").Value!);
            var right = BooleanFunction.FromFormula(BoolParser.Parse("p & q").Value!);

            var result = BooleanEquivalence.Compare(left, right);

            Assert.False(result.AreEquivalent);
            Assert.NotNull(result.CounterExample);
            Assert.Equal("p=0, q=0", result.CounterExample!.AssignmentText);
            Assert.Equal("(0, 0)", result.CounterExample.ValuesText);
            Assert.Equal("p=0, q=0: слева 1, справа 0", result.CounterExample.Text);
            Assert.Contains("Контр-слово", result.AnswerText);
        }

        [Fact]
        public void Helpers_OperatorHelpAndRussianPlurals_AreAccurate()
        {
            Assert.Equal(6, BooleanOperatorHelp.All.Count);
            Assert.Equal(["¬", "∧", "⊕", "∨", "→", "↔"], BooleanOperatorHelp.ByPrecedence.Select(o => o.Symbol).ToArray());
            Assert.Equal("¬", BooleanOperatorHelp.Get("not").Symbol);
            Assert.Equal("→", BooleanOperatorHelp.Get("->").Symbol);
            Assert.Throws<InvalidOperationException>(() => BooleanOperatorHelp.Get("???"));

            Assert.Equal("литерал", BooleanText.Plural(1, "литерал", "литерала", "литералов"));
            Assert.Equal("литерала", BooleanText.Plural(2, "литерал", "литерала", "литералов"));
            Assert.Equal("литералов", BooleanText.Plural(5, "литерал", "литерала", "литералов"));
            Assert.Equal("литералов", BooleanText.Plural(11, "литерал", "литерала", "литералов"));
            Assert.Equal("литерал", BooleanText.Plural(21, "литерал", "литерала", "литералов"));
        }

        [Fact]
        public void BooleanLogicFacade_ByNumber_ValidatesInputAndSupportsSixVars()
        {
            Assert.False(BooleanLogicFacade.ByNumber("", "11").IsSuccess);
            Assert.False(BooleanLogicFacade.ByNumber("abc", "11").IsSuccess);
            Assert.False(BooleanLogicFacade.ByNumber("3", "").IsSuccess);
            Assert.False(BooleanLogicFacade.ByNumber("0", "0").IsSuccess);
            Assert.False(BooleanLogicFacade.ByNumber("7", "0").IsSuccess);
            Assert.False(BooleanLogicFacade.ByNumber("3", "256").IsSuccess);

            BigInteger max6 = BigInteger.Pow(2, 64) - 1;
            var ok = BooleanLogicFacade.ByNumber("6", max6.ToString());
            Assert.True(ok.IsSuccess);
            Assert.Equal(6, ok.VariableCount);
            Assert.Equal("1", ok.Cnf);
            Assert.Equal(64, ok.DnfClauseCount);
        }

        [Fact]
        public void BooleanLogicFacade_ByFormulaAndByFormulaText_WorkAndEmitWarning()
        {
            var ok = BooleanLogicFacade.ByFormulaText("p | q -> r");
            Assert.True(ok.IsSuccess);
            Assert.Equal("если (p или q), то r", ok.FormulaHuman);
            Assert.Equal("¬(p ∨ q) ∨ r", ok.BasisText);
            Assert.False(ok.HasWarning);

            Assert.False(BooleanLogicFacade.ByFormulaText("p ->").IsSuccess);
            Assert.False(BooleanLogicFacade.ByFormula(null).IsSuccess);

            BoolFormula MakeVars(int count) => Enumerable.Range(1, count)
                .Select(i => (BoolFormula)new Var($"a{i:D2}"))
                .Aggregate((a, b) => new And(a, b));

            var ten = BooleanLogicFacade.ByFormula(MakeVars(10));
            Assert.True(ten.IsSuccess);
            Assert.True(ten.HasWarning);
            Assert.Contains("1024", ten.Warning);

            var thirteen = BooleanLogicFacade.ByFormula(MakeVars(13));
            Assert.False(thirteen.IsSuccess);
        }

        [Fact]
        public void BooleanLogicFacade_Compare_HandlesEquivalentNonEquivalentAndNull()
        {
            var p = BooleanFunctionSpec.FromFormula(new Var("p"));
            var notP = BooleanFunctionSpec.FromFormula(new Not(new Var("p")));
            var numP = BooleanFunctionSpec.FromNumber(1, 2); // столбец 01 => p

            Assert.False(BooleanLogicFacade.Compare(null, p).IsSuccess);

            var eq = BooleanLogicFacade.Compare(p, numP);
            Assert.True(eq.IsSuccess);
            Assert.True(eq.AreEquivalent);
            Assert.Equal(string.Empty, eq.CounterExampleText);

            var neq = BooleanLogicFacade.Compare(p, notP);
            Assert.True(neq.IsSuccess);
            Assert.False(neq.AreEquivalent);
            Assert.Equal("p=0: слева 0, справа 1", neq.CounterExampleText);
            Assert.Equal("(0)", neq.CounterExampleValuesText);
        }

        [Fact]
        public void BooleanLogicFacade_RunPresets_CoversBuiltInAndInvalidPresets()
        {
            Assert.Equal(3, BooleanLogicFacade.Presets.Count);

            foreach (var preset in BooleanLogicFacade.Presets)
            {
                var res = BooleanLogicFacade.Run(preset);
                if (preset.Kind == BooleanPresetKind.Compare)
                {
                    Assert.True(res.Comparison!.IsSuccess);
                    Assert.True(res.Comparison.AreEquivalent);
                }
                else
                {
                    Assert.True(res.Function!.IsSuccess);
                }
            }

            var badNum = new BooleanPreset("bad", "", BooleanPresetKind.ByNumber, VariableCount: 2, NumberText: "nan");
            Assert.False(BooleanLogicFacade.Run(badNum).Function!.IsSuccess);

            var badFormula = new BooleanPreset("bad", "", BooleanPresetKind.ByFormula, Formula: null);
            Assert.False(BooleanLogicFacade.Run(badFormula).Function!.IsSuccess);

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                BooleanLogicFacade.Run(new BooleanPreset("bad", "", (BooleanPresetKind)999)));
        }
    }
}
