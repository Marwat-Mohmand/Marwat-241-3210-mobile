// Import tools for building text and converting it between bytes and characters.
using System.Text;
// Import the finance models and services for transactions, accounts, and files.
using StudentFinance.Core;

// Put this file’s types in the StudentFinance.Tests namespace.
namespace StudentFinance.Tests;

// Collect the automated checks for finance.
public sealed class FinanceTests
{
    // Tell xUnit to run this test once.
    [Fact]
    // Verify that monthly totals update after editing and deleting.
    public void MonthlyTotalsUpdateAfterEditingAndDeleting()
    {
        // Keep a new `DateOnly` using `2026`, `12`, `4` in `date`.
        var date = new DateOnly(2026, 12, 4);
        // Keep a new `Transaction` in `lunch`.
        var lunch = new Transaction(Guid.NewGuid(), date, Direction.Expense, 620.50m, Category.Food, "Lunch");
        // Keep a new `Transaction` in `scholarship`.
        var scholarship = new Transaction(Guid.NewGuid(), date, Direction.Income, 10_000m, Category.Scholarship, "Scholarship");
        // Keep `lunch with { Id = Guid.NewGuid(), Date = date.AddMonths(-1) }` in `previousMonth`.
        var previousMonth = lunch with { Id = Guid.NewGuid(), Date = date.AddMonths(-1) };
        // Keep the result of calling `SetBudget` with `date`, `6_000m` in `ledger`.
        var ledger = Ledger.Empty.Upsert(lunch).Upsert(scholarship).Upsert(previousMonth).SetBudget(date, 6_000m);

        // Check that the result of calling `Totals` with `date` equals the expected a new `MonthTotals` using `10_000m`,
        // `620.50m`, `6_000m`.
        Assert.Equal(new MonthTotals(10_000m, 620.50m, 6_000m), ledger.Totals(date));
        // Check that `ledger.Totals(date).Balance` equals the expected `9_379.50m`.
        Assert.Equal(9_379.50m, ledger.Totals(date).Balance);
        // Check that `ledger.Totals(date).Remaining` equals the expected `5_379.50m`.
        Assert.Equal(5_379.50m, ledger.Totals(date).Remaining);
        // Set `ledger` to the result of calling `Upsert` with `lunch with { Amount = 721.25m, Category = Category.Other }`.
        ledger = ledger.Upsert(lunch with { Amount = 721.25m, Category = Category.Other });
        // Check that `ledger.Totals(date).Expenses` equals the expected `721.25m`.
        Assert.Equal(721.25m, ledger.Totals(date).Expenses);
        // Check that `ledger.Totals(date.AddMonths(-1)).Expenses` equals the expected `620.50m`.
        Assert.Equal(620.50m, ledger.Totals(date.AddMonths(-1)).Expenses);
        // Check that `ledger.Remove(lunch.Id).Totals(date).Expenses` equals the expected `0m`.
        Assert.Equal(0m, ledger.Remove(lunch.Id).Totals(date).Expenses);
        // Check that `ledger.SetBudget(date, 0).Totals(date).Budget` equals the expected `0m`.
        Assert.Equal(0m, ledger.SetBudget(date, 0).Totals(date).Budget);
    }

    // Tell xUnit to run this test once.
    [Fact]
    // Verify that parses russian statement and reports invalid rows.
    public void ParsesRussianStatementAndReportsInvalidRows()
    {
        // Keep `""" Дата операции;Сумма;Описание;Валюта 04.12.2026;-1 250,45;"ВкусВилл; кам…` in `statement`.
        const string statement = """
            Дата операции;Сумма;Описание;Валюта
            04.12.2026;-1 250,45;"ВкусВилл; кампус";RUB
            2026-12-01;12000;Стипендия;₽
            31.02.2026;-40;Кафе;RUB
            03.12.2026;0;Кафе;RUB
            02.12.2026;-50;Кафе;USD
            """;

        // Keep the result of calling `Preview` with `statement`, `[]` in `rows`.
        var rows = StatementImport.Preview(statement, []);
        // Check that `rows.Count` equals the expected `5`.
        Assert.Equal(5, rows.Count);
        // Check that `rows[0].Transaction!.Description` equals the expected `"ВкусВилл; кампус"`.
        Assert.Equal("ВкусВилл; кампус", rows[0].Transaction!.Description);
        // Check that `rows[0].Transaction!.Amount` equals the expected `1250.45m`.
        Assert.Equal(1250.45m, rows[0].Transaction!.Amount);
        // Check that `rows[0].Transaction!.Category` equals the expected `Category.Food`.
        Assert.Equal(Category.Food, rows[0].Transaction!.Category);
        // Check that `rows[0].Transaction!.Direction` equals the expected `Direction.Expense`.
        Assert.Equal(Direction.Expense, rows[0].Transaction!.Direction);
        // Check that `rows[1].Transaction!.Category` equals the expected `Category.Scholarship`.
        Assert.Equal(Category.Scholarship, rows[1].Transaction!.Category);
        // Check that `rows[2].Issue` equals the expected `ImportIssue.InvalidDate`.
        Assert.Equal(ImportIssue.InvalidDate, rows[2].Issue);
        // Check that `rows[3].Issue` equals the expected `ImportIssue.InvalidAmount`.
        Assert.Equal(ImportIssue.InvalidAmount, rows[3].Issue);
        // Check that `rows[4].Issue` equals the expected `ImportIssue.UnsupportedCurrency`.
        Assert.Equal(ImportIssue.UnsupportedCurrency, rows[4].Issue);
    }

    // Tell xUnit to run this test once.
    [Fact]
    // Verify that quoted comma fields and positive debit are supported.
    public void QuotedCommaFieldsAndPositiveDebitAreSupported()
    {
        // Keep `""" DATE,amount,description,transaction_type,type 2026-12-03,50.25,"Bus, st…` in `statement`.
        const string statement = """
            DATE,amount,description,transaction_type,type
            2026-12-03,50.25,"Bus, student fare",,Debit
            """;
        // Keep the result of calling `Single` with `StatementImport.Preview(statement, [])` in `row`.
        var row = Assert.Single(StatementImport.Preview(statement, []));
        // Verify that `row.IsDuplicate` is false.
        Assert.False(row.IsDuplicate);
        // Check that `row.Transaction!.Description` equals the expected `"Bus, student fare"`.
        Assert.Equal("Bus, student fare", row.Transaction!.Description);
        // Check that `row.Transaction.Direction` equals the expected `Direction.Expense`.
        Assert.Equal(Direction.Expense, row.Transaction.Direction);
        // Check that `row.Transaction.Category` equals the expected `Category.Transport`.
        Assert.Equal(Category.Transport, row.Transaction.Category);
        // Verify that the callback throws the expected exception.
        Assert.Throws<InvalidDataException>(() => StatementImport.Preview("something,else", []));
    }

    // Tell xUnit to run this test once.
    [Fact]
    // Verify that exact reimport flags duplicates while preserving multiple identical purchases.
    public void ExactReimportFlagsDuplicatesWhilePreservingMultipleIdenticalPurchases()
    {
        // Keep `"date;amount;description\n2026-12-04;-340;Кафе\n2026-12-04;-340;Кафе"` in `csv`.
        const string csv = "date;amount;description\n2026-12-04;-340;Кафе\n2026-12-04;-340;Кафе";
        // Keep the result of calling `Preview` with `csv`, `[]` in `first`.
        var first = StatementImport.Preview(csv, []);
        // Apply the assertion to each item in `first`.
        Assert.All(first, row => Assert.False(row.IsDuplicate));
        // Keep the result of calling `ToArray` in `stored`.
        var stored = first.Select(row => row.Transaction! with { Category = Category.Other }).ToArray();
        // Apply the assertion to each item in the result of calling `Preview` with `csv`, `stored`.
        Assert.All(StatementImport.Preview(csv, stored), row => Assert.True(row.IsDuplicate));
        // Verify that `StatementImport.Preview(csv, [stored[0]])[1].IsDuplicate` is false.
        Assert.False(StatementImport.Preview(csv, [stored[0]])[1].IsDuplicate);
    }

    // Tell xUnit to run this test once.
    [Fact]
    // Verify that import identity survives edits and explicit references distinguish purchases.
    public void ImportIdentitySurvivesEditsAndExplicitReferencesDistinguishPurchases()
    {
        // Keep `"date;amount;description;id\n2026-12-04;-340;Кафе;1\n2026-12-04;-340;Кафе;2…` in `csv`.
        const string csv = "date;amount;description;id\n2026-12-04;-340;Кафе;1\n2026-12-04;-340;Кафе;2\n2026-12-04;-340;Кафе;2";
        // Keep the result of calling `Preview` with `csv`, `[]` in `first`.
        var first = StatementImport.Preview(csv, []);
        // Keep `first[0].Transaction! with { Description = "Lunch", Amount = 350m }` in `stored`.
        var stored = first[0].Transaction! with { Description = "Lunch", Amount = 350m };
        // Verify that `first[1].IsDuplicate` is false.
        Assert.False(first[1].IsDuplicate);
        // Verify that `first[2].IsDuplicate` is true.
        Assert.True(first[2].IsDuplicate);
        // Verify that `StatementImport.Preview(csv, [stored])[0].IsDuplicate` is true.
        Assert.True(StatementImport.Preview(csv, [stored])[0].IsDuplicate);
    }

    // Tell xUnit to run this test once.
    [Fact]
    // Verify that backup round trip includes budgets preferences and import identity.
    public void BackupRoundTripIncludesBudgetsPreferencesAndImportIdentity()
    {
        // Keep `Assert.Single(StatementImport.Preview("date;amount;description\n2026-12-04;…` in `imported`.
        var imported = Assert.Single(StatementImport.Preview("date;amount;description\n2026-12-04;-340;Кафе", [])).Transaction!;
        // Keep `Ledger.Empty.Upsert(imported).SetBudget(imported.Date, 500m) with { Setting…` in `ledger`.
        var ledger = Ledger.Empty.Upsert(imported).SetBudget(imported.Date, 500m) with
        {
            // Set `Settings` to a new `Preferences` using `Language.English`, `Appearance.Dark`.
            Settings = new Preferences(Language.English, Appearance.Dark)
        };
        // Use `buffer` for a new `MemoryStream` and dispose of it when the scope ends.
        using var buffer = new MemoryStream();
        // Write `buffer` through `LedgerStore`.
        LedgerStore.Write(buffer, ledger);
        // Set `buffer.Position` to `0`.
        buffer.Position = 0;
        // Keep the result of calling `Read` with `buffer` in `loaded`.
        var loaded = LedgerStore.Read(buffer);

        // Check that `loaded.Settings` equals the expected `ledger.Settings`.
        Assert.Equal(ledger.Settings, loaded.Settings);
        // Check that the result of calling `Single` with `loaded.Transactions` equals the expected `imported`.
        Assert.Equal(imported, Assert.Single(loaded.Transactions));
        // Check that `loaded.Totals(imported.Date).Budget` equals the expected `500m`.
        Assert.Equal(500m, loaded.Totals(imported.Date).Budget);
        // Verify that the callback throws the expected exception.
        Assert.Throws<InvalidDataException>(() => LedgerStore.Read(new MemoryStream(Encoding.UTF8.GetBytes("""{"Version":0}"""))));
    }

    // Tell xUnit to run this test once.
    [Fact]
    // Verify that failed save keeps the previous file.
    public void FailedSaveKeepsThePreviousFile()
    {
        // Keep `Directory.CreateTempSubdirectory("student-finance-").FullName` in `directory`.
        string directory = Directory.CreateTempSubdirectory("student-finance-").FullName;
        // Keep the result of calling `Combine` with `directory`, `"ledger.json"` in `file`.
        string file = Path.Combine(directory, "ledger.json");
        // Run the test inside a try block so its temporary files can be cleaned up.
        try
        {
            // Keep a new `LedgerStore` using `file` in `store`.
            var store = new LedgerStore(file);
            // Keep the result of calling `SetBudget` with `new DateOnly(2026, 12, 1)`, `2890m` in `baseline`.
            var baseline = Ledger.Empty.SetBudget(new DateOnly(2026, 12, 1), 2890m);
            // Call `Save` with `baseline`.
            store.Save(baseline);
            // Verify that the callback throws the expected exception.
            Assert.Throws<InvalidDataException>(() => store.Save(baseline with { Version = -1 }));
            // Check that `Assert.Single(store.Load().Budgets).Limit` equals the expected `2890m`.
            Assert.Equal(2890m, Assert.Single(store.Load().Budgets).Limit);
            // Check that the result of calling `Single` with `Directory.GetFiles(directory)` equals the expected `file`.
            Assert.Equal(file, Assert.Single(Directory.GetFiles(directory)));
        }
        // Run this cleanup whether the operation succeeds or throws an exception.
        finally
        {
            // Remove the file at `file`.
            File.Delete(file);
            // Remove the temporary directory at `directory`.
            Directory.Delete(directory);
        }
    }
}
