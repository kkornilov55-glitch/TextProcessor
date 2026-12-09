using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TextProcessor.Logic.BooleanLogic;

namespace TextProcessingTests.BooleanTests
{
    public sealed class BoolFormulaEngineTests
    {
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   \t\r\n  ")]
        public void Lexer_EmptyOrWhitespace_ReturnsOnlyEof(string? input)
        {
            var result = BoolLexer.Tokenize(input);

            Assert.True(result.Ok);
            var token = Assert.Single(result.Tokens);
            Assert.Equal(BoolTokenKind.Eof, token.Kind);
        }

        [Fact]
        public void Lexer_AllOperatorsKeywordsConstantsAndVars_RecognizedCorrectly()
        {
            var result = BoolLexer.Tokenize("! ¬ not & ∧ and | ∨ or ^ ⊕ -> → = ↔ ( ) 0 1 p x_1");

            Assert.True(result.Ok);
            Assert.Equal(
                [
                    BoolTokenKind.Not, BoolTokenKind.Not, BoolTokenKind.Not,
                BoolTokenKind.And, BoolTokenKind.And, BoolTokenKind.And,
                BoolTokenKind.Or, BoolTokenKind.Or, BoolTokenKind.Or,
                BoolTokenKind.Xor, BoolTokenKind.Xor,
                BoolTokenKind.Imp, BoolTokenKind.Imp,
                BoolTokenKind.Eq, BoolTokenKind.Eq,
                BoolTokenKind.LParen, BoolTokenKind.RParen,
                BoolTokenKind.Const, BoolTokenKind.Const,
                BoolTokenKind.Var, BoolTokenKind.Var,
                BoolTokenKind.Eof
                ],
                result.Tokens.Select(t => t.Kind).ToArray());
        }

        [Fact]
        public void Lexer_MultilineFormula_TracksLineAndColumn()
        {
            var result = BoolLexer.Tokenize("p &\n  q ->\n    r");

            Assert.True(result.Ok);
            var q = result.Tokens.Single(t => t.Text == "q");
            var r = result.Tokens.Single(t => t.Text == "r");

            Assert.Equal((2u, 3u), (q.Pos.Line, q.Pos.Column));
            Assert.Equal((3u, 5u), (r.Pos.Line, r.Pos.Column));
        }

        [Fact]
        public void Lexer_InvalidConstantsSingleDashAndUnknownChars_CollectsAllErrors()
        {
            var result = BoolLexer.Tokenize("p - q @ 42");

            Assert.False(result.Ok);
            Assert.Equal(3, result.Errors.Count);
            Assert.Contains("->", result.Errors[0].Message);
            Assert.Contains("@", result.Errors[1].Message);
            Assert.Contains("42", result.Errors[2].Message);
        }

        [Fact]
        public void Parser_PrecedenceAndAssociativityMetadata_AreConsistent()
        {
            Assert.True(BoolParser.GetPrecedence(BoolTokenKind.Not) > BoolParser.GetPrecedence(BoolTokenKind.And));
            Assert.True(BoolParser.GetPrecedence(BoolTokenKind.And) > BoolParser.GetPrecedence(BoolTokenKind.Xor));
            Assert.True(BoolParser.GetPrecedence(BoolTokenKind.Xor) > BoolParser.GetPrecedence(BoolTokenKind.Or));
            Assert.True(BoolParser.GetPrecedence(BoolTokenKind.Or) > BoolParser.GetPrecedence(BoolTokenKind.Imp));
            Assert.True(BoolParser.GetPrecedence(BoolTokenKind.Imp) > BoolParser.GetPrecedence(BoolTokenKind.Eq));

            Assert.True(BoolParser.IsRightAssociative(BoolTokenKind.Not));
            Assert.True(BoolParser.IsRightAssociative(BoolTokenKind.Imp));
            Assert.False(BoolParser.IsRightAssociative(BoolTokenKind.And));
            Assert.True(BoolParser.IsBinaryOperator(BoolTokenKind.Xor));
            Assert.False(BoolParser.IsBinaryOperator(BoolTokenKind.Not));
        }

        [Fact]
        public void Parser_FullPrecedenceChain_BuildsExpectedAst()
        {
            var parsed = BoolParser.Parse("!p & q ^ r | s -> t = u");

            Assert.True(parsed.Ok);
            var expected = new Eq(
                new Imp(
                    new Or(
                        new Xor(new And(new Not(new Var("p")), new Var("q")), new Var("r")),
                        new Var("s")),
                    new Var("t")),
                new Var("u"));

            Assert.Equal(expected, parsed.Value);
        }

        [Fact]
        public void Parser_RightAndLeftAssociativity_GroupCorrectly()
        {
            var imp = BoolParser.Parse("p -> q -> r");
            var doubleNot = BoolParser.Parse("!!p");
            var and = BoolParser.Parse("p & q & r");
            var eq = BoolParser.Parse("p = q = r");

            Assert.Equal(new Imp(new Var("p"), new Imp(new Var("q"), new Var("r"))), imp.Value);
            Assert.Equal(new Not(new Not(new Var("p"))), doubleNot.Value);
            Assert.Equal(new And(new And(new Var("p"), new Var("q")), new Var("r")), and.Value);
            Assert.Equal(new Eq(new Eq(new Var("p"), new Var("q")), new Var("r")), eq.Value);
        }

        [Fact]
        public void Parser_ParseDetailed_ProducesRpnAndSortedUniqueVariables()
        {
            var result = BoolParser.ParseDetailed("(z | a) & !a | 1");

            Assert.True(result.Ok);
            Assert.Equal(["a", "z"], result.Value!.Variables);
            Assert.Equal("z a | a ! & 1 |", BoolPrinter.PrintRpn(result.Value.Rpn));
        }

        [Theory]
        [InlineData("", "пустой")]
        [InlineData("p q", "Пропущен оператор")]
        [InlineData("p (q)", "Пропущен оператор")]
        [InlineData("& p", "Пропущен операнд")]
        [InlineData("()", "Пустые скобки")]
        [InlineData("p)", "Лишняя закрывающая скобка")]
        [InlineData("(p & q", "Незакрытая скобка")]
        [InlineData("p ->", "в конце формулы")]
        public void Parser_SyntaxErrors_ReturnExpectedErrorMessage(string badFormula, string expectedPart)
        {
            var result = BoolParser.Parse(badFormula);

            Assert.False(result.Ok);
            Assert.Null(result.Value);
            Assert.Contains(result.Errors, e => e.Message.Contains(expectedPart, StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public void Parser_BuildTree_InvalidRpn_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => BoolParser.BuildTree(Array.Empty<BoolToken>()));
            Assert.Throws<ArgumentException>(() => BoolParser.BuildTree([new BoolToken(BoolTokenKind.Not, "!", default!)]));
            Assert.Throws<ArgumentException>(() => BoolParser.BuildTree([
                new BoolToken(BoolTokenKind.Var, "p", default!),
        new BoolToken(BoolTokenKind.And, "&", default!)
            ]));
            Assert.Throws<ArgumentException>(() => BoolParser.BuildTree([
                new BoolToken(BoolTokenKind.Var, "p", default!),
        new BoolToken(BoolTokenKind.Var, "q", default!)
            ]));
        }

        [Theory]
        [InlineData("p | q -> r", "p ∨ q → r", "p | q -> r")]
        [InlineData("(p -> q) -> r", "(p → q) → r", "(p -> q) -> r")]
        [InlineData("p -> (q -> r)", "p → q → r", "p -> q -> r")]
        [InlineData("p & (q & r)", "p ∧ (q ∧ r)", "p & (q & r)")]
        [InlineData("!(p | q)", "¬(p ∨ q)", "!(p | q)")]
        public void Printer_UnicodeAsciiAndRoundTrip_PreserveAst(string source, string unicode, string ascii)
        {
            var ast = BoolParser.Parse(source).Value!;

            Assert.Equal(unicode, BoolPrinter.Print(ast, BoolNotation.Unicode));
            Assert.Equal(ascii, BoolPrinter.Print(ast, BoolNotation.Ascii));
            Assert.Equal(ast, BoolParser.Parse(unicode).Value);
            Assert.Equal(ast, BoolParser.Parse(ascii).Value);
        }

        [Fact]
        public void BoolFormulaHuman_DescribesAllOperatorsWithParentheses()
        {
            var p = new Var("p");
            var q = new Var("q");
            var r = new Var("r");

            Assert.Equal("истина", BoolFormulaHuman.Describe(new Const(true)));
            Assert.Equal("ложь", BoolFormulaHuman.Describe(new Const(false)));
            Assert.Equal("не (p и q)", BoolFormulaHuman.Describe(new Not(new And(p, q))));
            Assert.Equal("p или q, но не оба", BoolFormulaHuman.Describe(new Xor(p, q)));
            Assert.Equal("если (p или q), то r", BoolFormulaHuman.Describe(new Imp(new Or(p, q), r)));
            Assert.Equal("p тогда и только тогда, когда q", BoolFormulaHuman.Describe(new Eq(p, q)));
        }

        [Theory]
        [InlineData("0", new[] { false })]
        [InlineData("1", new[] { true })]
        [InlineData("!p", new[] { true, false })]
        [InlineData("p & q", new[] { false, false, false, true })]
        [InlineData("p | q", new[] { false, true, true, true })]
        [InlineData("p ^ q", new[] { false, true, true, false })]
        [InlineData("p -> q", new[] { true, true, false, true })]
        [InlineData("p = q", new[] { true, false, false, true })]
        public void Evaluator_AllOperators_AstAndRpnMatchTruthTables(string formulaText, bool[] expected)
        {
            var parsed = BoolParser.ParseDetailed(formulaText).Value!;

            Assert.Equal(expected, BoolEvaluator.EvaluateAll(parsed.Formula));
            Assert.Equal(expected, BoolEvaluator.EvaluateAll(parsed.Rpn));
        }

        [Fact]
        public void Evaluator_CustomVariableOrderAndValidation_WorkCorrectly()
        {
            var formula = BoolParser.Parse("p -> q").Value!;
            var rpn = BoolParser.ToRpn("p -> q").Value!;

            var evalAst = BoolEvaluator.Compile(formula, ["q", "p"]);
            var evalRpn = BoolEvaluator.CompileRpn(rpn, ["q", "p"]);

            // q = false, p = true => (true -> false) = false
            Assert.False(evalAst([false, true]));
            Assert.False(evalRpn([false, true]));

            Assert.Throws<ArgumentException>(() => BoolEvaluator.Compile(formula, ["p"]));
            Assert.Throws<ArgumentException>(() => BoolEvaluator.Compile(formula, ["p", "p"]));
            Assert.Throws<ArgumentException>(() => evalAst([true]));
        }

        [Fact]
        public void Evaluator_InvalidRpnAndOutOfRangeCount_Throw()
        {
            Assert.Throws<ArgumentException>(() => BoolEvaluator.CompileRpn(Array.Empty<BoolToken>(), Array.Empty<string>()));
            Assert.Throws<ArgumentException>(() => BoolEvaluator.CompileRpn([new BoolToken(BoolTokenKind.Not, "!", default!)], Array.Empty<string>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => BoolEvaluator.EvaluateAll(_ => true, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => BoolEvaluator.EvaluateAll(_ => true, BoolEvaluator.MaxExhaustiveVariables + 1));
        }

        [Fact]
        public void BasisRewriter_AlreadyInBasis_ReturnsZeroSteps()
        {
            var formula = BoolParser.Parse("!p & q | r").Value!;

            Assert.True(BasisRewriter.IsInBasis(formula));
            var result = BasisRewriter.Rewrite(formula);

            Assert.True(result.AlreadyInBasis);
            Assert.Empty(result.Steps);
            Assert.Equal(formula, result.Basis);
            Assert.Contains("Формула уже записана в базисе", result.TraceText);
        }

        [Fact]
        public void BasisRewriter_SingleAndNestedOperators_RewriteBottomUpPreservingSemantics()
        {
            var imp = BasisRewriter.Rewrite(BoolParser.Parse("p -> q").Value!);
            var xor = BasisRewriter.Rewrite(BoolParser.Parse("p ^ q").Value!);
            var eq = BasisRewriter.Rewrite(BoolParser.Parse("p = q").Value!);

            Assert.Equal("¬p ∨ q", imp.BasisText);
            Assert.Equal("p ∧ ¬q ∨ ¬p ∧ q", xor.BasisText);
            Assert.Equal("p ∧ q ∨ ¬p ∧ ¬q", eq.BasisText);

            // Вложенная формула: сначала p -> q, потом r = s, затем внешний ^
            var nested = BoolParser.Parse("(p -> q) ^ (r = s)").Value!;
            var res = BasisRewriter.Rewrite(nested);

            Assert.False(BasisRewriter.IsInBasis(nested));
            Assert.True(BasisRewriter.IsInBasis(res.Basis));
            Assert.Equal(3, res.Steps.Count);
            Assert.Equal(BasisRewriteRule.Implication, res.Steps[0].Rule);
            Assert.Equal(BasisRewriteRule.Equivalence, res.Steps[1].Rule);
            Assert.Equal(BasisRewriteRule.Xor, res.Steps[2].Rule);
            Assert.Equal(BoolEvaluator.EvaluateAll(nested), BoolEvaluator.EvaluateAll(res.Basis));
        }

        [Fact]
        public void BoolFormulaFacade_AnalyzeAndFindMismatch_HandleSuccessErrorsAndLimit()
        {
            var ok = BoolFormulaFacade.Analyze("p | q -> r");
            Assert.True(ok.IsSuccess);
            Assert.Equal("p ∨ q → r", ok.OriginalFormula);
            Assert.Equal("¬(p ∨ q) ∨ r", ok.BasisFormula);
            Assert.Equal("p q | r ->", ok.RpnText);
            Assert.Null(BoolFormulaFacade.FindMismatch(ok.Evaluate!, ok.EvaluateBasis!, ok.Variables));

            var a = BoolFormulaFacade.Analyze("p -> q");
            var b = BoolFormulaFacade.Analyze("q -> p");
            string? mismatch = BoolFormulaFacade.FindMismatch(a.Evaluate!, b.Evaluate!, ["p", "q"]);
            Assert.NotNull(mismatch);
            Assert.Contains("p=0, q=1", mismatch);

            Assert.False(BoolFormulaFacade.Analyze("  ").IsSuccess);
            Assert.False(BoolFormulaFacade.Analyze("p $ q").IsSuccess);
            Assert.False(BoolFormulaFacade.Analyze("(p & q").IsSuccess);

            var tooMany = Enumerable.Range(1, BoolEvaluator.MaxExhaustiveVariables + 1).Select(i => $"x{i}").ToArray();
            Assert.Contains("лимит", BoolFormulaFacade.FindMismatch(_ => true, _ => true, tooMany));
        }
    }
}
