// Import Avalonia’s base application, properties, and layout types.
using Avalonia;
// Import screen reader labels and accessible status announcements.
using Avalonia.Automation;
// Import UI controls such as windows, buttons, and text inputs.
using Avalonia.Controls;
// Import alignment values used to place controls inside a layout.
using Avalonia.Layout;
// Import drawing, color, and typography types for the UI.
using Avalonia.Media;
// Import the finance models and services for transactions, accounts, and files.
using StudentFinance.Core;

// Put this file’s types in the StudentFinance.Desktop namespace.
namespace StudentFinance.Desktop;

// Add the transaction list, editor, and delete confirmation to the finance window.
internal sealed partial class MainWindow
{
    // Use `25` as the fixed value for page size.
    private const int PageSize = 25;

    // List the selected month’s transactions and provide actions for editing or exporting them.
    private Control TransactionsPage()
    {
        // Collect this month’s transactions in display order for the list and both export options.
        var monthEntries = ledger.ForMonth(month).OrderByDescending(item => item.Date).ThenByDescending(item => item.Id).ToArray();
        // Keep the result of calling `AsyncButton` with `L("Сохранить месяц в CSV", "Export month CSV")`, a callback in
        // `csvExport`.
        var csvExport = AsyncButton(L("Сохранить месяц в CSV", "Export month CSV"), () => ExportMonthAsync(monthEntries, excel: false));
        // Keep the result of calling `AsyncButton` with `L("Сохранить месяц в Excel", "Export month Excel")`, a callback in
        // `excelExport`.
        var excelExport = AsyncButton(L("Сохранить месяц в Excel", "Export month Excel"), () => ExportMonthAsync(monthEntries, excel: true));
        // Set `csvExport.IsEnabled` to `excelExport.IsEnabled = monthEntries.Length > 0`.
        csvExport.IsEnabled = excelExport.IsEnabled = monthEntries.Length > 0;
        // Keep the result of calling `Inline` with
        // `AsyncButton(L("Добавить операцию", "Add transaction"), () => EditTransactio…`,
        // `Button(L("Импорт выписки", "Import statement"), () => Navigate(Page.Import))`, `excelExport` and the remaining
        // inputs in `actions`.
        var actions = Inline(
            // Call `AsyncButton` with `L("Добавить операцию", "Add transaction")`, a callback, `"primary"`.
            AsyncButton(L("Добавить операцию", "Add transaction"), () => EditTransactionAsync(null), "primary"),
            // Call `Button` with `L("Импорт выписки", "Import statement")`, a callback.
            Button(L("Импорт выписки", "Import statement"), () => Navigate(Page.Import)), excelExport, csvExport);
        // Keep the result of calling `Choices` with
        // `[L("Все операции", "All transactions"), Label(Direction.Expense), Label(Dir…`,
        // `transactionFilter is null ? 0 : (int)transactionFilter + 1` in `filter`.
        var filter = Choices([L("Все операции", "All transactions"), Label(Direction.Expense), Label(Direction.Income)],
            // Supply `0` or `(int)transactionFilter` plus `1` based on the condition as part of the surrounding call or
            // data.
            transactionFilter is null ? 0 : (int)transactionFilter + 1);
        // Give the control an accessible name for screen readers.
        AutomationProperties.SetName(filter, L("Тип операции", "Transaction type"));
        // Set `filter.MaxWidth` to `240`.
        filter.MaxWidth = 240;
        // Register a callback for `filter.SelectionChanged` that runs when the event is raised.
        filter.SelectionChanged += (_, _) =>
        {
            // Set `transactionFilter` to `(Direction)(filter.SelectedIndex - 1)` or null based on the condition.
            transactionFilter = filter.SelectedIndex > 0 ? (Direction)(filter.SelectedIndex - 1) : null;
            // Set `transactionPage` to `0`.
            transactionPage = 0;
            // Rebuild the visible page using the current app state.
            Render();
        };
        // Keep the result of calling `Stack` with `12`, `Inline(filter)` in `list`.
        var list = Stack(12, Inline(filter));
        // Keep the result of calling `ToArray` in `entries`.
        var entries = monthEntries.Where(item => transactionFilter is null || item.Direction == transactionFilter).ToArray();
        // Run this branch if `entries.Length` equals `0`.
        if (entries.Length == 0)
            // Add the result of calling `Text` with
            // `L("За этот месяц нет подходящих операций.", "There are no matching transact…`, `"muted"` to `list.Children`.
            list.Children.Add(Text(L("За этот месяц нет подходящих операций.", "There are no matching transactions this month."), style: "muted"));
        // Keep the result of calling `Max` with `1`, `(entries.Length + PageSize - 1) / PageSize` in `pages`.
        int pages = Math.Max(1, (entries.Length + PageSize - 1) / PageSize);
        // Set `transactionPage` to the result of calling `Clamp` with `transactionPage`, `0`, `pages - 1`.
        transactionPage = Math.Clamp(transactionPage, 0, pages - 1);
        // Use `entry` for each item in the result of calling `Take` with `PageSize`.
        foreach (var entry in entries.Skip(transactionPage * PageSize).Take(PageSize))
            // Add the result of calling `TransactionLine` with `entry`, `true` to `list.Children`.
            list.Children.Add(TransactionLine(entry, includeActions: true));
        // Run this branch if `pages` is greater than `1`.
        if (pages > 1)
            // Add the result of calling `Pagination` with `transactionPage`, `pages`, a callback to `list.Children`.
            list.Children.Add(Pagination(transactionPage, pages, index => { transactionPage = index; Render(); }));
        // Return the result of calling `Stack` with `15`, `actions`, `Card(list)`.
        return Stack(15, actions, Card(list));
    }

    // Build a row showing one transaction’s details, amount, and available actions.
    private Control TransactionLine(Transaction entry, bool includeActions)
    {
        // Keep a new `Grid` in `line`.
        var line = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 10 };
        // Place the result of calling `Stack` with `3`, `Text(entry.Description, 14, FontWeight.SemiBold)`,
        // `Text($"{entry.Date.ToString("d MMM yyyy", Culture)} · {Label(entry.Category…` in `line`.
        Place(line, Stack(3, Text(entry.Description, 14, FontWeight.SemiBold),
            // Call `Text` with `$"{entry.Date.ToString("d MMM yyyy", Culture)} · {Label(entry.Category)}"`, `12`, `"muted"`.
            Text($"{entry.Date.ToString("d MMM yyyy", Culture)}  ·  {Label(entry.Category)}", 12, style: "muted")));
        // Keep `"+"` or `"−"` based on the condition in `signed`.
        var signed = entry.Direction == Direction.Income ? "+" : "−";
        // Place the result of calling `Text` with `$"{signed}{Money(entry.Amount)}"`, `14`, `FontWeight.SemiBold` and the
        // remaining inputs in `line`.
        Place(line, Text($"{signed}{Money(entry.Amount)}", 14, FontWeight.SemiBold,
            // Supply `"positive"` or null based on the condition as part of the surrounding call or data.
            entry.Direction == Direction.Income ? "positive" : null), 1);
        // Keep the result of calling `Stack` with `7`, `line` in `row`.
        var row = Stack(7, line);
        // Run this branch if `includeActions` is true.
        if (includeActions)
            // Add the result of calling `Inline` with
            // `AsyncButton(L("Изменить", "Edit"), () => EditTransactionAsync(entry))`,
            // `AsyncButton(L("Удалить", "Delete"), () => DeleteTransactionAsync(entry))` to `row.Children`.
            row.Children.Add(Inline(
                // Call `AsyncButton` with `L("Изменить", "Edit")`, a callback.
                AsyncButton(L("Изменить", "Edit"), () => EditTransactionAsync(entry)),
                // Call `AsyncButton` with `L("Удалить", "Delete")`, a callback.
                AsyncButton(L("Удалить", "Delete"), () => DeleteTransactionAsync(entry))));
        // Return the result of calling `Tinted` with `row`.
        return Tinted(row);
    }

    // Ask for confirmation before removing the selected transaction from the ledger.
    private async Task DeleteTransactionAsync(Transaction entry)
    {
        // Keep the result after awaiting calling `ConfirmAsync` with `L("Удалить операцию?", "Delete transaction?")`,
        // `$"{entry.Description} · {Money(entry.Amount)}"`, `L("Удалить", "Delete")` in `confirm`.
        bool confirm = await ConfirmAsync(L("Удалить операцию?", "Delete transaction?"),
            // Supply formatted text using `entry.Description`, `Money(entry.Amount)` as part of the surrounding call or
            // data.
            $"{entry.Description} · {Money(entry.Amount)}", L("Удалить", "Delete"));
        // Run this branch if `confirm` is true and `Commit` returns true.
        if (confirm && Commit(ledger.Remove(entry.Id)))
            // Show the result of calling `L` with `"Операция удалена."`, `"Transaction deleted."` as feedback in the window.
            Feedback(L("Операция удалена.", "Transaction deleted."));
    }

    // Open the transaction form, validate the inputs, and save the result.
    private async Task EditTransactionAsync(Transaction? entry)
    {
        // Keep the result of calling `L` with `"Новая операция"`, `"New transaction"` or the result of calling `L` with
        // `"Изменить операцию"`, `"Edit transaction"` based on the condition in `title`.
        string title = entry is null ? L("Новая операция", "New transaction") : L("Изменить операцию", "Edit transaction");
        // Keep the result of calling `Dialog` with `title`, `470` in `dialog`.
        var dialog = Dialog(title, 470);
        // Keep a new `TextBox` in `description`.
        var description = new TextBox { Text = entry?.Description, MaxLength = Transaction.MaximumDescriptionLength };
        // Keep a new `TextBox` in `date`.
        var date = new TextBox
        {
            // Set `PlaceholderText` to the result of calling `L` with `"ГГГГ-ММ-ДД"`, `"YYYY-MM-DD"`.
            PlaceholderText = L("ГГГГ-ММ-ДД", "YYYY-MM-DD"),
            // Set `Text` to the result of calling `ToString` with `"yyyy-MM-dd"`,
            // `System.Globalization.CultureInfo.InvariantCulture`.
            Text = (entry?.Date ?? (Ledger.MonthOf(DateOnly.FromDateTime(DateTime.Today)) == month
                // Use the result of calling `FromDateTime` with `DateTime.Today` when the condition is true.
                ? DateOnly.FromDateTime(DateTime.Today) : month)).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            // Set `MaxLength` to `10`.
            MaxLength = 10
        };
        // Keep a new `TextBox` in `amount`.
        var amount = new TextBox { Text = entry?.Amount.ToString("0.##", Culture), MaxLength = 30 };
        // Keep the result of calling `Choices` with `[Label(Direction.Expense), Label(Direction.Income)]`,
        // `(int)(entry?.Direction ?? Direction.Expense)` in `type`.
        var type = Choices([Label(Direction.Expense), Label(Direction.Income)], (int)(entry?.Direction ?? Direction.Expense));
        // Keep the result of calling `ToArray` in `categories`.
        Category[] categories = Ledger.CategoriesFor((Direction)type.SelectedIndex).ToArray();
        // Keep the result of calling `Choices` with `categories.Select(Label)`,
        // `Array.IndexOf(categories, entry?.Category ?? Category.Other)` in `category`.
        var category = Choices(categories.Select(Label), Array.IndexOf(categories, entry?.Category ?? Category.Other));
        // Register a callback for `type.SelectionChanged` that runs when the event is raised.
        type.SelectionChanged += (_, _) =>
        {
            // Stop here if `type.SelectedIndex` is below `0`.
            if (type.SelectedIndex < 0) return;
            // Set `categories` to the result of calling `ToArray`.
            categories = Ledger.CategoriesFor((Direction)type.SelectedIndex).ToArray();
            // Set `category.ItemsSource` to the result of calling `ToArray`.
            category.ItemsSource = categories.Select(Label).ToArray();
            // Set `category.SelectedIndex` to the result of calling `IndexOf` with `categories`, `Category.Other`.
            category.SelectedIndex = Array.IndexOf(categories, Category.Other);
        };
        // Keep the result of calling `Text` with `""`, `"warning"` in `error`.
        var error = Text("", style: "warning");
        // Keep the result of calling `Button` with `L("Сохранить", "Save")`, a callback, `"primary"` in `confirm`.
        var confirm = Button(L("Сохранить", "Save"), () =>
        {
            // Keep `description.Text?.Trim()`, falling back to an empty string if it is null in `note`.
            string note = description.Text?.Trim() ?? "";
            // Run this branch if `note.Length` equals `0`.
            if (note.Length == 0)
            {
                // Set `error.Text` to the result of calling `L` with `"Введите описание операции."`,
                // `"Enter a description."`.
                error.Text = L("Введите описание операции.", "Enter a description.");
                // Leave this method because `note.Length` equals `0`.
                return;
            }
            // Run this branch if `TryParseExact` returns false or `SupportsDate` returns false.
            if (!DateOnly.TryParseExact(date.Text, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                // Supply `System.Globalization.DateTimeStyles.None` as part of the surrounding call or data.
                System.Globalization.DateTimeStyles.None, out DateOnly day) || !Ledger.SupportsDate(day))
            {
                // Set `error.Text` to the result of calling `L` with
                // `"Укажите дату в формате ГГГГ-ММ-ДД (год от 1900 до 9998)."`,
                // `"Use YYYY-MM-DD with a year from 1900 to 9998."`.
                error.Text = L("Укажите дату в формате ГГГГ-ММ-ДД (год от 1900 до 9998).",
                    // Supply this text to the surrounding call or data entry.
                    "Use YYYY-MM-DD with a year from 1900 to 9998.");
                // Leave this method because `TryParseExact` returns false or `SupportsDate` returns false.
                return;
            }
            // Run this branch if `TryReadAmount` returns false or `IsAmountValid` returns false.
            if (!StatementImport.TryReadAmount(amount.Text ?? "", out decimal value) || !Transaction.IsAmountValid(value))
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
            // Stop here if `type.SelectedIndex` is below `0` or `category.SelectedIndex` is below `0`.
            if (type.SelectedIndex < 0 || category.SelectedIndex < 0) return;
            // Run this branch if `entry` is null and `ledger.Transactions.Length` is at least `Ledger.MaximumTransactions`.
            if (entry is null && ledger.Transactions.Length >= Ledger.MaximumTransactions)
            {
                // Set `error.Text` to the result of calling `L` with `"Достигнут лимит в 25 000 операций."`,
                // `"The limit of 25,000 transactions has been reached."`.
                error.Text = L("Достигнут лимит в 25 000 операций.", "The limit of 25,000 transactions has been reached.");
                // Leave this method because `entry` is null and `ledger.Transactions.Length` is at least
                // `Ledger.MaximumTransactions`.
                return;
            }
            // Keep a new `Transaction` in `updated`.
            var updated = new Transaction(entry?.Id ?? Guid.NewGuid(), day, (Direction)type.SelectedIndex, value,
                // Supply `categories[category.SelectedIndex]` as part of the surrounding call or data.
                categories[category.SelectedIndex], note, entry?.ImportKey);
            // Call `Close` with `updated`.
            dialog.Close(updated);
        }, "primary");
        // Keep the result of calling `Stack` with `12`, `Heading(title)`, `Field(L("Описание", "Description"), description)`
        // and the remaining inputs in `form`.
        var form = Stack(12, Heading(title),
            // Call `Field` with `L("Описание", "Description")`, `description`.
            Field(L("Описание", "Description"), description),
            // Call `Field` with `L("Дата (ГГГГ-ММ-ДД)", "Date (YYYY-MM-DD)")`, `date`.
            Field(L("Дата (ГГГГ-ММ-ДД)", "Date (YYYY-MM-DD)"), date),
            // Call `Field` with `L("Сумма, ₽", "Amount, ₽")`, `amount`.
            Field(L("Сумма, ₽", "Amount, ₽"), amount),
            // Call `Field` with `L("Тип операции", "Transaction type")`, `type`.
            Field(L("Тип операции", "Transaction type"), type),
            // Call `Field` with `L("Категория", "Category")`, `category`.
            Field(L("Категория", "Category"), category),
            // Supply `error` as part of the surrounding call or data.
            error, Inline(confirm, Button(L("Отмена", "Cancel"), () => dialog.Close())));
        // Set `dialog.Content` to the result of calling `DialogBody` with `form`.
        dialog.Content = DialogBody(form);
        // Register a callback for `dialog.Opened` that runs when the event is raised.
        dialog.Opened += (_, _) => description.Focus();
        // Keep the result after awaiting calling `ShowDialog` with `this` in `result`.
        var result = await dialog.ShowDialog<Transaction?>(this);
        // Run this branch if `result` is not null and `Commit` returns true.
        if (result is not null && Commit(ledger.Upsert(result)))
        {
            // Set `month` to the result of calling `MonthOf` with `result.Date`.
            month = Ledger.MonthOf(result.Date);
            // Set `page` to `Page.Transactions`.
            page = Page.Transactions;
            // Set `transactionFilter` to null.
            transactionFilter = null;
            // Set `transactionPage` to `0`.
            transactionPage = 0;
            // Show the result of calling `L` with `"Операция сохранена."`, `"Transaction saved."` as feedback in the window.
            Feedback(L("Операция сохранена.", "Transaction saved."));
        }
    }

    // Field when this method is called.
    private static Control Field(string title, Control control)
    {
        // Give the control an accessible name for screen readers.
        AutomationProperties.SetName(control, title);
        // Return the result of calling `Stack` with `5`, `Text(title, 13, FontWeight.SemiBold)`, `control`.
        return Stack(5, Text(title, 13, FontWeight.SemiBold), control);
    }

    // Build previous and next controls for a paged list.
    private Control Pagination(int index, int total, Action<int> select)
    {
        // Keep the result of calling `Button` with `L("Назад", "Previous")`, a callback in `previous`.
        var previous = Button(L("Назад", "Previous"), () => select(index - 1));
        // Set `previous.IsEnabled` to `index > 0`.
        previous.IsEnabled = index > 0;
        // Keep the result of calling `Button` with `L("Далее", "Next")`, a callback in `next`.
        var next = Button(L("Далее", "Next"), () => select(index + 1));
        // Set `next.IsEnabled` to `index + 1 < total`.
        next.IsEnabled = index + 1 < total;
        // Keep the result of calling `Text` with `$"{index + 1} / {total}"`, `13`, `"muted"` in `count`.
        var count = Text($"{index + 1} / {total}", 13, style: "muted");
        // Set `count.VerticalAlignment` to `VerticalAlignment.Center`.
        count.VerticalAlignment = VerticalAlignment.Center;
        // Return the result of calling `Inline` with `previous`, `count`, `next`.
        return Inline(previous, count, next);
    }
}
