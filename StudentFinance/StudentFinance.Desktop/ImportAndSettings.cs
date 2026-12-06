using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using StudentFinance.Core;

namespace StudentFinance.Desktop;

internal sealed partial class MainWindow
{
    private sealed class ReviewRow(ImportRow row)
    {
        public ImportRow Row { get; } = row;
        public Category Category { get; set; } = row.Transaction?.Category ?? Category.Other;
        public bool Selected { get; set; } = row.Transaction is not null && !row.IsDuplicate;
    }

    private ReviewRow[] preview = [];
    private string? statementName;
    private string? statementPath;
    private string? lastStatementFolder;
    private int importPage;

    private Control ImportPage()
    {
        var source = Stack(9,
            Heading(L("Выписка в CSV", "CSV statement")),
            Text(L("Откройте выписку CSV из папки, куда вы её сохранили. Файл содержит дату, сумму и описание операций.",
                "Open a CSV statement from the folder where you saved it. A CSV is a table with dates, amounts and descriptions."), style: "muted"),
            Inline(AsyncButton(L("Выбрать CSV", "Choose CSV"), OpenStatementAsync, "primary"),
                Button(L("Загрузить пример", "Load sample"), () =>
                    ShowPreview(SampleCsv(), L("Учебный пример · вымышленные операции", "Sample statement · fictional transactions"))),
                Button(L("Экспорт моих операций", "Export my transactions"), () => Navigate(Page.Transactions))));
        var content = Stack(15, Card(source));
        if (statementName is null) return content;

        var options = Stack(10, Heading(statementName));
        if (statementPath is not null)
            options.Children.Add(new SelectableTextBlock { Text = statementPath, TextWrapping = TextWrapping.Wrap, FontSize = 12 });
        var ready = preview.Where(row => row.Row.Transaction is not null && !row.Row.IsDuplicate).ToArray();
        int duplicates = preview.Count(row => row.Row.IsDuplicate);
        int invalid = preview.Count(row => row.Row.Issue.HasValue);
        options.Children.Add(Text(L($"Готово к импорту: {ready.Length}  ·  Дубликаты: {duplicates}  ·  Ошибки: {invalid}",
            $"Ready: {ready.Length}  ·  Duplicates: {duplicates}  ·  Errors: {invalid}"), 13, style: "muted"));
        if (preview.Length == 0) options.Children.Add(Text(L("В файле нет операций.", "The file has no transactions."), style: "muted"));
        var confirm = new Button();
        confirm.Classes.Add("primary");
        void UpdateConfirm()
        {
            int count = ready.Count(row => row.Selected);
            confirm.Content = L($"Импортировать ({count})", $"Import ({count})");
            confirm.IsEnabled = count > 0;
        }
        confirm.Click += (_, _) => ImportSelected();
        UpdateConfirm();
        if (ready.Length > 0)
        {
            options.Children.Add(Inline(confirm, Button(L("Выбрать все", "Select all"), () => SelectRows(true)),
                Button(L("Снять выбор", "Clear selection"), () => SelectRows(false))));
        }
        content.Children.Add(Card(options));

        int pages = Math.Max(1, (preview.Length + PageSize - 1) / PageSize);
        foreach (var item in preview.Skip(importPage * PageSize).Take(PageSize))
            content.Children.Add(ImportLine(item, UpdateConfirm));
        if (pages > 1)
            content.Children.Add(Pagination(importPage, pages, index => { importPage = index; Render(); }));
        return content;
    }

    private void SelectRows(bool selected)
    {
        foreach (var item in preview.Where(item => item.Row.Transaction is not null && !item.Row.IsDuplicate))
            item.Selected = selected;
        Render();
    }

    private Control ImportLine(ReviewRow item, Action updateConfirm)
    {
        if (item.Row.Transaction is not { } transaction)
            return Tinted(Text(L($"Строка {item.Row.Line} · {IssueText(item.Row.Issue)}",
                $"Row {item.Row.Line} · {IssueText(item.Row.Issue)}"), style: "warning"));

        var grid = new Grid { ColumnDefinitions = new("Auto,*,Auto"), ColumnSpacing = 10 };
        var include = new CheckBox { IsChecked = item.Selected, IsEnabled = !item.Row.IsDuplicate };
        Avalonia.Automation.AutomationProperties.SetName(include,
            L($"Импортировать строку {item.Row.Line}", $"Import row {item.Row.Line}"));
        include.IsCheckedChanged += (_, _) => { item.Selected = include.IsChecked == true; updateConfirm(); };
        Place(grid, include);
        var signed = transaction.Direction == Direction.Income ? "+" : "−";
        Place(grid, Stack(3, Text(transaction.Description, 14, FontWeight.SemiBold),
            Text($"{transaction.Date.ToString("d MMM yyyy", Culture)}  ·  {signed}{Money(transaction.Amount)}", 12, style: "muted")), 1);
        if (item.Row.IsDuplicate)
            Place(grid, Text(L("Дубликат", "Duplicate"), 13, style: "muted"), 2);
        else
        {
            var categories = Ledger.CategoriesFor(transaction.Direction).ToArray();
            var category = Choices(categories.Select(Label), Array.IndexOf(categories, item.Category));
            Avalonia.Automation.AutomationProperties.SetName(category, L("Категория", "Category"));
            category.MinWidth = 128;
            category.SelectionChanged += (_, _) =>
            {
                if (category.SelectedIndex >= 0) item.Category = categories[category.SelectedIndex];
            };
            Place(grid, category, 2);
        }
        return Tinted(grid);
    }

    private string IssueText(ImportIssue? issue) => issue switch
    {
        ImportIssue.InvalidDate => L("Некорректная дата", "Invalid date"),
        ImportIssue.InvalidAmount => L("Некорректная сумма", "Invalid amount"),
        ImportIssue.InvalidDirection => L("Некорректный тип операции", "Invalid transaction type"),
        ImportIssue.UnsupportedCurrency => L("Поддерживаются только рубли", "Only rubles are supported"),
        _ => L("Отсутствует поле или нарушен формат строки", "Missing field or malformed row")
    };

    private void ShowPreview(string csv, string name, string? path = null)
    {
        preview = StatementImport.Preview(csv, ledger.Transactions).Select(row => new ReviewRow(row)).ToArray();
        statementName = name;
        statementPath = path;
        importPage = 0;
        notice = null;
        Render();
    }

    private void ClearImportPreview()
    {
        preview = [];
        statementName = null;
        statementPath = null;
    }

    private async Task OpenStatementAsync()
    {
        try
        {
            using var recent = lastStatementFolder is { } folder
                ? await StorageProvider.TryGetFolderFromPathAsync(folder)
                : null;
            using var downloads = recent is null ? await StorageProvider.TryGetWellKnownFolderAsync(WellKnownFolder.Downloads) : null;
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = L("Выберите выписку CSV", "Choose a CSV statement"),
                SuggestedStartLocation = recent ?? downloads,
                FileTypeFilter = [new FilePickerFileType("CSV") { Patterns = ["*.csv", "*.tsv"] }],
            });
            using var file = files.FirstOrDefault();
            if (file is null) return;
            await using var input = await file.OpenReadAsync();
            var data = await ReadFileAsync(input, StatementImport.MaximumBytes);
            string? path = file.TryGetLocalPath();
            ShowPreview(StatementImport.Decode(data), file.Name, path ?? file.Path.ToString());
            if (path is not null) lastStatementFolder = Path.GetDirectoryName(path);
        }
        catch (InvalidDataException)
        {
            Feedback(L("Нужен CSV с полями даты, суммы и описания. Максимум 4 МБ и 2 000 строк.",
                "Use a CSV with date, amount and description columns. The limit is 4 MB and 2,000 rows."), error: true);
        }
        catch (Exception exception) when (IsFileError(exception))
        {
            Feedback(L("Не удалось открыть выписку.", "Couldn't open the statement."), error: true);
        }
    }

    private static string SampleCsv()
    {
        var csv = new StringBuilder("date;amount;description\n");
        var sample = new (int MonthsAgo, int Day, int Amount, string Description)[]
        {
            (2, 1, 15000, "Стипендия"), (2, 3, -5200, "Общежитие"),
            (2, 7, -2100, "Продукты"), (1, 1, 16500, "Стипендия"),
            (1, 3, -5200, "Общежитие"), (1, 15, -2300, "Учебник"),
            (0, 1, 18000, "Стипендия"), (0, 2, -5900, "Общежитие"),
            (0, 3, -1850, "ВкусВилл"), (0, 4, -750, "Метро"),
            (0, 5, -940, "Учебник")
        };
        // Keep the built-in fixture stable across language switches so re-import detects it.
        var current = Ledger.MonthOf(DateOnly.FromDateTime(DateTime.Today));
        foreach (var entry in sample)
        {
            var day = current.AddMonths(-entry.MonthsAgo).AddDays(entry.Day - 1);
            csv.Append(FormattableString.Invariant($"{day:yyyy-MM-dd};{entry.Amount};{entry.Description}\n"));
        }
        return csv.ToString();
    }

    private void ImportSelected()
    {
        var selected = preview.Where(item => item.Selected && !item.Row.IsDuplicate && item.Row.Transaction is not null)
            .Select(item => item.Row.Transaction! with { Category = item.Category }).ToArray();
        if (selected.Length == 0) return;
        if (ledger.Transactions.Length + selected.Length > Ledger.MaximumTransactions)
        {
            Feedback(L("Выбрано слишком много операций. Можно хранить до 25 000 записей.",
                "Too many transactions selected. The ledger can hold up to 25,000 entries."), error: true);
            return;
        }
        if (Commit(ledger with { Transactions = [.. ledger.Transactions, .. selected] }))
        {
            ClearImportPreview();
            month = Ledger.MonthOf(selected.Max(transaction => transaction.Date));
            page = Page.Overview;
            Feedback(L($"Добавлено операций: {selected.Length}.", $"Imported transactions: {selected.Length}."));
        }
    }

    private async Task ExportMonthAsync(Transaction[] transactions, bool excel)
    {
        string extension = excel ? "xlsx" : "csv";
        string format = excel ? "Excel" : "CSV";
        string fileName = FormattableString.Invariant($"student-finance-{month:yyyy-MM}.{extension}");
        var language = ledger.Settings.Language;
        try
        {
            using var downloads = await StorageProvider.TryGetWellKnownFolderAsync(WellKnownFolder.Downloads);
            using var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = L($"Сохранить {format}", $"Save {format}"),
                SuggestedStartLocation = downloads,
                SuggestedFileName = fileName,
                DefaultExtension = extension,
                FileTypeChoices = [new FilePickerFileType(format) { Patterns = [$"*.{extension}"] }]
            });
            if (file is null) return;
            string? path = file.TryGetLocalPath();
            if (path is not null)
            {
                if (excel)
                    StatementWorkbook.Save(path, transactions, language);
                else
                    StatementCsv.Save(path, StatementCsv.Create(transactions));
                lastStatementFolder = Path.GetDirectoryName(path);
            }
            else if (excel)
            {
                using var buffer = new MemoryStream();
                StatementWorkbook.Write(buffer, transactions, language);
                buffer.Position = 0;
                await using var output = await file.OpenWriteAsync();
                if (output.CanSeek) output.SetLength(0);
                await buffer.CopyToAsync(output);
            }
            else
            {
                await using var output = await file.OpenWriteAsync();
                if (output.CanSeek) output.SetLength(0);
                StatementCsv.Write(output, StatementCsv.Create(transactions));
            }
            Feedback(excel ? L("Файл Excel сохранён", "Excel file saved") : L("CSV сохранён", "CSV saved"));
        }
        catch (Exception exception) when (IsFileError(exception))
        {
            Feedback(L($"Не удалось сохранить {format}. Проверьте доступ к выбранной папке.",
                $"Couldn't save the {format} file. Check access to the selected folder."), error: true);
        }
    }

    private Control SettingsPage()
    {
        var languages = Choices(["Русский", "English"], (int)ledger.Settings.Language);
        var appearances = Choices([L("Светлая", "Light"), L("Тёмная", "Dark")], (int)ledger.Settings.Appearance);
        var preferences = Stack(12, Heading(L("Интерфейс", "Appearance")),
            Field(L("Язык", "Language"), languages),
            Field(L("Тема", "Theme"), appearances),
            Inline(Button(L("Применить", "Apply"), () =>
            {
                var settings = new Preferences((Language)languages.SelectedIndex, (Appearance)appearances.SelectedIndex);
                if (Commit(ledger with { Settings = settings }))
                    Feedback(L("Настройки сохранены.", "Settings saved."));
            }, "primary")));
        preferences.MaxWidth = 350;
        preferences.HorizontalAlignment = HorizontalAlignment.Left;
        var backups = Stack(12, Heading(L("Данные", "Data")),
            Text(L("Операции, бюджет и настройки сохраняются на этом устройстве. Резервную копию JSON можно перенести на другой компьютер.",
                "Transactions, budgets and preferences are saved on this device. A JSON backup can be moved to another computer."), style: "muted"),
            Inline(AsyncButton(L("Сохранить копию", "Save backup"), ExportBackupAsync),
                AsyncButton(L("Загрузить копию", "Load backup"), ImportBackupAsync)));
        return Stack(15, Card(preferences), Card(backups));
    }

    private static FilePickerFileType JsonFile => new("JSON") { Patterns = ["*.json"] };

    private async Task ExportBackupAsync()
    {
        if (requiresRestore)
        {
            Feedback(L("Сначала восстановите данные из резервной копии.", "Restore your data from a backup first."), error: true);
            return;
        }
        try
        {
            using var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = L("Сохранить резервную копию", "Save backup"),
                SuggestedFileName = "student-finance-backup.json",
                DefaultExtension = "json",
                FileTypeChoices = [JsonFile]
            });
            if (file is null) return;
            if (file.TryGetLocalPath() is { } path)
                new LedgerStore(path).Save(ledger);
            else
            {
                await using var output = await file.OpenWriteAsync();
                if (output.CanSeek) output.SetLength(0);
                LedgerStore.Write(output, ledger);
            }
            Feedback(L("Резервная копия сохранена.", "Backup saved."));
        }
        catch (Exception exception) when (IsFileError(exception))
        {
            Feedback(L("Не удалось сохранить копию.", "Couldn't save the backup."), error: true);
        }
    }

    private async Task ImportBackupAsync()
    {
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = L("Открыть резервную копию", "Open backup"),
                FileTypeFilter = [JsonFile]
            });
            using var file = files.FirstOrDefault();
            if (file is null) return;
            await using var input = await file.OpenReadAsync();
            using var data = new MemoryStream(await ReadFileAsync(input, LedgerStore.MaximumBackupBytes));
            var replacement = LedgerStore.Read(data);
            bool confirmed = await ConfirmAsync(L("Загрузить резервную копию?", "Load this backup?"),
                L($"Операций в копии: {replacement.Transactions.Length}. Она заменит текущие операции, бюджеты и настройки.",
                    $"The backup contains {replacement.Transactions.Length} transactions. It will replace your current transactions, budgets and preferences."),
                L("Восстановить", "Restore"));
            if (confirmed && Commit(replacement, restore: true))
            {
                ClearImportPreview();
                transactionPage = 0;
                Feedback(L("Данные восстановлены.", "Data restored."));
            }
        }
        catch (Exception exception) when (IsFileError(exception))
        {
            Feedback(L("Не удалось открыть копию. Проверьте, что это корректный JSON-файл приложения.",
                "Couldn't open the backup. Choose a valid JSON backup from this app."), error: true);
        }
    }

    private static async Task<byte[]> ReadFileAsync(Stream input, int limit)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[8192];
        int bytes;
        while ((bytes = await input.ReadAsync(chunk)) > 0)
        {
            if (buffer.Length + bytes > limit) throw new InvalidDataException("File is too large.");
            await buffer.WriteAsync(chunk.AsMemory(0, bytes));
        }
        return buffer.ToArray();
    }
}
