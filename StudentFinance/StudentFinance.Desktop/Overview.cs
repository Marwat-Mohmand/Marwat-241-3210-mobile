// Import Avalonia’s base application, properties, and layout types.
using Avalonia;
// Import screen reader labels and accessible status announcements.
using Avalonia.Automation;
// Import UI controls such as windows, buttons, and text inputs.
using Avalonia.Controls;
// Import alignment values used to place controls inside a layout.
using Avalonia.Layout;
// Import the extension used to bind theme resources to controls.
using Avalonia.Markup.Xaml.MarkupExtensions;
// Import drawing, color, and typography types for the UI.
using Avalonia.Media;
// Import the finance models and services for transactions, accounts, and files.
using StudentFinance.Core;

// Put this file’s types in the StudentFinance.Desktop namespace.
namespace StudentFinance.Desktop;

// Add the dashboard, trend charts, and monthly budget screens to the same window.
internal sealed partial class MainWindow
{
    // Assemble the monthly balances, budget summary, charts, and recent transactions.
    private Control OverviewPage()
    {
        // Keep the result of calling `Totals` with `month` in `totals`.
        var totals = ledger.Totals(month);
        // Keep the result of calling `Stack` with `15` in `pageContent`.
        var pageContent = Stack(15);
        // Keep a new `Grid` in `summary`.
        var summary = new Grid { ColumnDefinitions = new("1.45*,*,*"), ColumnSpacing = 11 };
        // Keep a new `Border` in `balance`.
        var balance = new Border
        {
            // Set `Padding` to a new `Thickness` using `19`, `16`.
            Padding = new Thickness(19, 16),
            // Set `CornerRadius` to a new `CornerRadius` using `18`.
            CornerRadius = new CornerRadius(18),
            // Set `Child` to the result of calling `Stack` with `6`,
            // `Text(L("Баланс за месяц", "Monthly balance"), 13, resource: "ForestMuted")`,
            // `Text(Money(totals.Balance), 26, FontWeight.Bold, resource: "OnForest")`.
            Child = Stack(6, Text(L("Баланс за месяц", "Monthly balance"), 13, resource: "ForestMuted"),
                // Call `Text` with `Money(totals.Balance)`, `26`, `FontWeight.Bold` and the remaining inputs.
                Text(Money(totals.Balance), 26, FontWeight.Bold, resource: "OnForest"))
        };
        // Bind the control property so it can follow the supplied value or resource.
        balance.Bind(Border.BackgroundProperty, new DynamicResourceExtension("Forest"));
        // Place `balance` in `summary`.
        Place(summary, balance);
        // Place the result of calling `Metric` with `L("Доходы", "Income")`, `Money(totals.Income)`, `"positive"` in
        // `summary`.
        Place(summary, Metric(L("Доходы", "Income"), Money(totals.Income), "positive"), 1);
        // Place the result of calling `Metric` with `L("Расходы", "Expenses")`, `Money(totals.Expenses)`, `"warning"` in
        // `summary`.
        Place(summary, Metric(L("Расходы", "Expenses"), Money(totals.Expenses), "warning"), 2);
        // Add `summary` to `pageContent.Children`.
        pageContent.Children.Add(summary);
        // Add the result of calling `Card` with `BudgetOverview(totals)` to `pageContent.Children`.
        pageContent.Children.Add(Card(BudgetOverview(totals)));

        // Keep a new `Grid` in `charts`.
        var charts = new Grid { ColumnDefinitions = new("1.15*,*"), ColumnSpacing = 12 };
        // Place the result of calling `Card` with `TrendChart()` in `charts`.
        Place(charts, Card(TrendChart()));
        // Place the result of calling `Card` with `ExpenseChart()` in `charts`.
        Place(charts, Card(ExpenseChart()), 1);
        // Add `charts` to `pageContent.Children`.
        pageContent.Children.Add(charts);

        // Keep the result of calling `Stack` with `10` in `recent`.
        var recent = Stack(10);
        // Keep a new `Grid` in `recentHeader`.
        var recentHeader = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 8 };
        // Place the result of calling `Heading` with `L("Последние операции", "Recent transactions")` in `recentHeader`.
        Place(recentHeader, Heading(L("Последние операции", "Recent transactions")));
        // Place the result of calling `Button` with `L("Все операции", "View transactions")`, a callback in `recentHeader`.
        Place(recentHeader, Button(L("Все операции", "View transactions"), () => Navigate(Page.Transactions)), 1);
        // Add `recentHeader` to `recent.Children`.
        recent.Children.Add(recentHeader);
        // Keep the result of calling `ToArray` in `entries`.
        var entries = ledger.ForMonth(month).OrderByDescending(entry => entry.Date).ThenByDescending(entry => entry.Id).Take(4).ToArray();
        // Run this branch if `entries.Length` equals `0`.
        if (entries.Length == 0)
        {
            // Add the result of calling `Text` with
            // `L("За этот месяц пока нет операций.", "There are no transactions this month.")`, `"muted"` to
            // `recent.Children`.
            recent.Children.Add(Text(L("За этот месяц пока нет операций.", "There are no transactions this month."), style: "muted"));
            // Add the result of calling `Inline` with
            // `AsyncButton(L("Добавить операцию", "Add transaction"), () => EditTransactio…`,
            // `Button(L("Импорт выписки", "Import statement"), () => Navigate(Page.Import))` to `recent.Children`.
            recent.Children.Add(Inline(
                // Call `AsyncButton` with `L("Добавить операцию", "Add transaction")`, a callback, `"primary"`.
                AsyncButton(L("Добавить операцию", "Add transaction"), () => EditTransactionAsync(null), "primary"),
                // Call `Button` with `L("Импорт выписки", "Import statement")`, a callback.
                Button(L("Импорт выписки", "Import statement"), () => Navigate(Page.Import))));
        }
        // Use `entry` for each item in `entries`.
        foreach (var entry in entries) recent.Children.Add(TransactionLine(entry, includeActions: false));
        // Add the result of calling `Card` with `recent` to `pageContent.Children`.
        pageContent.Children.Add(Card(recent));
        // Return `pageContent`.
        return pageContent;
    }

    // Call `Card` with `Stack(6, Text(title, 13, style: "muted"), Text(value, 23, FontWeight.Bold, …`.
    private Control Metric(string title, string value, string style) =>
        // Call `Card` with `Stack(6, Text(title, 13, style: "muted"), Text(value, 23, FontWeight.Bold, …`.
        Card(Stack(6, Text(title, 13, style: "muted"), Text(value, 23, FontWeight.Bold, style)));

    // Show budget progress and the amount left to spend this month.
    private Control BudgetOverview(MonthTotals totals)
    {
        // Keep the result of calling `Stack` with `9` in `budget`.
        var budget = Stack(9);
        // Keep a new `Grid` in `header`.
        var header = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 8 };
        // Place the result of calling `Heading` with `L("Месячный бюджет", "Monthly budget")` in `header`.
        Place(header, Heading(L("Месячный бюджет", "Monthly budget")));
        // Place the result of calling `Button` with `L("Настроить бюджет", "Set budget")`, a callback in `header`.
        Place(header, Button(L("Настроить бюджет", "Set budget"), () => Navigate(Page.Budget)), 1);
        // Add `header` to `budget.Children`.
        budget.Children.Add(header);
        // Run this branch if `totals.Budget` equals `0`.
        if (totals.Budget == 0)
        {
            // Add the result of calling `Text` with
            // `L("Установите лимит расходов на этот месяц.", "Set a spending limit for thi…`, `"muted"` to
            // `budget.Children`.
            budget.Children.Add(Text(L("Установите лимит расходов на этот месяц.", "Set a spending limit for this month."), style: "muted"));
            // Return `budget`.
            return budget;
        }
        // Add the result of calling `ExpenseProgress` with `totals.Expenses`, `totals.Budget` to `budget.Children`.
        budget.Children.Add(ExpenseProgress(totals.Expenses, totals.Budget));
        // Keep the result of calling `L` with `$"Лимит превышен на {Money(-totals.Remaining)}"`,
        // `$"Over budget by {Money(-totals.Remaining)}"` or the result of calling `L` with
        // `$"Осталось {Money(totals.Remaining)}"`, `$"{Money(totals.Remaining)} remaining"` based on the condition in
        // `remaining`.
        string remaining = totals.Remaining < 0
            // Use the result of calling `L` with `$"Лимит превышен на {Money(-totals.Remaining)}"`,
            // `$"Over budget by {Money(-totals.Remaining)}"` when the condition is true.
            ? L($"Лимит превышен на {Money(-totals.Remaining)}", $"Over budget by {Money(-totals.Remaining)}")
            // Use the result of calling `L` with `$"Осталось {Money(totals.Remaining)}"`,
            // `$"{Money(totals.Remaining)} remaining"` when the condition is false.
            : L($"Осталось {Money(totals.Remaining)}", $"{Money(totals.Remaining)} remaining");
        // Add the result of calling `Text` with `remaining`, `13`, `totals.Remaining < 0 ? "warning" : "positive"` to
        // `budget.Children`.
        budget.Children.Add(Text(remaining, 13, style: totals.Remaining < 0 ? "warning" : "positive"));
        // Return `budget`.
        return budget;
    }

    // Turn spending and the monthly limit into a labeled progress bar.
    private Control ExpenseProgress(decimal spent, decimal limit)
    {
        // Keep a new `ProgressBar` in `progress`.
        var progress = new ProgressBar
        {
            // Set `Minimum` to `0`.
            Minimum = 0,
            // Set `Maximum` to `100`.
            Maximum = 100,
            // Set `Value` to `(double)Math.Min(100, spent / limit * 100)` or `0` based on the condition.
            Value = limit > 0 ? (double)Math.Min(100, spent / limit * 100) : 0,
            // Set `Height` to `8`.
            Height = 8
        };
        // Bind the control property so it can follow the supplied value or resource.
        progress.Bind(ProgressBar.ForegroundProperty, new DynamicResourceExtension(spent > limit ? "Warning" : "IncomeBar"));
        // Keep the result of calling `L` with `$"Потрачено {Money(spent)} из {Money(limit)}"`,
        // `$"{Money(spent)} spent of {Money(limit)}"` in `label`.
        string label = L($"Потрачено {Money(spent)} из {Money(limit)}", $"{Money(spent)} spent of {Money(limit)}");
        // Give the control an accessible name for screen readers.
        AutomationProperties.SetName(progress, label);
        // Return the result of calling `Stack` with `8`, `Text(label, 13, style: "muted")`, `progress`.
        return Stack(8, Text(label, 13, style: "muted"), progress);
    }

    // Plot income and expenses side by side for the selected month and five preceding months.
    private Control TrendChart()
    {
        // Keep the result of calling `Stack` with `10`, `Heading(L("Доходы и расходы", "Income and expenses"))`,
        // `Inline(Legend(L("Доходы", "Income"), "IncomeBar"), Legend(L("Расходы", "Exp…` in `chart`.
        var chart = Stack(10, Heading(L("Доходы и расходы", "Income and expenses")),
            // Call `Inline` with `Legend(L("Доходы", "Income"), "IncomeBar")`,
            // `Legend(L("Расходы", "Expenses"), "ExpenseBar")`.
            Inline(Legend(L("Доходы", "Income"), "IncomeBar"), Legend(L("Расходы", "Expenses"), "ExpenseBar")));
        // Keep the result of calling `AddMonths` with `-5` in `start`.
        DateOnly start = month.AddMonths(-5);
        // Gather six monthly totals ending at the month selected in the UI.
        var history = Enumerable.Range(0, 6).Select(start.AddMonths)
            // On that result, transform each item using `(Month: period, Totals: ledger.Totals(period))`.
            .Select(period => (Month: period, Totals: ledger.Totals(period))).ToArray();
        // Keep the result of calling `Max` with a callback in `maximum`.
        decimal maximum = history.Max(value => Math.Max(value.Totals.Income, value.Totals.Expenses));
        // Keep a new `Grid` in `columns`.
        var columns = new Grid { ColumnDefinitions = new("*,*,*,*,*,*"), ColumnSpacing = 3 };
        // Step through `index` while `index` is below `history.Length`.
        for (int index = 0; index < history.Length; index++)
        {
            // Keep `history[index]` in `item`.
            var item = history[index];
            // Keep a new `StackPanel` in `pair`.
            var pair = new StackPanel
            {
                // Set `Height` to `92`.
                Height = 92, Orientation = Orientation.Horizontal, Spacing = 3,
                // Set `HorizontalAlignment` to `HorizontalAlignment.Center`.
                HorizontalAlignment = HorizontalAlignment.Center
            };
            // Add the result of calling `Bar` with `item.Totals.Income`, `maximum`, `"IncomeBar"` to `pair.Children`.
            pair.Children.Add(Bar(item.Totals.Income, maximum, "IncomeBar"));
            // Add the result of calling `Bar` with `item.Totals.Expenses`, `maximum`, `"ExpenseBar"` to `pair.Children`.
            pair.Children.Add(Bar(item.Totals.Expenses, maximum, "ExpenseBar"));
            // Keep the result of calling `L` with
            // `$"Доходы {Money(item.Totals.Income)}, расходы {Money(item.Totals.Expenses)}"`,
            // `$"Income {Money(item.Totals.Income)}, expenses {Money(item.Totals.Expenses)}"` in `values`.
            string values = L($"Доходы {Money(item.Totals.Income)}, расходы {Money(item.Totals.Expenses)}",
                // Supply formatted text using `Money(item.Totals.Income)`, `Money(item.Totals.Expenses)` as part of the
                // surrounding call or data.
                $"Income {Money(item.Totals.Income)}, expenses {Money(item.Totals.Expenses)}");
            // Keep the result of calling `ToString` with `"MMMM yyyy"`, `Culture` in `period`.
            string period = item.Month.ToString("MMMM yyyy", Culture);
            // Call `SetTip` with `pair`, `period + "\n" + values`.
            ToolTip.SetTip(pair, period + "\n" + values);
            // Give the control an accessible name for screen readers.
            AutomationProperties.SetName(pair, period + ". " + values);
            // Keep the result of calling `Text` with `item.Month.ToString("MMM", Culture).TrimEnd('.')`, `10`, `"muted"` in
            // `date`.
            var date = Text(item.Month.ToString("MMM", Culture).TrimEnd('.'), 10, style: "muted");
            // Set `date.HorizontalAlignment` to `HorizontalAlignment.Center`.
            date.HorizontalAlignment = HorizontalAlignment.Center;
            // Place the result of calling `Stack` with `6`, `pair`, `date` in `columns`.
            Place(columns, Stack(6, pair, date), index);
        }
        // Add `columns` to `chart.Children`.
        chart.Children.Add(columns);
        // Return `chart`.
        return chart;
    }

    // Bar when this method is called.
    private static Control Bar(decimal amount, decimal maximum, string resource)
    {
        // Keep a new `Border` in `bar`.
        var bar = new Border
        {
            // Set `Width` to `12`.
            Width = 12, Height = maximum > 0 && amount > 0 ? Math.Max(3, (double)(amount / maximum) * 90) : 1,
            // Set `CornerRadius` to a new `CornerRadius`.
            CornerRadius = new CornerRadius(4, 4, 0, 0),
            // Set `VerticalAlignment` to `VerticalAlignment.Bottom`.
            VerticalAlignment = VerticalAlignment.Bottom
        };
        // Bind the control property so it can follow the supplied value or resource.
        bar.Bind(Border.BackgroundProperty, new DynamicResourceExtension(amount > 0 ? resource : "Line"));
        // Return `bar`.
        return bar;
    }

    // Legend when this method is called.
    private static Control Legend(string label, string resource)
    {
        // Keep a new `Border` in `swatch`.
        var swatch = new Border { Width = 9, Height = 9, CornerRadius = new CornerRadius(3), VerticalAlignment = VerticalAlignment.Center };
        // Bind the control property so it can follow the supplied value or resource.
        swatch.Bind(Border.BackgroundProperty, new DynamicResourceExtension(resource));
        // Keep a new `StackPanel` in `legend`.
        var legend = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, Margin = new Thickness(0, 0, 6, 0) };
        // Add `swatch` to `legend.Children`.
        legend.Children.Add(swatch);
        // Add the result of calling `Text` with `label`, `11`, `"muted"` to `legend.Children`.
        legend.Children.Add(Text(label, 11, style: "muted"));
        // Return `legend`.
        return legend;
    }

    // Group expenses by category and display their amounts and shares.
    private Control ExpenseChart()
    {
        // Keep the result of calling `Stack` with `12`, `Heading(L("Расходы по категориям", "Spending by category"))` in
        // `chart`.
        var chart = Stack(12, Heading(L("Расходы по категориям", "Spending by category")));
        // Keep the result of calling `ToArray` in `categories`.
        var categories = ledger.ForMonth(month).Where(t => t.Direction == Direction.Expense)
            // On that result, group the items by `t.Category`.
            .GroupBy(t => t.Category).Select(group => (Category: group.Key, Amount: group.Sum(t => t.Amount)))
            // On that result, sort by `group.Amount` from highest to lowest.
            .OrderByDescending(group => group.Amount).ToArray();
        // Keep the result of calling `Sum` with a callback in `total`.
        decimal total = categories.Sum(category => category.Amount);
        // Run this branch if `total` equals `0`.
        if (total == 0)
        {
            // Add the result of calling `Text` with `L("За этот месяц нет расходов.", "There are no expenses this month.")`,
            // `"muted"` to `chart.Children`.
            chart.Children.Add(Text(L("За этот месяц нет расходов.", "There are no expenses this month."), style: "muted"));
            // Return `chart`.
            return chart;
        }
        // Use `category` for each item in `categories`.
        foreach (var category in categories)
        {
            // Keep a new `Grid` in `row`.
            var row = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 8 };
            // Place the result of calling `Text` with `Label(category.Category)`, `13` in `row`.
            Place(row, Text(Label(category.Category), 13));
            // Place the result of calling `Text` with `Money(category.Amount)`, `12`, `FontWeight.SemiBold` in `row`.
            Place(row, Text(Money(category.Amount), 12, FontWeight.SemiBold), 1);
            // Keep a new `ProgressBar` in `bar`.
            var bar = new ProgressBar
            {
                // Set `Maximum` to `100`.
                Maximum = 100, Value = (double)(category.Amount / total * 100), Height = 6
            };
            // Bind the control property so it can follow the supplied value or resource.
            bar.Bind(ProgressBar.ForegroundProperty, new DynamicResourceExtension("IncomeBar"));
            // Give the control an accessible name for screen readers.
            AutomationProperties.SetName(bar, Label(category.Category));
            // Add the result of calling `Stack` with `4`, `row`, `bar` to `chart.Children`.
            chart.Children.Add(Stack(4, row, bar));
        }
        // Return `chart`.
        return chart;
    }

    // Build the budget editor and show the selected month’s spending.
    private Control BudgetPage()
    {
        // Keep the result of calling `Totals` with `month` in `totals`.
        var totals = ledger.Totals(month);
        // Keep a new `TextBox` in `amount`.
        var amount = new TextBox
        {
            // Set `PlaceholderText` to the result of calling `L` with `"Например, 12000"`, `"For example, 12000"`.
            PlaceholderText = L("Например, 12000", "For example, 12000"),
            // Set `Text` to the result of calling `ToString` with `"0.##"`, `Culture` or an empty string based on the
            // condition.
            Text = totals.Budget > 0 ? totals.Budget.ToString("0.##", Culture) : "",
            // Set `MaxLength` to `30`.
            MaxLength = 30,
            // Set `MaxWidth` to `250`.
            MaxWidth = 250,
            // Set `HorizontalAlignment` to `HorizontalAlignment.Left`.
            HorizontalAlignment = HorizontalAlignment.Left,
            // Set `MinWidth` to `190`.
            MinWidth = 190
        };
        // Keep the result of calling `Text` with `""`, `"warning"` in `error`.
        var error = Text("", style: "warning");
        // Keep the result of calling `Button` with `L("Сохранить лимит", "Save limit")`, a callback, `"primary"` in `save`.
        var save = Button(L("Сохранить лимит", "Save limit"), () =>
        {
            // Run this branch if `TryReadAmount` returns false or `IsAmountValid` returns false.
            if (!StatementImport.TryReadAmount(amount.Text ?? "", out decimal limit) || !Transaction.IsAmountValid(limit))
            {
                // Set `error.Text` to the result of calling `L` with
                // `"Введите сумму от 0,01 до 100 000 000 ₽ с двумя знаками после запятой."`,
                // `"Enter 0.01 to 100,000,000 ₽, with up to two decimal places."`.
                error.Text = L("Введите сумму от 0,01 до 100 000 000 ₽ с двумя знаками после запятой.",
                    // Supply this text to the surrounding call or data entry.
                    "Enter 0.01 to 100,000,000 ₽, with up to two decimal places.");
                // Leave this method because `TryReadAmount` returns false or `IsAmountValid` returns false.
                return;
            }
            // Run this branch if `Commit` returns true.
            if (Commit(ledger.SetBudget(month, limit))) Feedback(L("Лимит сохранён.", "Budget saved."));
        }, "primary");
        // Keep the result of calling `Stack` with `12`, `Heading(L("Лимит расходов", "Spending limit"))`,
        // `Text(L("Сумма в рублях на выбранный месяц.", "Amount in rubles for the sele…` and the remaining inputs in `form`.
        var form = Stack(12, Heading(L("Лимит расходов", "Spending limit")),
            // Call `Text` with `L("Сумма в рублях на выбранный месяц.", "Amount in rubles for the selected …`, `"muted"`.
            Text(L("Сумма в рублях на выбранный месяц.", "Amount in rubles for the selected month."), style: "muted"),
            // Supply `amount` as part of the surrounding call or data.
            amount, error);
        // Keep the result of calling `Button` with `L("Убрать лимит", "Remove limit")`, a callback in `remove`.
        var remove = Button(L("Убрать лимит", "Remove limit"), () =>
        {
            // Run this branch if `Commit` returns true.
            if (Commit(ledger.SetBudget(month, 0))) Feedback(L("Лимит удалён.", "Budget removed."));
        });
        // Add the result of calling `Inline` with `save`, `remove` or the result of calling `Inline` with `save` based on
        // the condition to `form.Children`.
        form.Children.Add(totals.Budget > 0 ? Inline(save, remove) : Inline(save));
        // Run this branch if `totals.Budget` is greater than `0`.
        if (totals.Budget > 0) form.Children.Add(ExpenseProgress(totals.Expenses, totals.Budget));
        // Return the result of calling `Stack` with `15`, `Card(form)`, `Card(ExpenseChart())`.
        return Stack(15, Card(form), Card(ExpenseChart()));
    }
}
