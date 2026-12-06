using System.Globalization;
using System.Text;

namespace StudentFinance.Core;

public static class StatementCsv
{
    public static string Create(IEnumerable<Transaction> transactions)
    {
        var csv = new StringBuilder("date;amount;description;type;category;currency;escaped_description\r\n");
        foreach (var transaction in transactions)
        {
            // Prefix spreadsheet formula characters when exporting free-form text.
            string description = transaction.Description;
            bool escaped = StartsWithFormula(description);
            if (escaped)
                description = "'" + description;
            decimal amount = transaction.Direction == Direction.Income ? transaction.Amount : -transaction.Amount;
            csv.Append(transaction.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append(';')
                .Append(amount.ToString("0.00", CultureInfo.InvariantCulture)).Append(';')
                .Append('"').Append(description.Replace("\"", "\"\"")).Append('"').Append(';')
                .Append(transaction.Direction).Append(';').Append(transaction.Category).Append(";RUB;")
                .Append(escaped ? '1' : '0').Append("\r\n");
        }
        return csv.ToString();
    }

    internal static bool StartsWithFormula(string value) =>
        value.TrimStart() is { Length: > 0 } text && text[0] is '=' or '+' or '-' or '@';

    public static void Write(Stream output, string csv)
    {
        using var writer = new StreamWriter(output, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true), leaveOpen: true);
        writer.Write(csv);
    }

    public static void Save(string path, string csv) => AtomicFile.Write(path, output => Write(output, csv));
}
