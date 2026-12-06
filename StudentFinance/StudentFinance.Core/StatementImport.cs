using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.VisualBasic.FileIO;

namespace StudentFinance.Core;

public enum ImportIssue { MissingField, InvalidDate, InvalidAmount, InvalidDirection, UnsupportedCurrency }

public sealed record ImportRow(int Line, Transaction? Transaction, bool IsDuplicate = false, ImportIssue? Issue = null);

public static class StatementImport
{
    public const int MaximumBytes = 4 * 1024 * 1024;
    public const int MaximumRows = 2_000;

    private static readonly string[] Dates = ["date", "transaction date", "дата", "дата операции"];
    private static readonly string[] Amounts = ["amount", "sum", "сумма", "сумма операции"];
    private static readonly string[] Descriptions = ["description", "merchant", "details", "описание", "назначение", "назначение платежа", "операция"];
    private static readonly string[] Directions = ["type", "direction", "тип", "тип операции"];
    private static readonly string[] Currencies = ["currency", "валюта"];
    private static readonly string[] References = ["id", "transaction id", "reference", "номер операции", "ид операции"];
    private static readonly string[] CategoryHeaders = ["category", "категория"];
    private static readonly string[] IncomeValues = ["income", "credit", "deposit", "доход", "приход", "зачисление", "пополнение", "+"];
    private static readonly string[] ExpenseValues = ["expense", "debit", "purchase", "расход", "списание", "покупка", "-"];

    private static readonly (Direction Direction, Category Category, string[] Keywords)[] Rules =
    [
        (Direction.Expense, Category.Food, ["вкусвилл", "vkusvill", "пятёрочка", "пятерочка", "магнит", "продукты", "кафе", "столовая", "grocery", "groceries", "cafe", "food", "coffee"]),
        (Direction.Expense, Category.Transport, ["метро", "транспорт", "такси", "проезд", "transport", "taxi", "bus", "metro"]),
        (Direction.Expense, Category.Education, ["книги", "учебник", "обучение", "образование", "курсы", "education", "book", "tuition", "course"]),
        (Direction.Expense, Category.Housing, ["общежитие", "жильё", "аренда", "коммунальные", "rent", "housing", "utilities", "dorm"]),
        (Direction.Expense, Category.Leisure, ["кино", "развлечения", "музей", "cinema", "leisure", "museum"]),
        (Direction.Expense, Category.Health, ["аптека", "здоровье", "клиника", "pharmacy", "health", "clinic"]),
        (Direction.Expense, Category.Shopping, ["одежда", "покупки", "ozon", "wildberries", "shopping", "clothes"]),
        (Direction.Income, Category.Salary, ["зарплата", "заработ", "salary", "payroll"]),
        (Direction.Income, Category.Scholarship, ["стипендия", "стипенди", "scholarship", "grant"]),
        (Direction.Income, Category.Gift, ["подарок", "gift"])
    ];

    public static string Decode(byte[] data)
    {
        if (data.Length > MaximumBytes)
            throw new InvalidDataException("Statement exceeds 4 MB.");
        if (data.AsSpan().StartsWith(new byte[] { 0xFF, 0xFE }))
            return Encoding.Unicode.GetString(data.AsSpan(2));
        if (data.AsSpan().StartsWith(new byte[] { 0xFE, 0xFF }))
            return Encoding.BigEndianUnicode.GetString(data.AsSpan(2));
        try { return new UTF8Encoding(false, true).GetString(data).TrimStart('\uFEFF'); }
        catch (DecoderFallbackException)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            return Encoding.GetEncoding(1251).GetString(data);
        }
    }

    public static IReadOnlyList<ImportRow> Preview(string csv, IEnumerable<Transaction> existing)
    {
        var savedCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var transaction in existing)
        {
            string contentKey = Key(transaction, "");
            savedCounts[contentKey] = savedCounts.GetValueOrDefault(contentKey) + 1;
            if (transaction.ImportKey is { } sourceKey && !StringComparer.OrdinalIgnoreCase.Equals(contentKey, sourceKey))
                savedCounts[sourceKey] = savedCounts.GetValueOrDefault(sourceKey) + 1;
        }
        var occurrences = new Dictionary<string, int>();
        var rows = new List<ImportRow>();
        foreach (string delimiter in new[] { ";", ",", "\t" })
        {
            using var parser = new TextFieldParser(new StringReader(csv));
            parser.SetDelimiters(delimiter);
            if (parser.EndOfData) break;
            string[]? header;
            try { header = parser.ReadFields(); }
            catch (MalformedLineException) { continue; }
            if (header is null) continue;

            var names = header.Select(value => Normalize(value).Replace('_', ' ')).ToArray();
            int date = Column(Dates), amount = Column(Amounts), description = Column(Descriptions);
            int type = Column(Directions), currency = Column(Currencies);
            int reference = Column(References), category = Column(CategoryHeaders);
            int escapedDescription = Column(["escaped description"]);
            if (date < 0 || amount < 0 || description < 0) continue;

            while (!parser.EndOfData)
            {
                if (rows.Count == MaximumRows)
                    throw new InvalidDataException("Statement exceeds 2,000 rows.");
                int line = (int)parser.LineNumber;
                string[]? fields;
                try { fields = parser.ReadFields(); }
                catch (MalformedLineException)
                {
                    rows.Add(new(line, null, Issue: ImportIssue.MissingField));
                    continue;
                }
                if (fields is null) continue;
                string Read(int index) => index >= 0 && index < fields.Length ? fields[index].Trim() : "";
                string note = Read(description);
                if (Read(escapedDescription) == "1" && note.StartsWith('\'') && StatementCsv.StartsWithFormula(note[1..]))
                    note = note[1..];
                var row = Parse(line, Read(date), Read(amount), note, Read(type), Read(currency), Read(category));
                if (row.Transaction is { } transaction)
                {
                    string externalReference = Read(reference);
                    string key = Key(transaction, externalReference);
                    int count = occurrences.GetValueOrDefault(key) + 1;
                    occurrences[key] = count;
                    bool duplicate = count <= savedCounts.GetValueOrDefault(key) || (externalReference.Length > 0 && count > 1);
                    row = row with { Transaction = transaction with { ImportKey = key }, IsDuplicate = duplicate };
                }
                rows.Add(row);
            }
            return rows;

            int Column(string[] aliases) => Array.FindIndex(names, name => aliases.Contains(name));
        }
        throw new InvalidDataException("Expected date, amount and description columns.");
    }

    private static ImportRow Parse(int line, string rawDate, string rawAmount, string description, string rawType,
        string rawCurrency, string rawCategory)
    {
        if (description.Length == 0 || description.Length > Transaction.MaximumDescriptionLength)
            return new(line, null, Issue: ImportIssue.MissingField);
        if (!DateOnly.TryParseExact(rawDate, ["yyyy-MM-dd", "d.M.yyyy", "dd.MM.yyyy"], CultureInfo.InvariantCulture,
                DateTimeStyles.None, out DateOnly date) || !Ledger.SupportsDate(date))
            return new(line, null, Issue: ImportIssue.InvalidDate);
        if (Normalize(rawCurrency) is not ("" or "rub" or "rur" or "₽" or "руб" or "руб." or "643"))
            return new(line, null, Issue: ImportIssue.UnsupportedCurrency);
        if (!TryReadAmount(rawAmount, out decimal amount) || amount < -Transaction.MaximumAmount
            || !Transaction.IsAmountValid(Math.Abs(amount)))
            return new(line, null, Issue: ImportIssue.InvalidAmount);

        string type = Normalize(rawType);
        Direction direction;
        if (type.Length == 0)
            direction = amount < 0 ? Direction.Expense : Direction.Income;
        else if (ExpenseValues.Contains(type))
            direction = Direction.Expense;
        else if (IncomeValues.Contains(type) && amount > 0)
            direction = Direction.Income;
        else
            return new(line, null, Issue: ImportIssue.InvalidDirection);

        if (Enum.GetNames<Category>().Contains(rawCategory, StringComparer.OrdinalIgnoreCase)
            && Enum.TryParse(rawCategory, ignoreCase: true, out Category explicitCategory)
            && Ledger.IsCategoryValid(direction, explicitCategory))
            return new(line, new Transaction(Guid.NewGuid(), date, direction, Math.Abs(amount), explicitCategory, description));

        string search = Normalize(rawCategory + " " + description);
        var category = Category.Other;
        foreach (var rule in Rules)
        {
            if (rule.Direction != direction || !rule.Keywords.Any(keyword => search.Contains(keyword, StringComparison.Ordinal)))
                continue;
            category = rule.Category;
            break;
        }
        return new(line, new Transaction(Guid.NewGuid(), date, direction, Math.Abs(amount), category, description));
    }

    public static bool TryReadAmount(string text, out decimal amount)
    {
        string normalized = new(text.Trim().Where(character => !char.IsWhiteSpace(character)).ToArray());
        normalized = normalized.Replace('−', '-').Replace(',', '.');
        return decimal.TryParse(normalized, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out amount);
    }

    private static string Key(Transaction transaction, string reference)
    {
        string data = FormattableString.Invariant(
            $"{transaction.Date:yyyy-MM-dd}\n{transaction.Direction}\n{transaction.Amount:F2}\n{Normalize(transaction.Description)}\n{Normalize(reference)}");
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(data)));
    }

    private static string Normalize(string value) =>
        string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();
}
