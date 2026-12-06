using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using StudentFinance.Core;

namespace StudentFinance.Desktop;

internal sealed partial class MainWindow
{
    private const int PageSize = 25;

    private Control TransactionsPage()
    {
        var monthEntries = ledger.ForMonth(month).OrderByDescending(item => item.Date).ThenByDescending(item => item.Id).ToArray();
        var csvExport = AsyncButton(L("Сохранить месяц в CSV", "Export month CSV"), () => ExportMonthAsync(monthEntries, excel: false));
        var excelExport = AsyncButton(L("Сохранить месяц в Excel", "Export month Excel"), () => ExportMonthAsync(monthEntries, excel: true));
        csvExport.IsEnabled = excelExport.IsEnabled = monthEntries.Length > 0;
        var actions = Inline(
            AsyncButton(L("Добавить операцию", "Add transaction"), () => EditTransactionAsync(null), "primary"),
            Button(L("Импорт выписки", "Import statement"), () => Navigate(Page.Import)), excelExport, csvExport);
        var filter = Choices([L("Все операции", "All transactions"), Label(Direction.Expense), Label(Direction.Income)],
            transactionFilter is null ? 0 : (int)transactionFilter + 1);
        AutomationProperties.SetName(filter, L("Тип операции", "Transaction type"));
        filter.MaxWidth = 240;
        filter.SelectionChanged += (_, _) =>
        {
            transactionFilter = filter.SelectedIndex > 0 ? (Direction)(filter.SelectedIndex - 1) : null;
            transactionPage = 0;
            Render();
        };
        var list = Stack(12, Inline(filter));
        var entries = monthEntries.Where(item => transactionFilter is null || item.Direction == transactionFilter).ToArray();
        if (entries.Length == 0)
            list.Children.Add(Text(L("За этот месяц нет подходящих операций.", "There are no matching transactions this month."), style: "muted"));
        int pages = Math.Max(1, (entries.Length + PageSize - 1) / PageSize);
        transactionPage = Math.Clamp(transactionPage, 0, pages - 1);
        foreach (var entry in entries.Skip(transactionPage * PageSize).Take(PageSize))
            list.Children.Add(TransactionLine(entry, includeActions: true));
        if (pages > 1)
            list.Children.Add(Pagination(transactionPage, pages, index => { transactionPage = index; Render(); }));
        return Stack(15, actions, Card(list));
    }

    private Control TransactionLine(Transaction entry, bool includeActions)
    {
        var line = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 10 };
        Place(line, Stack(3, Text(entry.Description, 14, FontWeight.SemiBold),
            Text($"{entry.Date.ToString("d MMM yyyy", Culture)}  ·  {Label(entry.Category)}", 12, style: "muted")));
        var signed = entry.Direction == Direction.Income ? "+" : "−";
        Place(line, Text($"{signed}{Money(entry.Amount)}", 14, FontWeight.SemiBold,
            entry.Direction == Direction.Income ? "positive" : null), 1);
        var row = Stack(7, line);
        if (includeActions)
            row.Children.Add(Inline(
                AsyncButton(L("Изменить", "Edit"), () => EditTransactionAsync(entry)),
                AsyncButton(L("Удалить", "Delete"), () => DeleteTransactionAsync(entry))));
        return Tinted(row);
    }

    private async Task DeleteTransactionAsync(Transaction entry)
    {
        bool confirm = await ConfirmAsync(L("Удалить операцию?", "Delete transaction?"),
            $"{entry.Description} · {Money(entry.Amount)}", L("Удалить", "Delete"));
        if (confirm && Commit(ledger.Remove(entry.Id)))
            Feedback(L("Операция удалена.", "Transaction deleted."));
    }

    private async Task EditTransactionAsync(Transaction? entry)
    {
        string title = entry is null ? L("Новая операция", "New transaction") : L("Изменить операцию", "Edit transaction");
        var dialog = Dialog(title, 470);
        var description = new TextBox { Text = entry?.Description, MaxLength = Transaction.MaximumDescriptionLength };
        var date = new TextBox
        {
            PlaceholderText = L("ГГГГ-ММ-ДД", "YYYY-MM-DD"),
            Text = (entry?.Date ?? (Ledger.MonthOf(DateOnly.FromDateTime(DateTime.Today)) == month
                ? DateOnly.FromDateTime(DateTime.Today) : month)).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            MaxLength = 10
        };
        var amount = new TextBox { Text = entry?.Amount.ToString("0.##", Culture), MaxLength = 30 };
        var type = Choices([Label(Direction.Expense), Label(Direction.Income)], (int)(entry?.Direction ?? Direction.Expense));
        Category[] categories = Ledger.CategoriesFor((Direction)type.SelectedIndex).ToArray();
        var category = Choices(categories.Select(Label), Array.IndexOf(categories, entry?.Category ?? Category.Other));
        type.SelectionChanged += (_, _) =>
        {
            if (type.SelectedIndex < 0) return;
            categories = Ledger.CategoriesFor((Direction)type.SelectedIndex).ToArray();
            category.ItemsSource = categories.Select(Label).ToArray();
            category.SelectedIndex = Array.IndexOf(categories, Category.Other);
        };
        var error = Text("", style: "warning");
        var confirm = Button(L("Сохранить", "Save"), () =>
        {
            string note = description.Text?.Trim() ?? "";
            if (note.Length == 0)
            {
                error.Text = L("Введите описание операции.", "Enter a description.");
                return;
            }
            if (!DateOnly.TryParseExact(date.Text, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out DateOnly day) || !Ledger.SupportsDate(day))
            {
                error.Text = L("Укажите дату в формате ГГГГ-ММ-ДД (год от 1900 до 9998).",
                    "Use YYYY-MM-DD with a year from 1900 to 9998.");
                return;
            }
            if (!StatementImport.TryReadAmount(amount.Text ?? "", out decimal value) || !Transaction.IsAmountValid(value))
            {
                error.Text = L("Введите сумму от 0,01 до 100 000 000 ₽ с двумя знаками после запятой.",
                    "Enter 0.01 to 100,000,000 ₽, with up to two decimal places.");
                return;
            }
            if (type.SelectedIndex < 0 || category.SelectedIndex < 0) return;
            if (entry is null && ledger.Transactions.Length >= Ledger.MaximumTransactions)
            {
                error.Text = L("Достигнут лимит в 25 000 операций.", "The limit of 25,000 transactions has been reached.");
                return;
            }
            var updated = new Transaction(entry?.Id ?? Guid.NewGuid(), day, (Direction)type.SelectedIndex, value,
                categories[category.SelectedIndex], note, entry?.ImportKey);
            dialog.Close(updated);
        }, "primary");
        var form = Stack(12, Heading(title),
            Field(L("Описание", "Description"), description),
            Field(L("Дата (ГГГГ-ММ-ДД)", "Date (YYYY-MM-DD)"), date),
            Field(L("Сумма, ₽", "Amount, ₽"), amount),
            Field(L("Тип операции", "Transaction type"), type),
            Field(L("Категория", "Category"), category),
            error, Inline(confirm, Button(L("Отмена", "Cancel"), () => dialog.Close())));
        dialog.Content = DialogBody(form);
        dialog.Opened += (_, _) => description.Focus();
        var result = await dialog.ShowDialog<Transaction?>(this);
        if (result is not null && Commit(ledger.Upsert(result)))
        {
            month = Ledger.MonthOf(result.Date);
            page = Page.Transactions;
            transactionFilter = null;
            transactionPage = 0;
            Feedback(L("Операция сохранена.", "Transaction saved."));
        }
    }

    private static Control Field(string title, Control control)
    {
        AutomationProperties.SetName(control, title);
        return Stack(5, Text(title, 13, FontWeight.SemiBold), control);
    }

    private Control Pagination(int index, int total, Action<int> select)
    {
        var previous = Button(L("Назад", "Previous"), () => select(index - 1));
        previous.IsEnabled = index > 0;
        var next = Button(L("Далее", "Next"), () => select(index + 1));
        next.IsEnabled = index + 1 < total;
        var count = Text($"{index + 1} / {total}", 13, style: "muted");
        count.VerticalAlignment = VerticalAlignment.Center;
        return Inline(previous, count, next);
    }
}
