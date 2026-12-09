using System.ComponentModel;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Windows;
using TextProcessor.Logic.BooleanLogic;

namespace UI.ViewModels;

public class BooleanLogicViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    private void Notify([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    // ==================== Общие ====================
    public IReadOnlyList<BooleanPreset> Presets => BooleanLogicFacade.Presets;

    private BooleanPreset? selectedPreset;
    public BooleanPreset? SelectedPreset
    {
        get => selectedPreset;
        set { selectedPreset = value; Notify(); }
    }

    private int selectedTabIndex;
    public int SelectedTabIndex
    {
        get => selectedTabIndex;
        set { selectedTabIndex = value; Notify(); }
    }

    public IReadOnlyList<BooleanOperatorInfo> OperatorHelp => BooleanOperatorHelp.All;

    // ==================== Вкладка 1: По номеру ====================
    private string numberVariablesText = "3";
    public string NumberVariablesText { get => numberVariablesText; set { numberVariablesText = value; Notify(); } }

    private string numberFunctionText = "11";
    public string NumberFunctionText { get => numberFunctionText; set { numberFunctionText = value; Notify(); } }

    private string numberError = "";
    public string NumberError
    {
        get => numberError;
        set { numberError = value; Notify(); Notify(nameof(HasNumberError)); }
    }
    public bool HasNumberError => !string.IsNullOrEmpty(numberError);

    private BooleanProcessResult? numberResult;
    public BooleanProcessResult? NumberResult
    {
        get => numberResult;
        set
        {
            numberResult = value;
            Notify();
            Notify(nameof(HasNumberResult));
            Notify(nameof(NumberTruthTable));
        }
    }
    public bool HasNumberResult => numberResult is { IsSuccess: true };
    public IReadOnlyList<BooleanTruthTableRow>? NumberTruthTable => numberResult?.TruthTable;

    // ==================== Вкладка 2: По формуле ====================
    private string formulaText = "p | q -> r";
    public string FormulaText { get => formulaText; set { formulaText = value; Notify(); } }

    private string formulaError = "";
    public string FormulaError
    {
        get => formulaError;
        set { formulaError = value; Notify(); Notify(nameof(HasFormulaError)); }
    }
    public bool HasFormulaError => !string.IsNullOrEmpty(formulaError);

    private BooleanProcessResult? formulaResult;
    public BooleanProcessResult? FormulaResult
    {
        get => formulaResult;
        set
        {
            formulaResult = value;
            Notify();
            Notify(nameof(HasFormulaResult));
            Notify(nameof(FormulaTruthTable));
        }
    }
    public bool HasFormulaResult => formulaResult is { IsSuccess: true };
    public IReadOnlyList<BooleanTruthTableRow>? FormulaTruthTable => formulaResult?.TruthTable;

    private string formulaRpn = "";
    public string FormulaRpn { get => formulaRpn; set { formulaRpn = value; Notify(); } }

    private string formulaBasis = "";
    public string FormulaBasis { get => formulaBasis; set { formulaBasis = value; Notify(); } }

    private string formulaUnfolding = "";
    public string FormulaUnfolding { get => formulaUnfolding; set { formulaUnfolding = value; Notify(); } }

    private string formulaHuman = "";
    public string FormulaHuman { get => formulaHuman; set { formulaHuman = value; Notify(); } }

    // ==================== Вкладка 3: Сравнение ====================
    // --- левая сторона ---
    private bool compareLeftIsNumber = true;
    public bool CompareLeftIsNumber
    {
        get => compareLeftIsNumber;
        set
        {
            compareLeftIsNumber = value;
            Notify();
            Notify(nameof(CompareLeftNumberVisibility));
            Notify(nameof(CompareLeftFormulaVisibility));
        }
    }
    public Visibility CompareLeftNumberVisibility => compareLeftIsNumber ? Visibility.Visible : Visibility.Collapsed;
    public Visibility CompareLeftFormulaVisibility => compareLeftIsNumber ? Visibility.Collapsed : Visibility.Visible;

    private string compareLeftVariables = "2";
    public string CompareLeftVariables { get => compareLeftVariables; set { compareLeftVariables = value; Notify(); } }

    private string compareLeftNumber = "6";
    public string CompareLeftNumber { get => compareLeftNumber; set { compareLeftNumber = value; Notify(); } }

    private string compareLeftFormula = "";
    public string CompareLeftFormula { get => compareLeftFormula; set { compareLeftFormula = value; Notify(); } }

    // --- правая сторона ---
    private bool compareRightIsNumber = false;
    public bool CompareRightIsNumber
    {
        get => compareRightIsNumber;
        set
        {
            compareRightIsNumber = value;
            Notify();
            Notify(nameof(CompareRightNumberVisibility));
            Notify(nameof(CompareRightFormulaVisibility));
        }
    }
    public Visibility CompareRightNumberVisibility => compareRightIsNumber ? Visibility.Visible : Visibility.Collapsed;
    public Visibility CompareRightFormulaVisibility => compareRightIsNumber ? Visibility.Collapsed : Visibility.Visible;

    private string compareRightVariables = "2";
    public string CompareRightVariables { get => compareRightVariables; set { compareRightVariables = value; Notify(); } }

    private string compareRightNumber = "";
    public string CompareRightNumber { get => compareRightNumber; set { compareRightNumber = value; Notify(); } }

    private string compareRightFormula = "!p | q";
    public string CompareRightFormula { get => compareRightFormula; set { compareRightFormula = value; Notify(); } }

    private string compareError = "";
    public string CompareError { get => compareError; set { compareError = value; Notify(); } }

    private BooleanComparisonResult? compareResult;
    public BooleanComparisonResult? CompareResult
    {
        get => compareResult;
        set
        {
            compareResult = value;
            Notify();
            Notify(nameof(HasCompareResult));
            Notify(nameof(CompareAnswerText));
            Notify(nameof(CompareVariablesText));
            Notify(nameof(CompareCounterExampleText));
        }
    }
    public bool HasCompareResult => compareResult is { IsSuccess: true };
    public string CompareAnswerText => compareResult?.AnswerText ?? "";
    public string CompareVariablesText => compareResult?.VariablesText ?? "";
    public string CompareCounterExampleText => compareResult?.CounterExampleText ?? "";

    // ==================== Действия ====================
    public void CalculateByNumber()
    {
        var result = BooleanLogicFacade.ByNumber(NumberVariablesText, NumberFunctionText);
        if (!result.IsSuccess)
        {
            NumberError = result.ErrorMessage;
            NumberResult = null;
            return;
        }
        NumberError = "";
        NumberResult = result;
    }

    public void CalculateByFormula()
    {
        var result = BooleanLogicFacade.ByFormulaText(FormulaText);
        if (!result.IsSuccess)
        {
            FormulaError = result.ErrorMessage;
            FormulaResult = null;
            return;
        }
        FormulaError = "";
        FormulaResult = result;

        // ОПЗ и журнал разворачивания берём из фасада разбора формулы
        var analyzed = BoolFormulaFacade.Analyze(FormulaText);
        if (analyzed.IsSuccess)
        {
            FormulaRpn = analyzed.RpnText;
            FormulaBasis = analyzed.BasisFormula;
            FormulaUnfolding = analyzed.RewriteTraceText;
        }
        FormulaHuman = result.FormulaHuman;
    }

    public void CompareFunctions()
    {
        var left = BuildSpec(CompareLeftIsNumber, CompareLeftVariables, CompareLeftNumber, CompareLeftFormula, out string leftError);
        if (left is null)
        {
            CompareError = "Левая функция: " + leftError;
            CompareResult = null;
            return;
        }

        var right = BuildSpec(CompareRightIsNumber, CompareRightVariables, CompareRightNumber, CompareRightFormula, out string rightError);
        if (right is null)
        {
            CompareError = "Правая функция: " + rightError;
            CompareResult = null;
            return;
        }

        var result = BooleanLogicFacade.Compare(left, right);
        CompareError = result.IsSuccess ? "" : result.ErrorMessage;
        CompareResult = result.IsSuccess ? result : null;
    }

    private static BooleanFunctionSpec? BuildSpec(bool isNumber, string nText, string numText, string formulaText, out string error)
    {
        error = "";
        if (isNumber)
        {
            if (!int.TryParse(nText.Trim(), out int n))
            {
                error = $"число переменных должно быть целым, получено «{nText}»";
                return null;
            }
            if (!BigInteger.TryParse(numText.Trim(), out BigInteger num))
            {
                error = $"номер функции должен быть целым, получено «{numText}»";
                return null;
            }
            try
            {
                return BooleanFunctionSpec.FromNumber(n, num);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return null;
            }
        }

        var analyzed = BoolFormulaFacade.Analyze(formulaText);
        if (!analyzed.IsSuccess || analyzed.Formula is null)
        {
            error = analyzed.ErrorMessage;
            return null;
        }
        return BooleanFunctionSpec.FromFormula(analyzed.Formula, analyzed.OriginalFormula);
    }

    public void LoadPreset()
    {
        if (SelectedPreset is null) return;

        switch (SelectedPreset.Kind)
        {
            case BooleanPresetKind.ByNumber:
                SelectedTabIndex = 0;
                NumberVariablesText = SelectedPreset.VariableCount.ToString();
                NumberFunctionText = SelectedPreset.NumberText;
                CalculateByNumber();
                break;

            case BooleanPresetKind.ByFormula:
                SelectedTabIndex = 1;
                FormulaText = SelectedPreset.FormulaText;
                CalculateByFormula();
                break;

            case BooleanPresetKind.Compare:
                SelectedTabIndex = 2;
                FillCompareSide(SelectedPreset.Left, isLeft: true);
                FillCompareSide(SelectedPreset.Right, isLeft: false);
                CompareFunctions();
                break;
        }
    }

    private void FillCompareSide(BooleanFunctionSpec? spec, bool isLeft)
    {
        if (spec is null) return;

        if (spec.Kind == BooleanSourceKind.Number)
        {
            if (isLeft)
            {
                CompareLeftIsNumber = true;
                CompareLeftVariables = spec.VariableCount.ToString();
                CompareLeftNumber = spec.Number.ToString();
            }
            else
            {
                CompareRightIsNumber = true;
                CompareRightVariables = spec.VariableCount.ToString();
                CompareRightNumber = spec.Number.ToString();
            }
        }
        else
        {
            if (isLeft)
            {
                CompareLeftIsNumber = false;
                CompareLeftFormula = spec.SourceText;
            }
            else
            {
                CompareRightIsNumber = false;
                CompareRightFormula = spec.SourceText;
            }
        }
    }
}