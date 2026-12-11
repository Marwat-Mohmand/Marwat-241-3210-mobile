// Import tools for parsing and formatting numbers and dates by culture.
using System.Globalization;
// Import cryptographic tools for hashing, password derivation, or secure random bytes.
using System.Security.Cryptography;
// Import tools for building text and converting it between bytes and characters.
using System.Text;
// Read Excel cells and handle invalid workbook files.
using System.Xml;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
// Import TextFieldParser for reading quoted cells and separators in CSV files.
using Microsoft.VisualBasic.FileIO;

// Put this file’s types in the StudentFinance.Core namespace.
namespace StudentFinance.Core;

// Define the named import issue choices including missing field, invalid date, invalid amount, invalid direction,
// unsupported currency.
public enum ImportIssue { MissingField, InvalidDate, InvalidAmount, InvalidDirection, UnsupportedCurrency }

// Keep the parsed transaction, original line number, and any issue or duplicate flag for the review screen.
public sealed record ImportRow(int Line, Transaction? Transaction, bool IsDuplicate = false, ImportIssue? Issue = null);

// Decode a statement, validate its transactions, and flag duplicates before import.
public static class StatementImport
{
    // Limit how much statement data the importer is willing to load.
    public const int MaximumBytes = 4 * 1024 * 1024;
    // Limit the number of rows that can be processed in one import preview.
    public const int MaximumRows = 2_000;

    // Accept these English and Russian names for the statement date column.
    private static readonly string[] Dates = ["date", "transaction date", "дата", "дата операции"];
    // Accept these names for the transaction amount column.
    private static readonly string[] Amounts = ["amount", "sum", "amount, ₽", "сумма", "сумма операции", "сумма, ₽"];
    // Accept these column names for the transaction description or merchant.
    private static readonly string[] Descriptions = ["description", "merchant", "details", "описание", "назначение", "назначение платежа", "операция"];
    // Recognize column names for the income or expense indicator.
    private static readonly string[] Directions = ["type", "direction", "тип", "тип операции"];
    // Accept either of these names for the currency column.
    private static readonly string[] Currencies = ["currency", "валюта"];
    // Recognize column names for the original transaction ID.
    private static readonly string[] References = ["id", "transaction id", "reference", "номер операции", "ид операции"];
    // Recognize an optional column with the user's transaction category.
    private static readonly string[] CategoryHeaders = ["category", "категория"];
    // Treat these values in the direction column as income.
    private static readonly string[] IncomeValues = ["income", "credit", "deposit", "доход", "приход", "зачисление", "пополнение", "+"];
    // Treat these values in the direction column as expenses.
    private static readonly string[] ExpenseValues = ["expense", "debit", "purchase", "расход", "списание", "покупка", "-"];

    // Map keywords in transaction descriptions to suggested categories.
    private static readonly (Direction Direction, Category Category, string[] Keywords)[] Rules =
    [
        // Match food entries using these keywords.
        (Direction.Expense, Category.Food, ["вкусвилл", "vkusvill", "пятёрочка", "пятерочка", "магнит", "продукты", "кафе", "столовая", "grocery", "groceries", "cafe", "food", "coffee"]),
        // Match transport entries using these keywords.
        (Direction.Expense, Category.Transport, ["метро", "транспорт", "такси", "проезд", "transport", "taxi", "bus", "metro"]),
        // Match education entries using these keywords.
        (Direction.Expense, Category.Education, ["книги", "учебник", "обучение", "образование", "курсы", "education", "book", "tuition", "course"]),
        // Match housing entries using these keywords.
        (Direction.Expense, Category.Housing, ["общежитие", "жильё", "аренда", "коммунальные", "rent", "housing", "utilities", "dorm"]),
        // Match leisure entries using these keywords.
        (Direction.Expense, Category.Leisure, ["кино", "развлечения", "музей", "cinema", "leisure", "museum"]),
        // Match health entries using these keywords.
        (Direction.Expense, Category.Health, ["аптека", "здоровье", "клиника", "pharmacy", "health", "clinic"]),
        // Match shopping entries using these keywords.
        (Direction.Expense, Category.Shopping, ["одежда", "покупки", "ozon", "wildberries", "shopping", "clothes"]),
        // Match salary entries using these keywords.
        (Direction.Income, Category.Salary, ["зарплата", "заработ", "salary", "payroll"]),
        // Match scholarship entries using these keywords.
        (Direction.Income, Category.Scholarship, ["стипендия", "стипенди", "scholarship", "grant"]),
        // Match gift entries using these keywords.
        (Direction.Income, Category.Gift, ["подарок", "gift"])
    ];

    // Turn the file's bytes into text using the encoding found or inferred for the statement.
    public static string Decode(byte[] data)
    {
        // Reject the input if `data.Length` is greater than `MaximumBytes`.
        if (data.Length > MaximumBytes)
            // Signal the problem by throwing a new `InvalidDataException` using `"Statement exceeds 4 MB."`.
            throw new InvalidDataException("Statement exceeds 4 MB.");
        // Check for the byte marker of a little-endian UTF-16 file.
        if (data.AsSpan().StartsWith(new byte[] { 0xFF, 0xFE }))
            // Skip the two-byte marker and decode the remainder as little-endian UTF-16.
            return Encoding.Unicode.GetString(data.AsSpan(2));
        // Check for the byte marker of a big-endian UTF-16 file.
        if (data.AsSpan().StartsWith(new byte[] { 0xFE, 0xFF }))
            // Skip the two-byte marker and decode the remainder as big-endian UTF-16.
            return Encoding.BigEndianUnicode.GetString(data.AsSpan(2));
        // Decode standard UTF-8 first and strip the optional byte-order marker from the resulting text.
        try { return new UTF8Encoding(false, true).GetString(data).TrimStart('\uFEFF'); }
        // Switch to a legacy encoding when the bytes are invalid UTF-8.
        catch (DecoderFallbackException)
        {
            // Enable legacy Windows code pages, which .NET does not load by default.
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            // Read the file as Windows-1251, an older encoding for Cyrillic text.
            return Encoding.GetEncoding(1251).GetString(data);
        }
    }

    // Read a CSV statement using its delimiter, then apply the shared preview rules.
    public static IReadOnlyList<ImportRow> Preview(string csv, IEnumerable<Transaction> existing)
    {
        // Try the supported delimiters until the required headers match.
        foreach (string delimiter in new[] { ";", ",", "\t" })
        {
            using var parser = new TextFieldParser(new StringReader(csv));
            parser.SetDelimiters(delimiter);
            if (parser.EndOfData) break;

            string[]? header;
            try { header = parser.ReadFields(); }
            catch (MalformedLineException) { continue; }
            if (header is not null && FindColumns(header) is { } columns)
                return PreviewRows(columns, CsvRows(parser), existing);
        }
        throw new InvalidDataException("Expected date, amount and description columns.");
    }

    // Read the first worksheet of an Excel file and preview its transactions.
    public static IReadOnlyList<ImportRow> PreviewWorkbook(Stream input, IEnumerable<Transaction> existing)
    {
        try
        {
            using var workbook = new XLWorkbook(input);
            var sheet = workbook.Worksheets.FirstOrDefault()
                ?? throw new InvalidDataException("The workbook has no worksheets.");
            // Use the first row as the header so reordered columns can still be imported.
            int lastColumn = sheet.Row(1).LastCellUsed()?.Address.ColumnNumber ?? 0;
            var header = Enumerable.Range(1, lastColumn).Select(column => ReadCell(sheet.Cell(1, column)));
            var columns = FindColumns(header)
                ?? throw new InvalidDataException("Expected date, amount and description columns.");
            var rows = sheet.RowsUsed().Where(row => row.RowNumber() > 1)
                .Select(row => (row.RowNumber(), (Func<int, string>)(column => ReadCell(row.Cell(column + 1)))));
            return PreviewRows(columns, rows, existing);
        }
        catch (Exception exception) when (exception is OpenXmlPackageException or XmlException
            or ArgumentException or FormatException or NotSupportedException)
        {
            throw new InvalidDataException("The Excel workbook could not be read.", exception);
        }
    }

    // Read typed Excel values without using the display format or evaluating formulas.
    private static string ReadCell(IXLCell cell)
    {
        var value = cell.CachedValue;
        return value.Type switch
        {
            XLDataType.DateTime => value.GetDateTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            XLDataType.Number => value.GetNumber().ToString("G15", CultureInfo.InvariantCulture),
            XLDataType.Text => value.GetText().Trim(),
            _ => ""
        };
    }

    // Keep the original file line for error messages, including malformed CSV rows.
    private static IEnumerable<(int Line, Func<int, string> Read)> CsvRows(TextFieldParser parser)
    {
        while (!parser.EndOfData)
        {
            int line = (int)parser.LineNumber;
            string[]? fields;
            try { fields = parser.ReadFields(); }
            catch (MalformedLineException) { fields = []; }
            if (fields is not null)
                yield return (line, column => column < fields.Length ? fields[column].Trim() : "");
        }
    }

    // Match English and Russian headings and keep optional columns where present.
    private static StatementColumns? FindColumns(IEnumerable<string> header)
    {
        var names = header.Select(value => Normalize(value).Replace('_', ' ')).ToArray();
        int date = Column(Dates), amount = Column(Amounts), description = Column(Descriptions);
        return date < 0 || amount < 0 || description < 0
            ? null
            : new StatementColumns(date, amount, description, Column(Directions), Column(Currencies),
                Column(References), Column(CategoryHeaders), Column(["escaped description"]));

        int Column(string[] aliases) => Array.FindIndex(names, name => aliases.Contains(name));
    }

    // Share validation, categorization, and duplicate detection across statement formats.
    private static IReadOnlyList<ImportRow> PreviewRows(StatementColumns columns,
        IEnumerable<(int Line, Func<int, string> Read)> records, IEnumerable<Transaction> existing)
    {
        var savedCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var transaction in existing)
        {
            string contentKey = Key(transaction, "");
            savedCounts[contentKey] = savedCounts.GetValueOrDefault(contentKey) + 1;
            // Retain the original import key when the transaction was edited after import.
            if (transaction.ImportKey is { } sourceKey && !StringComparer.OrdinalIgnoreCase.Equals(contentKey, sourceKey))
                savedCounts[sourceKey] = savedCounts.GetValueOrDefault(sourceKey) + 1;
        }

        var occurrences = new Dictionary<string, int>();
        var rows = new List<ImportRow>();
        foreach (var (line, readCell) in records)
        {
            if (rows.Count == MaximumRows)
                throw new InvalidDataException("Statement exceeds 2,000 rows.");

            string Read(int column) => column < 0 ? "" : readCell(column);
            string note = Read(columns.Description);
            // Restore descriptions protected by the earlier CSV exporter.
            if (Read(columns.EscapedDescription) == "1" && note.StartsWith('\'') && StatementCsv.StartsWithFormula(note[1..]))
                note = note[1..];
            var row = Parse(line, Read(columns.Date), Read(columns.Amount), note, Read(columns.Type),
                Read(columns.Currency), Read(columns.Category));

            if (row.Transaction is { } transaction)
            {
                string externalReference = Read(columns.Reference);
                string key = Key(transaction, externalReference);
                int count = occurrences.GetValueOrDefault(key) + 1;
                occurrences[key] = count;
                // Count repeated purchases and treat repeated references as duplicates.
                bool duplicate = count <= savedCounts.GetValueOrDefault(key) || (externalReference.Length > 0 && count > 1);
                row = row with { Transaction = transaction with { ImportKey = key }, IsDuplicate = duplicate };
            }
            rows.Add(row);
        }
        return rows;
    }

    // Keep the position of each recognized statement column.
    private sealed record StatementColumns(int Date, int Amount, int Description, int Type, int Currency,
        int Reference, int Category, int EscapedDescription);

    // Convert a statement row into a transaction or report why its fields are invalid.
    private static ImportRow Parse(int line, string rawDate, string rawAmount, string description, string rawType,
        // Accept `rawCurrency` as an input.
        string rawCurrency, string rawCategory)
    {
        // If `description.Length` equals `0` or `description.Length` is greater than `Transaction.MaximumDescriptionLength`,
        // return a new value of the expected type using `line`, `null`, `ImportIssue.MissingField`.
        if (description.Length == 0 || description.Length > Transaction.MaximumDescriptionLength)
            // Return a new value of the expected type using `line`, `null`, `ImportIssue.MissingField`.
            return new(line, null, Issue: ImportIssue.MissingField);
        // If `TryParseExact` returns false or `SupportsDate` returns false, return a new value of the expected type using
        // `line`, `null`, `ImportIssue.InvalidDate`.
        if (!DateOnly.TryParseExact(rawDate, ["yyyy-MM-dd", "d.M.yyyy", "dd.MM.yyyy"], CultureInfo.InvariantCulture,
                // Supply `DateTimeStyles.None` as part of the surrounding call or data.
                DateTimeStyles.None, out DateOnly date) || !Ledger.SupportsDate(date))
            // Return a new value of the expected type using `line`, `null`, `ImportIssue.InvalidDate`.
            return new(line, null, Issue: ImportIssue.InvalidDate);
        // If the result of calling `Normalize` with `rawCurrency` matches
        // `not ("" or "rub" or "rur" or "₽" or "руб" or "руб." or "643")`, return a new value of the expected type using
        // `line`, `null`, `ImportIssue.UnsupportedCurrency`.
        if (Normalize(rawCurrency) is not ("" or "rub" or "rur" or "₽" or "руб" or "руб." or "643"))
            // Return a new value of the expected type using `line`, `null`, `ImportIssue.UnsupportedCurrency`.
            return new(line, null, Issue: ImportIssue.UnsupportedCurrency);
        // If `TryReadAmount` returns false or `amount` is below `-Transaction.MaximumAmount` or `IsAmountValid` returns
        // false, return a new value of the expected type using `line`, `null`, `ImportIssue.InvalidAmount`.
        if (!TryReadAmount(rawAmount, out decimal amount) || amount < -Transaction.MaximumAmount
            // Also match when `IsAmountValid` returns false.
            || !Transaction.IsAmountValid(Math.Abs(amount)))
            // Return a new value of the expected type using `line`, `null`, `ImportIssue.InvalidAmount`.
            return new(line, null, Issue: ImportIssue.InvalidAmount);

        // Keep the result of calling `Normalize` with `rawType` in `type`.
        string type = Normalize(rawType);
        // Keep `direction` available for the following steps.
        Direction direction;
        // Infer income or expense from the sign when the statement omits its type column.
        if (type.Length == 0)
            // Set `direction` to `Direction.Expense` or `Direction.Income` based on the condition.
            direction = amount < 0 ? Direction.Expense : Direction.Income;
        // Otherwise, test whether `Contains` returns true.
        else if (ExpenseValues.Contains(type))
            // Set `direction` to `Direction.Expense`.
            direction = Direction.Expense;
        // Otherwise, test whether `Contains` returns true and `amount` is greater than `0`.
        else if (IncomeValues.Contains(type) && amount > 0)
            // Set `direction` to `Direction.Income`.
            direction = Direction.Income;
        // Run this branch when the earlier condition is false.
        else
            // Return a new value of the expected type using `line`, `null`, `ImportIssue.InvalidDirection`.
            return new(line, null, Issue: ImportIssue.InvalidDirection);

        // Keep a valid category explicitly named in English or Russian.
        foreach (var explicitCategory in Ledger.CategoriesFor(direction))
        {
            if (string.Equals(rawCategory, explicitCategory.ToString(), StringComparison.OrdinalIgnoreCase)
                || string.Equals(rawCategory, StatementWorkbook.RussianCategory(explicitCategory), StringComparison.OrdinalIgnoreCase))
                return new(line, new Transaction(Guid.NewGuid(), date, direction, Math.Abs(amount), explicitCategory, description));
        }

        // Keep the result of calling `Normalize` with `rawCategory + " " + description` in `search`.
        string search = Normalize(rawCategory + " " + description);
        // Keep `Category.Other` in `category`.
        var category = Category.Other;
        // Use `rule` for each item in `Rules`.
        foreach (var rule in Rules)
        {
            // Skip this item if `rule.Direction` differs from `direction` or `Any` returns false.
            if (rule.Direction != direction || !rule.Keywords.Any(keyword => search.Contains(keyword, StringComparison.Ordinal)))
                // Skip to the next loop item because `rule.Direction` differs from `direction` or `Any` returns false.
                continue;
            // Set `category` to `rule.Category`.
            category = rule.Category;
            // Leave this loop or switch branch.
            break;
        }
        // Return a new value of the expected type.
        return new(line, new Transaction(Guid.NewGuid(), date, direction, Math.Abs(amount), category, description));
    }

    // Normalize decimal separators and read the amount using a consistent format.
    public static bool TryReadAmount(string text, out decimal amount)
    {
        // Keep a new value of the expected type in `normalized`.
        string normalized = new(text.Trim().Where(character => !char.IsWhiteSpace(character)).ToArray());
        // Set `normalized` to the result of calling `Replace` with `','`, `'.'`.
        normalized = normalized.Replace('−', '-').Replace(',', '.');
        // Return the result of calling `TryParse` with `normalized`,
        // `NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint`, `CultureInfo.InvariantCulture` and the remaining
        // inputs.
        return decimal.TryParse(normalized, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            // Supply `CultureInfo.InvariantCulture` as part of the surrounding call or data.
            CultureInfo.InvariantCulture, out amount);
    }

    // Build a repeatable import key from the normalized date, amount, description, direction, and reference.
    private static string Key(Transaction transaction, string reference)
    {
        // Keep the result of calling `Invariant` with
        // `$"{transaction.Date:yyyy-MM-dd}\n{transaction.Direction}\n{transaction.Amou…` in `data`.
        string data = FormattableString.Invariant(
            // Supply formatted text using `transaction.Date`, `transaction.Direction`, `transaction.Amount` as part of the
            // surrounding call or data.
            $"{transaction.Date:yyyy-MM-dd}\n{transaction.Direction}\n{transaction.Amount:F2}\n{Normalize(transaction.Description)}\n{Normalize(reference)}");
        // Hash the normalized fields to make a repeatable comparison key without saving the whole source line.
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(data)));
    }

    // Normalize the text so equivalent input can be compared consistently.
    private static string Normalize(string value) =>
        // Call `ToLowerInvariant`.
        string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();
}
