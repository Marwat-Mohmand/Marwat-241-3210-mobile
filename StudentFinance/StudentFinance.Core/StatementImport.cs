// Import tools for parsing and formatting numbers and dates by culture.
using System.Globalization;
// Import cryptographic tools for hashing, password derivation, or secure random bytes.
using System.Security.Cryptography;
// Import tools for building text and converting it between bytes and characters.
using System.Text;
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

    // Accept these English and Russian names for the CSV date column.
    private static readonly string[] Dates = ["date", "transaction date", "дата", "дата операции"];
    // Accept these names for the transaction amount column.
    private static readonly string[] Amounts = ["amount", "sum", "сумма", "сумма операции"];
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

    // Read the statement rows, suggest categories, and flag potential duplicates before saving anything.
    public static IReadOnlyList<ImportRow> Preview(string csv, IEnumerable<Transaction> existing)
    {
        // Track how many times each transaction key is already present in the ledger.
        var savedCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        // Use `transaction` for each item in `existing`.
        foreach (var transaction in existing)
        {
            // Keep the result of calling `Key` with `transaction`, `""` in `contentKey`.
            string contentKey = Key(transaction, "");
            // Count how many saved transactions already match the row’s normalized content.
            savedCounts[contentKey] = savedCounts.GetValueOrDefault(contentKey) + 1;
            // Run this branch if `transaction.ImportKey` matches `{ } sourceKey` and `Equals` returns false.
            if (transaction.ImportKey is { } sourceKey && !StringComparer.OrdinalIgnoreCase.Equals(contentKey, sourceKey))
                // Also count the original import key when an edited transaction has a different content key.
                savedCounts[sourceKey] = savedCounts.GetValueOrDefault(sourceKey) + 1;
        }
        // Count matching rows as they appear in this file so repeated purchases are handled by occurrence.
        var occurrences = new Dictionary<string, int>();
        // Keep a new `List<ImportRow>` in `rows`.
        var rows = new List<ImportRow>();
        // Use `delimiter` for each item in `new[] { ";", ",", "\t" }`.
        foreach (string delimiter in new[] { ";", ",", "\t" })
        {
            // Use `parser` for a new `TextFieldParser` and dispose of it when the scope ends.
            using var parser = new TextFieldParser(new StringReader(csv));
            // Call `SetDelimiters` with `delimiter`.
            parser.SetDelimiters(delimiter);
            // Leave the loop or switch if `parser.EndOfData` is true.
            if (parser.EndOfData) break;
            // Keep `header` available for the following steps.
            string[]? header;
            // Run the operation inside a try block so exceptions can be handled below.
            try { header = parser.ReadFields(); }
            // Handle MalformedLineException.
            catch (MalformedLineException) { continue; }
            // Skip this item if `header` is null.
            if (header is null) continue;

            // Keep the result of calling `ToArray` in `names`.
            var names = header.Select(value => Normalize(value).Replace('_', ' ')).ToArray();
            // Keep the result of calling `Column` with `Dates` in `date`.
            int date = Column(Dates), amount = Column(Amounts), description = Column(Descriptions);
            // Keep the result of calling `Column` with `Directions` in `type`.
            int type = Column(Directions), currency = Column(Currencies);
            // Keep the result of calling `Column` with `References` in `reference`.
            int reference = Column(References), category = Column(CategoryHeaders);
            // Keep the result of calling `Column` with `["escaped description"]` in `escapedDescription`.
            int escapedDescription = Column(["escaped description"]);
            // Skip this item if `date` is below `0` or `amount` is below `0` or `description` is below `0`.
            if (date < 0 || amount < 0 || description < 0) continue;

            // Keep looping while `parser.EndOfData` is false.
            while (!parser.EndOfData)
            {
                // Reject the input if `rows.Count` equals `MaximumRows`.
                if (rows.Count == MaximumRows)
                    // Signal the problem by throwing a new `InvalidDataException` using `"Statement exceeds 2,000 rows."`.
                    throw new InvalidDataException("Statement exceeds 2,000 rows.");
                // Keep `(int)parser.LineNumber` in `line`.
                int line = (int)parser.LineNumber;
                // Keep `fields` available for the following steps.
                string[]? fields;
                // Run the operation inside a try block so exceptions can be handled below.
                try { fields = parser.ReadFields(); }
                // Handle MalformedLineException.
                catch (MalformedLineException)
                {
                    // Add a new value of the expected type using `line`, `null`, `ImportIssue.MissingField` to `rows`.
                    rows.Add(new(line, null, Issue: ImportIssue.MissingField));
                    // Skip to the next loop item.
                    continue;
                }
                // Skip this item if `fields` is null.
                if (fields is null) continue;
                // Define `Read` for use inside this method.
                string Read(int index) => index >= 0 && index < fields.Length ? fields[index].Trim() : "";
                // Keep the result of calling `Read` with `description` in `note`.
                string note = Read(description);
                // Run this branch if the result of calling `Read` with `escapedDescription` equals `"1"` and `StartsWith`
                // returns true and `StartsWithFormula` returns true.
                if (Read(escapedDescription) == "1" && note.StartsWith('\'') && StatementCsv.StartsWithFormula(note[1..]))
                    // Remove the protective apostrophe added by the app’s CSV exporter.
                    note = note[1..];
                // Keep the result of calling `Parse` with `line`, `Read(date)`, `Read(amount)` and the remaining inputs in
                // `row`.
                var row = Parse(line, Read(date), Read(amount), note, Read(type), Read(currency), Read(category));
                // Run this branch if `row.Transaction` matches `{ } transaction`.
                if (row.Transaction is { } transaction)
                {
                    // Keep the result of calling `Read` with `reference` in `externalReference`.
                    string externalReference = Read(reference);
                    // Keep the result of calling `Key` with `transaction`, `externalReference` in `key`.
                    string key = Key(transaction, externalReference);
                    // Keep `occurrences.GetValueOrDefault(key)` plus `1` in `count`.
                    int count = occurrences.GetValueOrDefault(key) + 1;
                    // Remember each occurrence so identical legitimate purchases can be handled by count.
                    occurrences[key] = count;
                    // Keep `count <= savedCounts.GetValueOrDefault(key) || (externalReference.Length > …` in `duplicate`.
                    bool duplicate = count <= savedCounts.GetValueOrDefault(key) || (externalReference.Length > 0 && count > 1);
                    // Make a new preview row with the import key and duplicate flag attached.
                    row = row with { Transaction = transaction with { ImportKey = key }, IsDuplicate = duplicate };
                }
                // Add `row` to `rows`.
                rows.Add(row);
            }
            // Return `rows`.
            return rows;

            // Define `Column` for use inside this method.
            int Column(string[] aliases) => Array.FindIndex(names, name => aliases.Contains(name));
        }
        // Signal the problem by throwing a new `InvalidDataException` using
        // `"Expected date, amount and description columns."`.
        throw new InvalidDataException("Expected date, amount and description columns.");
    }

    // Convert one CSV row into a transaction or report why its fields are invalid.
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

        // If `Contains` returns true and `TryParse` returns true and `IsCategoryValid` returns true, return a new value of
        // the expected type.
        if (Enum.GetNames<Category>().Contains(rawCategory, StringComparer.OrdinalIgnoreCase)
            // Also require that `TryParse` returns true.
            && Enum.TryParse(rawCategory, ignoreCase: true, out Category explicitCategory)
            // Also require that `IsCategoryValid` returns true.
            && Ledger.IsCategoryValid(direction, explicitCategory))
            // Return a new value of the expected type.
            return new(line, new Transaction(Guid.NewGuid(), date, direction, Math.Abs(amount), explicitCategory, description));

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
