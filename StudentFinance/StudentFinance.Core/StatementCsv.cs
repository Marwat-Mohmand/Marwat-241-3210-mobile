// Import tools for parsing and formatting numbers and dates by culture.
using System.Globalization;
// Import tools for building text and converting it between bytes and characters.
using System.Text;

// Put this file’s types in the StudentFinance.Core namespace.
namespace StudentFinance.Core;

// Convert finance transactions to CSV and write an importable monthly export.
public static class StatementCsv
{
    // Build a CSV with one signed-amount row for each exported transaction.
    public static string Create(IEnumerable<Transaction> transactions)
    {
        // Keep a new `StringBuilder` using `"date;amount;description;type;category;currency;escaped_description\r\n"` in
        // `csv`.
        var csv = new StringBuilder("date;amount;description;type;category;currency;escaped_description\r\n");
        // Use `transaction` for each item in `transactions`.
        foreach (var transaction in transactions)
        {
            // Prefix spreadsheet formula characters when exporting free-form text.
            string description = transaction.Description;
            // Keep the result of calling `StartsWithFormula` with `description` in `escaped`.
            bool escaped = StartsWithFormula(description);
            // Run this branch if `escaped` is true.
            if (escaped)
                // Prefix formula-like descriptions with an apostrophe so a spreadsheet opens them as text.
                description = "'" + description;
            // Keep `transaction.Amount` or `-transaction.Amount` based on the condition in `amount`.
            decimal amount = transaction.Direction == Direction.Income ? transaction.Amount : -transaction.Amount;
            // Call `Append` with `"\r\n"`.
            csv.Append(transaction.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append(';')
                // On that result, call `Append` with `amount.ToString("0.00", CultureInfo.InvariantCulture)`.
                .Append(amount.ToString("0.00", CultureInfo.InvariantCulture)).Append(';')
                // On that result, call `Append` with `'"'`.
                .Append('"').Append(description.Replace("\"", "\"\"")).Append('"').Append(';')
                // On that result, call `Append` with `transaction.Direction`.
                .Append(transaction.Direction).Append(';').Append(transaction.Category).Append(";RUB;")
                // On that result, call `Append` with `escaped ? '1' : '0'`.
                .Append(escaped ? '1' : '0').Append("\r\n");
        }
        // Return the result of calling `ToString`.
        return csv.ToString();
    }

    // Check whether the result of calling `TrimStart` matches `{ Length: > 0 } text` and `text[0]` matches
    // `'=' or '+' or '-' or '@'`.
    internal static bool StartsWithFormula(string value) =>
        // Call `TrimStart`.
        value.TrimStart() is { Length: > 0 } text && text[0] is '=' or '+' or '-' or '@';

    // Write when this method is called.
    public static void Write(Stream output, string csv)
    {
        // Use `writer` for a new `StreamWriter` and dispose of it when the scope ends.
        using var writer = new StreamWriter(output, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true), leaveOpen: true);
        // Write `csv` through `writer`.
        writer.Write(csv);
    }

    // Write `path` through `AtomicFile`.
    public static void Save(string path, string csv) => AtomicFile.Write(path, output => Write(output, csv));
}
