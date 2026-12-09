using System.Windows;
using UI.ViewModels;

namespace UI;

public partial class BooleanLogicWindow : Window
{
    public BooleanLogicWindow()
    {
        InitializeComponent();
        DataContext = new BooleanLogicViewModel();
    }

    private void BtnByNumber_Click(object sender, RoutedEventArgs e)
        => ((BooleanLogicViewModel)DataContext).CalculateByNumber();

    private void BtnByFormula_Click(object sender, RoutedEventArgs e)
        => ((BooleanLogicViewModel)DataContext).CalculateByFormula();

    private void BtnCompare_Click(object sender, RoutedEventArgs e)
        => ((BooleanLogicViewModel)DataContext).CompareFunctions();

    private void BtnLoadPreset_Click(object sender, RoutedEventArgs e)
        => ((BooleanLogicViewModel)DataContext).LoadPreset();

    private void BtnCopyNumberDnf_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is BooleanLogicViewModel vm)
            Clipboard.SetText(vm.NumberResult?.Dnf ?? "");
    }

    private void BtnCopyNumberCnf_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is BooleanLogicViewModel vm)
            Clipboard.SetText(vm.NumberResult?.Cnf ?? "");
    }

    private void BtnCopyFormulaDnf_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is BooleanLogicViewModel vm)
            Clipboard.SetText(vm.FormulaResult?.Dnf ?? "");
    }

    private void BtnCopyFormulaCnf_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is BooleanLogicViewModel vm)
            Clipboard.SetText(vm.FormulaResult?.Cnf ?? "");
    }
}