// Import ClosedXML controls for writing or inspecting an Excel workbook.
using ClosedXML.Excel;

// Put this file’s types in the StudentFinance.Core namespace.
namespace StudentFinance.Core;

// Create an Excel workbook with readable dates and numeric finance amounts.
public static class StatementWorkbook
{
    // Write the requested transactions to a formatted Excel worksheet.
    public static void Write(Stream output, IEnumerable<Transaction> transactions, Language language)
    {
        // Keep `language == Language.Russian` in `russian`.
        bool russian = language == Language.Russian;
        // Use `workbook` for a new `XLWorkbook` and dispose of it when the scope ends.
        using var workbook = new XLWorkbook();
        // Keep the result of calling `Add` with `russian ? "Операции" : "Transactions"` in `sheet`.
        var sheet = workbook.Worksheets.Add(russian ? "Операции" : "Transactions");
        // Keep `["Дата", "Описание", "Сумма, ₽", "Тип", "Категория"]` or
        // `["Date", "Description", "Amount, ₽", "Type", "Category"]` based on the condition in `columns`.
        string[] columns = russian
            // Use `["Дата", "Описание", "Сумма, ₽", "Тип", "Категория"]` when the condition is true.
            ? ["Дата", "Описание", "Сумма, ₽", "Тип", "Категория"]
            // Use `["Date", "Description", "Amount, ₽", "Type", "Category"]` when the condition is false.
            : ["Date", "Description", "Amount, ₽", "Type", "Category"];
        // Step through `column` while `column` is below `columns.Length`.
        for (int column = 0; column < columns.Length; column++)
            // Set `sheet.Cell(1, column + 1).Value` to `columns[column]`.
            sheet.Cell(1, column + 1).Value = columns[column];

        // Keep `2` in `row`.
        int row = 2;
        // Use `transaction` for each item in `transactions`.
        foreach (var transaction in transactions)
        {
            // Store the transaction date as an actual date cell so it can be sorted in Excel.
            sheet.Cell(row, 1).Value = transaction.Date.ToDateTime(TimeOnly.MinValue);
            // Write the transaction description into the second column.
            sheet.Cell(row, 2).Value = transaction.Description;
            // Write a positive amount for income and a negative amount for an expense.
            sheet.Cell(row, 3).Value = transaction.Direction == Direction.Income ? transaction.Amount : -transaction.Amount;
            // Label the row as income or expense in the selected language.
            sheet.Cell(row, 4).Value = transaction.Direction == Direction.Income
                // Use `"Доход"` or `"Income"` based on the condition when the condition is true.
                ? (russian ? "Доход" : "Income")
                // Use `"Расход"` or `"Expense"` based on the condition when the condition is false.
                : (russian ? "Расход" : "Expense");
            // Write the transaction’s category in the report language.
            sheet.Cell(row, 5).Value = russian ? RussianCategory(transaction.Category) : transaction.Category.ToString();
            // Increase `row` by one.
            row++;
        }

        // Keep the result of calling `Range` with `1`, `1`, `1` and the remaining inputs in `header`.
        var header = sheet.Range(1, 1, 1, columns.Length);
        // Set `header.Style.Font.Bold` to `true`.
        header.Style.Font.Bold = true;
        // Set `header.Style.Font.FontColor` to the result of calling `FromHtml` with `"#19372C"`.
        header.Style.Font.FontColor = XLColor.FromHtml("#19372C");
        // Set `header.Style.Fill.BackgroundColor` to the result of calling `FromHtml` with `"#EDF5E7"`.
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#EDF5E7");
        // Set `sheet.Row(1).Height` to `22`.
        sheet.Row(1).Height = 22;
        // Allow enough room for the full date so Excel can display it without hash marks.
        sheet.Column(1).Width = 16;
        // Set `sheet.Column(2).Width` to `46`.
        sheet.Column(2).Width = 46;
        // Set `sheet.Column(3).Width` to `19`.
        sheet.Column(3).Width = 19;
        // Set `sheet.Columns(4, 5).Width` to `19`.
        sheet.Columns(4, 5).Width = 19;
        // Run this branch if `row` is greater than `2`.
        if (row > 2)
        {
            // Display dates in a consistent year-month-day format.
            sheet.Range(2, 1, row - 1, 1).Style.NumberFormat.Format = "yyyy-mm-dd";
            // Show money using thousands separators and two decimal places.
            sheet.Range(2, 3, row - 1, 3).Style.NumberFormat.Format = "#,##0.00";
            // Set `sheet.Range(2, 2, row - 1, 2).Style.Alignment.WrapText` to `true`.
            sheet.Range(2, 2, row - 1, 2).Style.Alignment.WrapText = true;
            // Add filter controls to the exported workbook columns.
            sheet.Range(1, 1, row - 1, columns.Length).SetAutoFilter();
        }
        // Keep the header row visible while scrolling the workbook.
        sheet.SheetView.FreezeRows(1);
        // Write the workbook to the selected file or stream.
        workbook.SaveAs(output);
    }

    // Save the Excel workbook through the atomic file writer.
    public static void Save(string path, IEnumerable<Transaction> transactions, Language language) =>
        // Write `path` through `AtomicFile`.
        AtomicFile.Write(path, output => Write(output, transactions, language));

    // Share the Russian category names with the statement importer.
    internal static string RussianCategory(Category category) => category switch
    {
        // For `Category.Food`, use `"Еда"`.
        Category.Food => "Еда",
        // For `Category.Transport`, use `"Транспорт"`.
        Category.Transport => "Транспорт",
        // For `Category.Education`, use `"Учёба"`.
        Category.Education => "Учёба",
        // For `Category.Housing`, use `"Жильё"`.
        Category.Housing => "Жильё",
        // For `Category.Leisure`, use `"Досуг"`.
        Category.Leisure => "Досуг",
        // For `Category.Health`, use `"Здоровье"`.
        Category.Health => "Здоровье",
        // For `Category.Shopping`, use `"Покупки"`.
        Category.Shopping => "Покупки",
        // For `Category.Salary`, use `"Зарплата"`.
        Category.Salary => "Зарплата",
        // For `Category.Scholarship`, use `"Стипендия"`.
        Category.Scholarship => "Стипендия",
        // For `Category.Gift`, use `"Подарки"`.
        Category.Gift => "Подарки",
        // For the remaining cases, use `"Другое"`.
        _ => "Другое"
    };
}
