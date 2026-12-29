using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Netto.Core;

namespace Netto.Views
{
    /// <summary>Add or edit a category or a marketplace.</summary>
    public static class TermDialog
    {
        public static Dialog ForCategory(Category category)
        {
            var name = new TextBox { Text = category.Name ?? "", MaxLength = 60 };
            var kind = new ComboBox
            {
                ItemsSource = new[] { Strings.ExpenseCategory, Strings.IncomeCategory },
                SelectedIndex = category.Kind == EntryKind.Income ? 1 : 0, IsEnabled = category.Id == 0
            };
            var inProfit = new CheckBox { Content = Strings.InProfitAccess, IsChecked = category.InProfit };
            inProfit.SetResourceReference(FrameworkElement.MarginProperty, "GapTop");
            AutomationProperties.SetAutomationId(inProfit, "InProfit");
            var body = new StackPanel();
            body.Children.Add(Dialog.Field(Strings.NameAccess, name, "Name"));
            body.Children.Add(Dialog.Field(Strings.KindAccess, kind, "Kind"));
            body.Children.Add(inProfit);
            body.Children.Add(Dialog.Hint(Strings.InProfitHint));

            var window = new Dialog(category.Id == 0 ? Strings.NewCategoryTitle : Strings.EditCategoryTitle, body, () =>
            {
                App.Db.Save(new Category
                {
                    Id = category.Id, Name = name.Text, Active = category.Active, InProfit = inProfit.IsChecked == true,
                    Kind = kind.SelectedIndex == 1 ? EntryKind.Income : EntryKind.Expense
                });
                return true;
            });
            window.Loaded += (_, __) => name.Focus();
            return window;
        }

        public static Dialog ForMarketplace(Marketplace marketplace)
        {
            var name = new TextBox { Text = marketplace.Name ?? "", MaxLength = 60 };
            var rate = new TextBox { Text = Percent.Plain(marketplace.CommissionBp), MaxLength = 6 };
            var error = Dialog.ErrorText();
            var body = new StackPanel();
            body.Children.Add(Dialog.Field(Strings.NameAccess, name, "Name"));
            body.Children.Add(Dialog.Field(Strings.CommissionAccess, rate, "Commission"));
            body.Children.Add(error);
            body.Children.Add(Dialog.Hint(Strings.RateHint));

            var window = new Dialog(marketplace.Id == 0 ? Strings.NewMarketplaceTitle : Strings.EditMarketplaceTitle, body, () =>
            {
                if (!Percent.TryParse(rate.Text, out var bp, out var message)) { error.Text = message; return false; }
                App.Db.Save(new Marketplace { Id = marketplace.Id, Name = name.Text, CommissionBp = bp, Active = marketplace.Active });
                return true;
            });
            window.Loaded += (_, __) => name.Focus();
            return window;
        }
    }
}
