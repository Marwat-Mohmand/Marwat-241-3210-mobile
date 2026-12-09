// Import tools for building text and converting it between bytes and characters.
using System.Text;
// Import Avalonia’s base application, properties, and layout types.
using Avalonia;
// Import UI controls such as windows, buttons, and text inputs.
using Avalonia.Controls;
// Import alignment values used to place controls inside a layout.
using Avalonia.Layout;
// Import drawing, color, and typography types for the UI.
using Avalonia.Media;
// Import native file pickers and storage locations such as Downloads.
using Avalonia.Platform.Storage;
// Import the finance models and services for transactions, accounts, and files.
using StudentFinance.Core;

// Put this file’s types in the StudentFinance.Desktop namespace.
namespace StudentFinance.Desktop;

// Add file import, export, settings, and backup actions to the finance window.
internal sealed partial class MainWindow
{
    // Keep the student’s selection and category changes separate from the imported preview row.
    private sealed class ReviewRow(ImportRow row)
    {
        // Start `Row` with `row`.
        public ImportRow Row { get; } = row;
        // Start `Category` with `row.Transaction?.Category`, falling back to `Category.Other` if it is null.
        public Category Category { get; set; } = row.Transaction?.Category ?? Category.Other;
        // Start `Selected` with `row.Transaction is not null && !row.IsDuplicate`.
        public bool Selected { get; set; } = row.Transaction is not null && !row.IsDuplicate;
    }

    // Keep an empty collection in `preview` for this class to reuse.
    private ReviewRow[] preview = [];
    // Keep track of statement name between method calls.
    private string? statementName;
    // Keep track of statement path between method calls.
    private string? statementPath;
    // Remember the last statement folder so the next file picker opens nearby.
    private string? lastStatementFolder;
    // Keep track of import page between method calls.
    private int importPage;

    // Build the file chooser and show the categorized transaction preview.
    private Control ImportPage()
    {
        // Keep the result of calling `Stack` with `9`, `Heading(L("Выписка в CSV", "CSV statement"))`,
        // `Text(L("Откройте выписку CSV из папки, куда вы её сохранили. Файл содержит …` and the remaining inputs in
        // `source`.
        var source = Stack(9,
            // Call `Heading` with `L("Выписка в CSV", "CSV statement")`.
            Heading(L("Выписка в CSV", "CSV statement")),
            // Call `Text` with `L("Откройте выписку CSV из папки, куда вы её сохранили. Файл содержит дату,…`, `"muted"`.
            Text(L("Откройте выписку CSV из папки, куда вы её сохранили. Файл содержит дату, сумму и описание операций.",
                // Supply this text to the surrounding call or data entry.
                "Open a CSV statement from the folder where you saved it. A CSV is a table with dates, amounts and descriptions."), style: "muted"),
            // Call `Inline` with `AsyncButton(L("Выбрать CSV", "Choose CSV"), OpenStatementAsync, "primary")`,
            // `Button(L("Загрузить пример", "Load sample"), () => ShowPreview(SampleCsv(),…`,
            // `Button(L("Экспорт моих операций", "Export my transactions"), () => Navigate…`.
            Inline(AsyncButton(L("Выбрать CSV", "Choose CSV"), OpenStatementAsync, "primary"),
                // Call `Button` with `L("Загрузить пример", "Load sample")`, a callback.
                Button(L("Загрузить пример", "Load sample"), () =>
                    // Call `ShowPreview` with `SampleCsv()`,
                    // `L("Учебный пример · вымышленные операции", "Sample statement · fictional tr…`.
                    ShowPreview(SampleCsv(), L("Учебный пример · вымышленные операции", "Sample statement · fictional transactions"))),
                // Call `Button` with `L("Экспорт моих операций", "Export my transactions")`, a callback.
                Button(L("Экспорт моих операций", "Export my transactions"), () => Navigate(Page.Transactions))));
        // Keep the result of calling `Stack` with `15`, `Card(source)` in `content`.
        var content = Stack(15, Card(source));
        // If `statementName` is null, return `content`.
        if (statementName is null) return content;

        // Keep the result of calling `Stack` with `10`, `Heading(statementName)` in `options`.
        var options = Stack(10, Heading(statementName));
        // Run this branch if `statementPath` is not null.
        if (statementPath is not null)
            // Add a new `SelectableTextBlock` to `options.Children`.
            options.Children.Add(new SelectableTextBlock { Text = statementPath, TextWrapping = TextWrapping.Wrap, FontSize = 12 });
        // Keep the result of calling `ToArray` in `ready`.
        var ready = preview.Where(row => row.Row.Transaction is not null && !row.Row.IsDuplicate).ToArray();
        // Keep the result of calling `Count` with a callback in `duplicates`.
        int duplicates = preview.Count(row => row.Row.IsDuplicate);
        // Keep the result of calling `Count` with a callback in `invalid`.
        int invalid = preview.Count(row => row.Row.Issue.HasValue);
        // Add the result of calling `Text` with
        // `L($"Готово к импорту: {ready.Length} · Дубликаты: {duplicates} · Ошибки: {i…`, `13`, `"muted"` to
        // `options.Children`.
        options.Children.Add(Text(L($"Готово к импорту: {ready.Length}  ·  Дубликаты: {duplicates}  ·  Ошибки: {invalid}",
            // Supply formatted text using `ready.Length`, `duplicates`, `invalid` as part of the surrounding call or data.
            $"Ready: {ready.Length}  ·  Duplicates: {duplicates}  ·  Errors: {invalid}"), 13, style: "muted"));
        // Run this branch if `preview.Length` equals `0`.
        if (preview.Length == 0) options.Children.Add(Text(L("В файле нет операций.", "The file has no transactions."), style: "muted"));
        // Keep a new `Button` in `confirm`.
        var confirm = new Button();
        // Add `"primary"` to `confirm.Classes`.
        confirm.Classes.Add("primary");
        // Define `UpdateConfirm` for use inside this method.
        void UpdateConfirm()
        {
            // Keep the result of calling `Count` with a callback in `count`.
            int count = ready.Count(row => row.Selected);
            // Set `confirm.Content` to the result of calling `L` with `$"Импортировать ({count})"`, `$"Import ({count})"`.
            confirm.Content = L($"Импортировать ({count})", $"Import ({count})");
            // Set `confirm.IsEnabled` to `count > 0`.
            confirm.IsEnabled = count > 0;
        }
        // Register a callback for `confirm.Click` that runs when the event is raised.
        confirm.Click += (_, _) => ImportSelected();
        // Call `UpdateConfirm`.
        UpdateConfirm();
        // Run this branch if `ready.Length` is greater than `0`.
        if (ready.Length > 0)
        {
            // Add the result of calling `Inline` with `confirm`,
            // `Button(L("Выбрать все", "Select all"), () => SelectRows(true))`,
            // `Button(L("Снять выбор", "Clear selection"), () => SelectRows(false))` to `options.Children`.
            options.Children.Add(Inline(confirm, Button(L("Выбрать все", "Select all"), () => SelectRows(true)),
                // Call `Button` with `L("Снять выбор", "Clear selection")`, a callback.
                Button(L("Снять выбор", "Clear selection"), () => SelectRows(false))));
        }
        // Add the result of calling `Card` with `options` to `content.Children`.
        content.Children.Add(Card(options));

        // Keep the result of calling `Max` with `1`, `(preview.Length + PageSize - 1) / PageSize` in `pages`.
        int pages = Math.Max(1, (preview.Length + PageSize - 1) / PageSize);
        // Use `item` for each item in the result of calling `Take` with `PageSize`.
        foreach (var item in preview.Skip(importPage * PageSize).Take(PageSize))
            // Add the result of calling `ImportLine` with `item`, `UpdateConfirm` to `content.Children`.
            content.Children.Add(ImportLine(item, UpdateConfirm));
        // Run this branch if `pages` is greater than `1`.
        if (pages > 1)
            // Add the result of calling `Pagination` with `importPage`, `pages`, a callback to `content.Children`.
            content.Children.Add(Pagination(importPage, pages, index => { importPage = index; Render(); }));
        // Return `content`.
        return content;
    }

    // Change the selection of valid, nonduplicate import rows.
    private void SelectRows(bool selected)
    {
        // Use `item` for each item in the result of calling `Where` with a callback.
        foreach (var item in preview.Where(item => item.Row.Transaction is not null && !item.Row.IsDuplicate))
            // Set `item.Selected` to `selected`.
            item.Selected = selected;
        // Rebuild the visible page using the current app state.
        Render();
    }

    // Show one preview row with its issue, duplicate notice, or editable category.
    private Control ImportLine(ReviewRow item, Action updateConfirm)
    {
        // If `item.Row.Transaction` matches `not { } transaction`, return the result of calling `Tinted` with
        // `Text(L($"Строка {item.Row.Line} · {IssueText(item.Row.Issue)}", $"Row {item…`.
        if (item.Row.Transaction is not { } transaction)
            // Return the result of calling `Tinted` with
            // `Text(L($"Строка {item.Row.Line} · {IssueText(item.Row.Issue)}", $"Row {item…`.
            return Tinted(Text(L($"Строка {item.Row.Line} · {IssueText(item.Row.Issue)}",
                // Supply formatted text using `item.Row.Line`, `IssueText(item.Row.Issue)` as part of the surrounding call
                // or data.
                $"Row {item.Row.Line} · {IssueText(item.Row.Issue)}"), style: "warning"));

        // Keep a new `Grid` in `grid`.
        var grid = new Grid { ColumnDefinitions = new("Auto,*,Auto"), ColumnSpacing = 10 };
        // Keep a new `CheckBox` in `include`.
        var include = new CheckBox { IsChecked = item.Selected, IsEnabled = !item.Row.IsDuplicate };
        // Give the control an accessible name for screen readers.
        Avalonia.Automation.AutomationProperties.SetName(include,
            // Call `L` with `$"Импортировать строку {item.Row.Line}"`, `$"Import row {item.Row.Line}"`.
            L($"Импортировать строку {item.Row.Line}", $"Import row {item.Row.Line}"));
        // Register a callback for `include.IsCheckedChanged` that runs when the event is raised.
        include.IsCheckedChanged += (_, _) => { item.Selected = include.IsChecked == true; updateConfirm(); };
        // Place `include` in `grid`.
        Place(grid, include);
        // Keep `"+"` or `"−"` based on the condition in `signed`.
        var signed = transaction.Direction == Direction.Income ? "+" : "−";
        // Place the result of calling `Stack` with `3`, `Text(transaction.Description, 14, FontWeight.SemiBold)`,
        // `Text($"{transaction.Date.ToString("d MMM yyyy", Culture)} · {signed}{Money(…` in `grid`.
        Place(grid, Stack(3, Text(transaction.Description, 14, FontWeight.SemiBold),
            // Call `Text` with `$"{transaction.Date.ToString("d MMM yyyy", Culture)} · {signed}{Money(trans…`, `12`,
            // `"muted"`.
            Text($"{transaction.Date.ToString("d MMM yyyy", Culture)}  ·  {signed}{Money(transaction.Amount)}", 12, style: "muted")), 1);
        // Run this branch if `item.Row.IsDuplicate` is true.
        if (item.Row.IsDuplicate)
            // Place the result of calling `Text` with `L("Дубликат", "Duplicate")`, `13`, `"muted"` in `grid`.
            Place(grid, Text(L("Дубликат", "Duplicate"), 13, style: "muted"), 2);
        // Run this branch when the earlier condition is false.
        else
        {
            // Keep the result of calling `ToArray` in `categories`.
            var categories = Ledger.CategoriesFor(transaction.Direction).ToArray();
            // Keep the result of calling `Choices` with `categories.Select(Label)`,
            // `Array.IndexOf(categories, item.Category)` in `category`.
            var category = Choices(categories.Select(Label), Array.IndexOf(categories, item.Category));
            // Give the control an accessible name for screen readers.
            Avalonia.Automation.AutomationProperties.SetName(category, L("Категория", "Category"));
            // Set `category.MinWidth` to `128`.
            category.MinWidth = 128;
            // Register a callback for `category.SelectionChanged` that runs when the event is raised.
            category.SelectionChanged += (_, _) =>
            {
                // Run this branch if `category.SelectedIndex` is at least `0`.
                if (category.SelectedIndex >= 0) item.Category = categories[category.SelectedIndex];
            };
            // Place `category` in `grid`.
            Place(grid, category, 2);
        }
        // Return the result of calling `Tinted` with `grid`.
        return Tinted(grid);
    }

    // Use the value chosen for `issue`.
    private string IssueText(ImportIssue? issue) => issue switch
    {
        // For `ImportIssue.InvalidDate`, use the result of calling `L` with `"Некорректная дата"`, `"Invalid date"`.
        ImportIssue.InvalidDate => L("Некорректная дата", "Invalid date"),
        // For `ImportIssue.InvalidAmount`, use the result of calling `L` with `"Некорректная сумма"`, `"Invalid amount"`.
        ImportIssue.InvalidAmount => L("Некорректная сумма", "Invalid amount"),
        // For `ImportIssue.InvalidDirection`, use the result of calling `L` with `"Некорректный тип операции"`,
        // `"Invalid transaction type"`.
        ImportIssue.InvalidDirection => L("Некорректный тип операции", "Invalid transaction type"),
        // For `ImportIssue.UnsupportedCurrency`, use the result of calling `L` with `"Поддерживаются только рубли"`,
        // `"Only rubles are supported"`.
        ImportIssue.UnsupportedCurrency => L("Поддерживаются только рубли", "Only rubles are supported"),
        // For the remaining cases, use the result of calling `L` with `"Отсутствует поле или нарушен формат строки"`,
        // `"Missing field or malformed row"`.
        _ => L("Отсутствует поле или нарушен формат строки", "Missing field or malformed row")
    };

    // Parse the supplied CSV and show its rows before committing them.
    private void ShowPreview(string csv, string name, string? path = null)
    {
        // Set `preview` to the result of calling `ToArray`.
        preview = StatementImport.Preview(csv, ledger.Transactions).Select(row => new ReviewRow(row)).ToArray();
        // Set `statementName` to `name`.
        statementName = name;
        // Set `statementPath` to `path`.
        statementPath = path;
        // Set `importPage` to `0`.
        importPage = 0;
        // Set `notice` to null.
        notice = null;
        // Rebuild the visible page using the current app state.
        Render();
    }

    // Clear the rows and filename from the statement review screen.
    private void ClearImportPreview()
    {
        // Set `preview` to an empty collection.
        preview = [];
        // Set `statementName` to null.
        statementName = null;
        // Set `statementPath` to null.
        statementPath = null;
    }

    // Use the system file picker to read a statement into the preview.
    private async Task OpenStatementAsync()
    {
        // Open and read the chosen file where errors can become a message in the UI.
        try
        {
            // Use `recent` for the result after awaiting calling `TryGetFolderFromPathAsync` with `folder` or null based on
            // the condition and dispose of it when the scope ends.
            using var recent = lastStatementFolder is { } folder
                // Use the result after awaiting calling `TryGetFolderFromPathAsync` with `folder` when the condition is
                // true.
                ? await StorageProvider.TryGetFolderFromPathAsync(folder)
                // Use null when the condition is false.
                : null;
            // Ask the system for Downloads and release the folder handle when this method ends.
            using var downloads = recent is null ? await StorageProvider.TryGetWellKnownFolderAsync(WellKnownFolder.Downloads) : null;
            // Keep the result after awaiting calling `OpenFilePickerAsync` with
            // `new FilePickerOpenOptions { Title = L("Выберите выписку CSV", "Choose a CSV…` in `files`.
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                // Set `Title` to the result of calling `L` with `"Выберите выписку CSV"`, `"Choose a CSV statement"`.
                Title = L("Выберите выписку CSV", "Choose a CSV statement"),
                // Set `SuggestedStartLocation` to `recent`, falling back to `downloads` if it is null.
                SuggestedStartLocation = recent ?? downloads,
                // Set `FileTypeFilter` to `[new FilePickerFileType("CSV") { Patterns = ["*.csv", "*.tsv"] }]`.
                FileTypeFilter = [new FilePickerFileType("CSV") { Patterns = ["*.csv", "*.tsv"] }],
            });
            // Use `file` for the result of calling `FirstOrDefault` and dispose of it when the scope ends.
            using var file = files.FirstOrDefault();
            // Stop here if `file` is null.
            if (file is null) return;
            // Use `input` for the result after awaiting calling `OpenReadAsync` and dispose of it when the scope ends.
            await using var input = await file.OpenReadAsync();
            // Keep the result after awaiting calling `ReadFileAsync` with `input`, `StatementImport.MaximumBytes` in `data`.
            var data = await ReadFileAsync(input, StatementImport.MaximumBytes);
            // Keep the result of calling `TryGetLocalPath` in `path`.
            string? path = file.TryGetLocalPath();
            // Call `ShowPreview` with `StatementImport.Decode(data)`, `file.Name`, `path ?? file.Path.ToString()`.
            ShowPreview(StatementImport.Decode(data), file.Name, path ?? file.Path.ToString());
            // Run this branch if `path` is not null.
            if (path is not null) lastStatementFolder = Path.GetDirectoryName(path);
        }
        // Handle InvalidDataException.
        catch (InvalidDataException)
        {
            // Show the result of calling `L` with
            // `"Нужен CSV с полями даты, суммы и описания. Максимум 4 МБ и 2 000 строк."`,
            // `"Use a CSV with date, amount and description columns. The limit is 4 MB and…` as feedback in the window.
            Feedback(L("Нужен CSV с полями даты, суммы и описания. Максимум 4 МБ и 2 000 строк.",
                // Supply this text to the surrounding call or data entry.
                "Use a CSV with date, amount and description columns. The limit is 4 MB and 2,000 rows."), error: true);
        }
        // Handle Exception when `IsFileError` returns true.
        catch (Exception exception) when (IsFileError(exception))
        {
            // Show the result of calling `L` with `"Не удалось открыть выписку."`, `"Couldn't open the statement."` as
            // feedback in the window.
            Feedback(L("Не удалось открыть выписку.", "Couldn't open the statement."), error: true);
        }
    }

    // Build a fictional statement that students can use to try the importer.
    private static string SampleCsv()
    {
        // Keep a new `StringBuilder` using `"date;amount;description\n"` in `csv`.
        var csv = new StringBuilder("date;amount;description\n");
        // Keep `new (int MonthsAgo, int Day, int Amount, string Description)[] { (2, 1, 150…` in `sample`.
        var sample = new (int MonthsAgo, int Day, int Amount, string Description)[]
        {
            // Group `2`, `1`, `15000` together.
            (2, 1, 15000, "Стипендия"), (2, 3, -5200, "Общежитие"),
            // Group `2`, `7`, `-2100` together.
            (2, 7, -2100, "Продукты"), (1, 1, 16500, "Стипендия"),
            // Group `1`, `3`, `-5200` together.
            (1, 3, -5200, "Общежитие"), (1, 15, -2300, "Учебник"),
            // Group `0`, `1`, `18000` together.
            (0, 1, 18000, "Стипендия"), (0, 2, -5900, "Общежитие"),
            // Group `0`, `3`, `-1850` together.
            (0, 3, -1850, "ВкусВилл"), (0, 4, -750, "Метро"),
            // Group `0`, `5`, `-940` together.
            (0, 5, -940, "Учебник")
        };
        // Keep the built-in fixture stable across language switches so re-import detects it.
        var current = Ledger.MonthOf(DateOnly.FromDateTime(DateTime.Today));
        // Use `entry` for each item in `sample`.
        foreach (var entry in sample)
        {
            // Keep the result of calling `AddDays` with `entry.Day - 1` in `day`.
            var day = current.AddMonths(-entry.MonthsAgo).AddDays(entry.Day - 1);
            // Call `Append` with `FormattableString.Invariant($"{day:yyyy-MM-dd};{entry.Amount};{entry.Descri…`.
            csv.Append(FormattableString.Invariant($"{day:yyyy-MM-dd};{entry.Amount};{entry.Description}\n"));
        }
        // Return the result of calling `ToString`.
        return csv.ToString();
    }

    // Save only selected and eligible transactions to the ledger.
    private void ImportSelected()
    {
        // Collect the checked rows that have valid transactions and have not already been imported.
        var selected = preview.Where(item => item.Selected && !item.Row.IsDuplicate && item.Row.Transaction is not null)
            // On that result, transform each item using `item.Row.Transaction! with { Category = item.Category }`.
            .Select(item => item.Row.Transaction! with { Category = item.Category }).ToArray();
        // Stop here if `selected.Length` equals `0`.
        if (selected.Length == 0) return;
        // Run this branch if `ledger.Transactions.Length` plus `selected.Length` is greater than
        // `Ledger.MaximumTransactions`.
        if (ledger.Transactions.Length + selected.Length > Ledger.MaximumTransactions)
        {
            // Show the result of calling `L` with `"Выбрано слишком много операций. Можно хранить до 25 000 записей."`,
            // `"Too many transactions selected. The ledger can hold up to 25,000 entries."` as feedback in the window.
            Feedback(L("Выбрано слишком много операций. Можно хранить до 25 000 записей.",
                // Supply this text to the surrounding call or data entry.
                "Too many transactions selected. The ledger can hold up to 25,000 entries."), error: true);
            // Leave this method because `ledger.Transactions.Length` plus `selected.Length` is greater than
            // `Ledger.MaximumTransactions`.
            return;
        }
        // Run this branch if `Commit` returns true.
        if (Commit(ledger with { Transactions = [.. ledger.Transactions, .. selected] }))
        {
            // Call `ClearImportPreview`.
            ClearImportPreview();
            // Set `month` to the result of calling `MonthOf` with `selected.Max(transaction => transaction.Date)`.
            month = Ledger.MonthOf(selected.Max(transaction => transaction.Date));
            // Set `page` to `Page.Overview`.
            page = Page.Overview;
            // Show the result of calling `L` with `$"Добавлено операций: {selected.Length}."`,
            // `$"Imported transactions: {selected.Length}."` as feedback in the window.
            Feedback(L($"Добавлено операций: {selected.Length}.", $"Imported transactions: {selected.Length}."));
        }
    }

    // Let the user save the selected month’s transactions as CSV or Excel.
    private async Task ExportMonthAsync(Transaction[] transactions, bool excel)
    {
        // Keep `"xlsx"` or `"csv"` based on the condition in `extension`.
        string extension = excel ? "xlsx" : "csv";
        // Keep `"Excel"` or `"CSV"` based on the condition in `format`.
        string format = excel ? "Excel" : "CSV";
        // Keep the result of calling `Invariant` with `$"student-finance-{month:yyyy-MM}.{extension}"` in `fileName`.
        string fileName = FormattableString.Invariant($"student-finance-{month:yyyy-MM}.{extension}");
        // Keep `ledger.Settings.Language` in `language`.
        var language = ledger.Settings.Language;
        // Try to write the file and let the handlers report any failure.
        try
        {
            // Ask the system for Downloads and release the folder handle when this method ends.
            using var downloads = await StorageProvider.TryGetWellKnownFolderAsync(WellKnownFolder.Downloads);
            // Use `file` for the result after awaiting calling `SaveFilePickerAsync` with
            // `new FilePickerSaveOptions { Title = L($"Сохранить {format}", $"Save {format…` and dispose of it when the
            // scope ends.
            using var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                // Set `Title` to the result of calling `L` with `$"Сохранить {format}"`, `$"Save {format}"`.
                Title = L($"Сохранить {format}", $"Save {format}"),
                // Set `SuggestedStartLocation` to `downloads`.
                SuggestedStartLocation = downloads,
                // Set `SuggestedFileName` to `fileName`.
                SuggestedFileName = fileName,
                // Set `DefaultExtension` to `extension`.
                DefaultExtension = extension,
                // Set `FileTypeChoices` to `[new FilePickerFileType(format) { Patterns = [$"*.{extension}"] }]`.
                FileTypeChoices = [new FilePickerFileType(format) { Patterns = [$"*.{extension}"] }]
            });
            // Stop here if `file` is null.
            if (file is null) return;
            // Keep the result of calling `TryGetLocalPath` in `path`.
            string? path = file.TryGetLocalPath();
            // Run this branch if `path` is not null.
            if (path is not null)
            {
                // Run this branch if `excel` is true.
                if (excel)
                    // Call `Save` with `path`, `transactions`, `language`.
                    StatementWorkbook.Save(path, transactions, language);
                // Run this branch when the earlier condition is false.
                else
                    // Call `Save` with `path`, `StatementCsv.Create(transactions)`.
                    StatementCsv.Save(path, StatementCsv.Create(transactions));
                // Set `lastStatementFolder` to the result of calling `GetDirectoryName` with `path`.
                lastStatementFolder = Path.GetDirectoryName(path);
            }
            // Otherwise, test whether `excel` is true.
            else if (excel)
            {
                // Use `buffer` for a new `MemoryStream` and dispose of it when the scope ends.
                using var buffer = new MemoryStream();
                // Write `buffer` through `StatementWorkbook`.
                StatementWorkbook.Write(buffer, transactions, language);
                // Set `buffer.Position` to `0`.
                buffer.Position = 0;
                // Use `output` for the result after awaiting calling `OpenWriteAsync` and dispose of it when the scope ends.
                await using var output = await file.OpenWriteAsync();
                // Run this branch if `output.CanSeek` is true.
                if (output.CanSeek) output.SetLength(0);
                // Wait for calling `CopyToAsync` with `output` to finish.
                await buffer.CopyToAsync(output);
            }
            // Run this branch when the earlier condition is false.
            else
            {
                // Use `output` for the result after awaiting calling `OpenWriteAsync` and dispose of it when the scope ends.
                await using var output = await file.OpenWriteAsync();
                // Run this branch if `output.CanSeek` is true.
                if (output.CanSeek) output.SetLength(0);
                // Write `output` through `StatementCsv`.
                StatementCsv.Write(output, StatementCsv.Create(transactions));
            }
            // Show the result of calling `L` with `"Файл Excel сохранён"`, `"Excel file saved"` or the result of calling `L`
            // with `"CSV сохранён"`, `"CSV saved"` based on the condition as feedback in the window.
            Feedback(excel ? L("Файл Excel сохранён", "Excel file saved") : L("CSV сохранён", "CSV saved"));
        }
        // Handle Exception when `IsFileError` returns true.
        catch (Exception exception) when (IsFileError(exception))
        {
            // Show the result of calling `L` with `$"Не удалось сохранить {format}. Проверьте доступ к выбранной папке."`,
            // `$"Couldn't save the {format} file. Check access to the selected folder."` as feedback in the window.
            Feedback(L($"Не удалось сохранить {format}. Проверьте доступ к выбранной папке.",
                // Supply formatted text using `format` as part of the surrounding call or data.
                $"Couldn't save the {format} file. Check access to the selected folder."), error: true);
        }
    }

    // Build the appearance, language, and backup controls.
    private Control SettingsPage()
    {
        // Keep the result of calling `Choices` with `["Русский", "English"]`, `(int)ledger.Settings.Language` in
        // `languages`.
        var languages = Choices(["Русский", "English"], (int)ledger.Settings.Language);
        // Keep the result of calling `Choices` with `[L("Светлая", "Light"), L("Тёмная", "Dark")]`,
        // `(int)ledger.Settings.Appearance` in `appearances`.
        var appearances = Choices([L("Светлая", "Light"), L("Тёмная", "Dark")], (int)ledger.Settings.Appearance);
        // Keep the result of calling `Stack` with `12`, `Heading(L("Интерфейс", "Appearance"))`,
        // `Field(L("Язык", "Language"), languages)` and the remaining inputs in `preferences`.
        var preferences = Stack(12, Heading(L("Интерфейс", "Appearance")),
            // Call `Field` with `L("Язык", "Language")`, `languages`.
            Field(L("Язык", "Language"), languages),
            // Call `Field` with `L("Тема", "Theme")`, `appearances`.
            Field(L("Тема", "Theme"), appearances),
            // Call `Inline` with `Button(L("Применить", "Apply"), () => { var settings = new Preferences((Lan…`.
            Inline(Button(L("Применить", "Apply"), () =>
            {
                // Keep a new `Preferences` in `settings`.
                var settings = new Preferences((Language)languages.SelectedIndex, (Appearance)appearances.SelectedIndex);
                // Run this branch if `Commit` returns true.
                if (Commit(ledger with { Settings = settings }))
                    // Show the result of calling `L` with `"Настройки сохранены."`, `"Settings saved."` as feedback in the
                    // window.
                    Feedback(L("Настройки сохранены.", "Settings saved."));
            }, "primary")));
        // Set `preferences.MaxWidth` to `350`.
        preferences.MaxWidth = 350;
        // Set `preferences.HorizontalAlignment` to `HorizontalAlignment.Left`.
        preferences.HorizontalAlignment = HorizontalAlignment.Left;
        // Keep the result of calling `Stack` with `12`, `Heading(L("Данные", "Data"))`,
        // `Text(L("Операции, бюджет и настройки сохраняются на этом устройстве. Резерв…` and the remaining inputs in
        // `backups`.
        var backups = Stack(12, Heading(L("Данные", "Data")),
            // Call `Text` with `L("Операции, бюджет и настройки сохраняются на этом устройстве. Резервную к…`, `"muted"`.
            Text(L("Операции, бюджет и настройки сохраняются на этом устройстве. Резервную копию JSON можно перенести на другой компьютер.",
                // Supply this text to the surrounding call or data entry.
                "Transactions, budgets and preferences are saved on this device. A JSON backup can be moved to another computer."), style: "muted"),
            // Call `Inline` with `AsyncButton(L("Сохранить копию", "Save backup"), ExportBackupAsync)`,
            // `AsyncButton(L("Загрузить копию", "Load backup"), ImportBackupAsync)`.
            Inline(AsyncButton(L("Сохранить копию", "Save backup"), ExportBackupAsync),
                // Call `AsyncButton` with `L("Загрузить копию", "Load backup")`, `ImportBackupAsync`.
                AsyncButton(L("Загрузить копию", "Load backup"), ImportBackupAsync)));
        // Return the result of calling `Stack` with `15`, `Card(preferences)`, `Card(backups)`.
        return Stack(15, Card(preferences), Card(backups));
    }

    // Expose a new value of the expected type using `"JSON"` through `JsonFile`.
    private static FilePickerFileType JsonFile => new("JSON") { Patterns = ["*.json"] };

    // Write a JSON backup to the location chosen by the user.
    private async Task ExportBackupAsync()
    {
        // Run this branch if `requiresRestore` is true.
        if (requiresRestore)
        {
            // Show the result of calling `L` with `"Сначала восстановите данные из резервной копии."`,
            // `"Restore your data from a backup first."` as feedback in the window.
            Feedback(L("Сначала восстановите данные из резервной копии.", "Restore your data from a backup first."), error: true);
            // Leave this method because `requiresRestore` is true.
            return;
        }
        // Try to write the file and let the handlers report any failure.
        try
        {
            // Use `file` for the result after awaiting calling `SaveFilePickerAsync` with
            // `new FilePickerSaveOptions { Title = L("Сохранить резервную копию", "Save ba…` and dispose of it when the
            // scope ends.
            using var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                // Set `Title` to the result of calling `L` with `"Сохранить резервную копию"`, `"Save backup"`.
                Title = L("Сохранить резервную копию", "Save backup"),
                // Set `SuggestedFileName` to `"student-finance-backup.json"`.
                SuggestedFileName = "student-finance-backup.json",
                // Set `DefaultExtension` to `"json"`.
                DefaultExtension = "json",
                // Set `FileTypeChoices` to `[JsonFile]`.
                FileTypeChoices = [JsonFile]
            });
            // Stop here if `file` is null.
            if (file is null) return;
            // Run this branch if the result of calling `TryGetLocalPath` matches `{ } path`.
            if (file.TryGetLocalPath() is { } path)
                // Call `Save` with `ledger`.
                new LedgerStore(path).Save(ledger);
            // Run this branch when the earlier condition is false.
            else
            {
                // Use `output` for the result after awaiting calling `OpenWriteAsync` and dispose of it when the scope ends.
                await using var output = await file.OpenWriteAsync();
                // Run this branch if `output.CanSeek` is true.
                if (output.CanSeek) output.SetLength(0);
                // Write `output` through `LedgerStore`.
                LedgerStore.Write(output, ledger);
            }
            // Show the result of calling `L` with `"Резервная копия сохранена."`, `"Backup saved."` as feedback in the
            // window.
            Feedback(L("Резервная копия сохранена.", "Backup saved."));
        }
        // Handle Exception when `IsFileError` returns true.
        catch (Exception exception) when (IsFileError(exception))
        {
            // Show the result of calling `L` with `"Не удалось сохранить копию."`, `"Couldn't save the backup."` as feedback
            // in the window.
            Feedback(L("Не удалось сохранить копию.", "Couldn't save the backup."), error: true);
        }
    }

    // Validate the chosen backup and ask before replacing the account’s data.
    private async Task ImportBackupAsync()
    {
        // Open and read the chosen file where errors can become a message in the UI.
        try
        {
            // Keep the result after awaiting calling `OpenFilePickerAsync` with
            // `new FilePickerOpenOptions { Title = L("Открыть резервную копию", "Open back…` in `files`.
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                // Set `Title` to the result of calling `L` with `"Открыть резервную копию"`, `"Open backup"`.
                Title = L("Открыть резервную копию", "Open backup"),
                // Set `FileTypeFilter` to `[JsonFile]`.
                FileTypeFilter = [JsonFile]
            });
            // Use `file` for the result of calling `FirstOrDefault` and dispose of it when the scope ends.
            using var file = files.FirstOrDefault();
            // Stop here if `file` is null.
            if (file is null) return;
            // Use `input` for the result after awaiting calling `OpenReadAsync` and dispose of it when the scope ends.
            await using var input = await file.OpenReadAsync();
            // Use `data` for a new `MemoryStream` and dispose of it when the scope ends.
            using var data = new MemoryStream(await ReadFileAsync(input, LedgerStore.MaximumBackupBytes));
            // Keep the result of calling `Read` with `data` in `replacement`.
            var replacement = LedgerStore.Read(data);
            // Keep the result after awaiting calling `ConfirmAsync` with
            // `L("Загрузить резервную копию?", "Load this backup?")`,
            // `L($"Операций в копии: {replacement.Transactions.Length}. Она заменит текущи…`, `L("Восстановить", "Restore")`
            // in `confirmed`.
            bool confirmed = await ConfirmAsync(L("Загрузить резервную копию?", "Load this backup?"),
                // Call `L` with `$"Операций в копии: {replacement.Transactions.Length}. Она заменит текущие …`,
                // `$"The backup contains {replacement.Transactions.Length} transactions. It wi…`.
                L($"Операций в копии: {replacement.Transactions.Length}. Она заменит текущие операции, бюджеты и настройки.",
                    // Supply formatted text using `replacement.Transactions.Length` as part of the surrounding call or data.
                    $"The backup contains {replacement.Transactions.Length} transactions. It will replace your current transactions, budgets and preferences."),
                // Call `L` with `"Восстановить"`, `"Restore"`.
                L("Восстановить", "Restore"));
            // Run this branch if `confirmed` is true and `Commit` returns true.
            if (confirmed && Commit(replacement, restore: true))
            {
                // Call `ClearImportPreview`.
                ClearImportPreview();
                // Set `transactionPage` to `0`.
                transactionPage = 0;
                // Show the result of calling `L` with `"Данные восстановлены."`, `"Data restored."` as feedback in the
                // window.
                Feedback(L("Данные восстановлены.", "Data restored."));
            }
        }
        // Handle Exception when `IsFileError` returns true.
        catch (Exception exception) when (IsFileError(exception))
        {
            // Show the result of calling `L` with
            // `"Не удалось открыть копию. Проверьте, что это корректный JSON-файл приложен…`,
            // `"Couldn't open the backup. Choose a valid JSON backup from this app."` as feedback in the window.
            Feedback(L("Не удалось открыть копию. Проверьте, что это корректный JSON-файл приложения.",
                // Supply this text to the surrounding call or data entry.
                "Couldn't open the backup. Choose a valid JSON backup from this app."), error: true);
        }
    }

    // Read a file in chunks and enforce the size limit before holding it in memory.
    private static async Task<byte[]> ReadFileAsync(Stream input, int limit)
    {
        // Use `buffer` for a new `MemoryStream` and dispose of it when the scope ends.
        using var buffer = new MemoryStream();
        // Keep `new byte[8192]` in `chunk`.
        var chunk = new byte[8192];
        // Keep `bytes` available for the following steps.
        int bytes;
        // Keep looping while `bytes = await input.ReadAsync(chunk)` is greater than `0`.
        while ((bytes = await input.ReadAsync(chunk)) > 0)
        {
            // Reject the input if `buffer.Length` plus `bytes` is greater than `limit`.
            if (buffer.Length + bytes > limit) throw new InvalidDataException("File is too large.");
            // Wait for calling `WriteAsync` with `chunk.AsMemory(0, bytes)` to finish.
            await buffer.WriteAsync(chunk.AsMemory(0, bytes));
        }
        // Return the result of calling `ToArray`.
        return buffer.ToArray();
    }
}
