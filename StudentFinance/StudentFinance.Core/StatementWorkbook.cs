using ClosedXML.Excel;

namespace StudentFinance.Core;

public static class StatementWorkbook
{
    public static void Write(Stream output, IEnumerable<Transaction> transactions, Language language)
    {
        bool russian = language == Language.Russian;
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add(russian ? "Операции" : "Transactions");
        string[] columns = russian
            ? ["Дата", "Описание", "Сумма, ₽", "Тип", "Категория"]
            : ["Date", "Description", "Amount, ₽", "Type", "Category"];
        for (int column = 0; column < columns.Length; column++)
            sheet.Cell(1, column + 1).Value = columns[column];

        int row = 2;
        foreach (var transaction in transactions)
        {
            sheet.Cell(row, 1).Value = transaction.Date.ToDateTime(TimeOnly.MinValue);
            sheet.Cell(row, 2).Value = transaction.Description;
            sheet.Cell(row, 3).Value = transaction.Direction == Direction.Income ? transaction.Amount : -transaction.Amount;
            sheet.Cell(row, 4).Value = transaction.Direction == Direction.Income
                ? (russian ? "Доход" : "Income")
                : (russian ? "Расход" : "Expense");
            sheet.Cell(row, 5).Value = russian ? RussianCategory(transaction.Category) : transaction.Category.ToString();
            row++;
        }

        var header = sheet.Range(1, 1, 1, columns.Length);
        header.Style.Font.Bold = true;
        header.Style.Font.FontColor = XLColor.FromHtml("#19372C");
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#EDF5E7");
        sheet.Row(1).Height = 22;
        sheet.Column(1).Width = 16;
        sheet.Column(2).Width = 46;
        sheet.Column(3).Width = 19;
        sheet.Columns(4, 5).Width = 19;
        if (row > 2)
        {
            sheet.Range(2, 1, row - 1, 1).Style.NumberFormat.Format = "yyyy-mm-dd";
            sheet.Range(2, 3, row - 1, 3).Style.NumberFormat.Format = "#,##0.00";
            sheet.Range(2, 2, row - 1, 2).Style.Alignment.WrapText = true;
            sheet.Range(1, 1, row - 1, columns.Length).SetAutoFilter();
        }
        sheet.SheetView.FreezeRows(1);
        workbook.SaveAs(output);
    }

    public static void Save(string path, IEnumerable<Transaction> transactions, Language language) =>
        AtomicFile.Write(path, output => Write(output, transactions, language));

    private static string RussianCategory(Category category) => category switch
    {
        Category.Food => "Еда",
        Category.Transport => "Транспорт",
        Category.Education => "Учёба",
        Category.Housing => "Жильё",
        Category.Leisure => "Досуг",
        Category.Health => "Здоровье",
        Category.Shopping => "Покупки",
        Category.Salary => "Зарплата",
        Category.Scholarship => "Стипендия",
        Category.Gift => "Подарки",
        _ => "Другое"
    };
}
