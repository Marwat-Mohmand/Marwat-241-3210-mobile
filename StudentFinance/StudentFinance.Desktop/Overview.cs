using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using StudentFinance.Core;

namespace StudentFinance.Desktop;

internal sealed partial class MainWindow
{
    private Control OverviewPage()
    {
        var totals = ledger.Totals(month);
        var pageContent = Stack(15);
        var summary = new Grid { ColumnDefinitions = new("1.45*,*,*"), ColumnSpacing = 11 };
        var balance = new Border
        {
            Padding = new Thickness(19, 16),
            CornerRadius = new CornerRadius(18),
            Child = Stack(6, Text(L("Баланс за месяц", "Monthly balance"), 13, resource: "ForestMuted"),
                Text(Money(totals.Balance), 26, FontWeight.Bold, resource: "OnForest"))
        };
        balance.Bind(Border.BackgroundProperty, new DynamicResourceExtension("Forest"));
        Place(summary, balance);
        Place(summary, Metric(L("Доходы", "Income"), Money(totals.Income), "positive"), 1);
        Place(summary, Metric(L("Расходы", "Expenses"), Money(totals.Expenses), "warning"), 2);
        pageContent.Children.Add(summary);
        pageContent.Children.Add(Card(BudgetOverview(totals)));

        var charts = new Grid { ColumnDefinitions = new("1.15*,*"), ColumnSpacing = 12 };
        Place(charts, Card(TrendChart()));
        Place(charts, Card(ExpenseChart()), 1);
        pageContent.Children.Add(charts);

        var recent = Stack(10);
        var recentHeader = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 8 };
        Place(recentHeader, Heading(L("Последние операции", "Recent transactions")));
        Place(recentHeader, Button(L("Все операции", "View transactions"), () => Navigate(Page.Transactions)), 1);
        recent.Children.Add(recentHeader);
        var entries = ledger.ForMonth(month).OrderByDescending(entry => entry.Date).ThenByDescending(entry => entry.Id).Take(4).ToArray();
        if (entries.Length == 0)
        {
            recent.Children.Add(Text(L("За этот месяц пока нет операций.", "There are no transactions this month."), style: "muted"));
            recent.Children.Add(Inline(
                AsyncButton(L("Добавить операцию", "Add transaction"), () => EditTransactionAsync(null), "primary"),
                Button(L("Импорт выписки", "Import statement"), () => Navigate(Page.Import))));
        }
        foreach (var entry in entries) recent.Children.Add(TransactionLine(entry, includeActions: false));
        pageContent.Children.Add(Card(recent));
        return pageContent;
    }

    private Control Metric(string title, string value, string style) =>
        Card(Stack(6, Text(title, 13, style: "muted"), Text(value, 23, FontWeight.Bold, style)));

    private Control BudgetOverview(MonthTotals totals)
    {
        var budget = Stack(9);
        var header = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 8 };
        Place(header, Heading(L("Месячный бюджет", "Monthly budget")));
        Place(header, Button(L("Настроить бюджет", "Set budget"), () => Navigate(Page.Budget)), 1);
        budget.Children.Add(header);
        if (totals.Budget == 0)
        {
            budget.Children.Add(Text(L("Установите лимит расходов на этот месяц.", "Set a spending limit for this month."), style: "muted"));
            return budget;
        }
        budget.Children.Add(ExpenseProgress(totals.Expenses, totals.Budget));
        string remaining = totals.Remaining < 0
            ? L($"Лимит превышен на {Money(-totals.Remaining)}", $"Over budget by {Money(-totals.Remaining)}")
            : L($"Осталось {Money(totals.Remaining)}", $"{Money(totals.Remaining)} remaining");
        budget.Children.Add(Text(remaining, 13, style: totals.Remaining < 0 ? "warning" : "positive"));
        return budget;
    }

    private Control ExpenseProgress(decimal spent, decimal limit)
    {
        var progress = new ProgressBar
        {
            Minimum = 0,
            Maximum = 100,
            Value = limit > 0 ? (double)Math.Min(100, spent / limit * 100) : 0,
            Height = 8
        };
        progress.Bind(ProgressBar.ForegroundProperty, new DynamicResourceExtension(spent > limit ? "Warning" : "IncomeBar"));
        string label = L($"Потрачено {Money(spent)} из {Money(limit)}", $"{Money(spent)} spent of {Money(limit)}");
        AutomationProperties.SetName(progress, label);
        return Stack(8, Text(label, 13, style: "muted"), progress);
    }

    private Control TrendChart()
    {
        var chart = Stack(10, Heading(L("Доходы и расходы", "Income and expenses")),
            Inline(Legend(L("Доходы", "Income"), "IncomeBar"), Legend(L("Расходы", "Expenses"), "ExpenseBar")));
        DateOnly start = month.AddMonths(-5);
        var history = Enumerable.Range(0, 6).Select(start.AddMonths)
            .Select(period => (Month: period, Totals: ledger.Totals(period))).ToArray();
        decimal maximum = history.Max(value => Math.Max(value.Totals.Income, value.Totals.Expenses));
        var columns = new Grid { ColumnDefinitions = new("*,*,*,*,*,*"), ColumnSpacing = 3 };
        for (int index = 0; index < history.Length; index++)
        {
            var item = history[index];
            var pair = new StackPanel
            {
                Height = 92, Orientation = Orientation.Horizontal, Spacing = 3,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            pair.Children.Add(Bar(item.Totals.Income, maximum, "IncomeBar"));
            pair.Children.Add(Bar(item.Totals.Expenses, maximum, "ExpenseBar"));
            string values = L($"Доходы {Money(item.Totals.Income)}, расходы {Money(item.Totals.Expenses)}",
                $"Income {Money(item.Totals.Income)}, expenses {Money(item.Totals.Expenses)}");
            string period = item.Month.ToString("MMMM yyyy", Culture);
            ToolTip.SetTip(pair, period + "\n" + values);
            AutomationProperties.SetName(pair, period + ". " + values);
            var date = Text(item.Month.ToString("MMM", Culture).TrimEnd('.'), 10, style: "muted");
            date.HorizontalAlignment = HorizontalAlignment.Center;
            Place(columns, Stack(6, pair, date), index);
        }
        chart.Children.Add(columns);
        return chart;
    }

    private static Control Bar(decimal amount, decimal maximum, string resource)
    {
        var bar = new Border
        {
            Width = 12, Height = maximum > 0 && amount > 0 ? Math.Max(3, (double)(amount / maximum) * 90) : 1,
            CornerRadius = new CornerRadius(4, 4, 0, 0),
            VerticalAlignment = VerticalAlignment.Bottom
        };
        bar.Bind(Border.BackgroundProperty, new DynamicResourceExtension(amount > 0 ? resource : "Line"));
        return bar;
    }

    private static Control Legend(string label, string resource)
    {
        var swatch = new Border { Width = 9, Height = 9, CornerRadius = new CornerRadius(3), VerticalAlignment = VerticalAlignment.Center };
        swatch.Bind(Border.BackgroundProperty, new DynamicResourceExtension(resource));
        var legend = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, Margin = new Thickness(0, 0, 6, 0) };
        legend.Children.Add(swatch);
        legend.Children.Add(Text(label, 11, style: "muted"));
        return legend;
    }

    private Control ExpenseChart()
    {
        var chart = Stack(12, Heading(L("Расходы по категориям", "Spending by category")));
        var categories = ledger.ForMonth(month).Where(t => t.Direction == Direction.Expense)
            .GroupBy(t => t.Category).Select(group => (Category: group.Key, Amount: group.Sum(t => t.Amount)))
            .OrderByDescending(group => group.Amount).ToArray();
        decimal total = categories.Sum(category => category.Amount);
        if (total == 0)
        {
            chart.Children.Add(Text(L("За этот месяц нет расходов.", "There are no expenses this month."), style: "muted"));
            return chart;
        }
        foreach (var category in categories)
        {
            var row = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 8 };
            Place(row, Text(Label(category.Category), 13));
            Place(row, Text(Money(category.Amount), 12, FontWeight.SemiBold), 1);
            var bar = new ProgressBar
            {
                Maximum = 100, Value = (double)(category.Amount / total * 100), Height = 6
            };
            bar.Bind(ProgressBar.ForegroundProperty, new DynamicResourceExtension("IncomeBar"));
            AutomationProperties.SetName(bar, Label(category.Category));
            chart.Children.Add(Stack(4, row, bar));
        }
        return chart;
    }

    private Control BudgetPage()
    {
        var totals = ledger.Totals(month);
        var amount = new TextBox
        {
            PlaceholderText = L("Например, 12000", "For example, 12000"),
            Text = totals.Budget > 0 ? totals.Budget.ToString("0.##", Culture) : "",
            MaxLength = 30,
            MaxWidth = 250,
            HorizontalAlignment = HorizontalAlignment.Left,
            MinWidth = 190
        };
        var error = Text("", style: "warning");
        var save = Button(L("Сохранить лимит", "Save limit"), () =>
        {
            if (!StatementImport.TryReadAmount(amount.Text ?? "", out decimal limit) || !Transaction.IsAmountValid(limit))
            {
                error.Text = L("Введите сумму от 0,01 до 100 000 000 ₽ с двумя знаками после запятой.",
                    "Enter 0.01 to 100,000,000 ₽, with up to two decimal places.");
                return;
            }
            if (Commit(ledger.SetBudget(month, limit))) Feedback(L("Лимит сохранён.", "Budget saved."));
        }, "primary");
        var form = Stack(12, Heading(L("Лимит расходов", "Spending limit")),
            Text(L("Сумма в рублях на выбранный месяц.", "Amount in rubles for the selected month."), style: "muted"),
            amount, error);
        var remove = Button(L("Убрать лимит", "Remove limit"), () =>
        {
            if (Commit(ledger.SetBudget(month, 0))) Feedback(L("Лимит удалён.", "Budget removed."));
        });
        form.Children.Add(totals.Budget > 0 ? Inline(save, remove) : Inline(save));
        if (totals.Budget > 0) form.Children.Add(ExpenseProgress(totals.Expenses, totals.Budget));
        return Stack(15, Card(form), Card(ExpenseChart()));
    }
}
