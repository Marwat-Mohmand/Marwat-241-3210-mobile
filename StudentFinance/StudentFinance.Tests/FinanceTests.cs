using System.Text;
using StudentFinance.Core;

namespace StudentFinance.Tests;

public sealed class FinanceTests
{
    [Fact]
    public void MonthlyTotalsUpdateAfterEditingAndDeleting()
    {
        var date = new DateOnly(2026, 12, 4);
        var lunch = new Transaction(Guid.NewGuid(), date, Direction.Expense, 620.50m, Category.Food, "Lunch");
        var scholarship = new Transaction(Guid.NewGuid(), date, Direction.Income, 10_000m, Category.Scholarship, "Scholarship");
        var previousMonth = lunch with { Id = Guid.NewGuid(), Date = date.AddMonths(-1) };
        var ledger = Ledger.Empty.Upsert(lunch).Upsert(scholarship).Upsert(previousMonth).SetBudget(date, 6_000m);

        Assert.Equal(new MonthTotals(10_000m, 620.50m, 6_000m), ledger.Totals(date));
        Assert.Equal(9_379.50m, ledger.Totals(date).Balance);
        Assert.Equal(5_379.50m, ledger.Totals(date).Remaining);
        ledger = ledger.Upsert(lunch with { Amount = 721.25m, Category = Category.Other });
        Assert.Equal(721.25m, ledger.Totals(date).Expenses);
        Assert.Equal(620.50m, ledger.Totals(date.AddMonths(-1)).Expenses);
        Assert.Equal(0m, ledger.Remove(lunch.Id).Totals(date).Expenses);
        Assert.Equal(0m, ledger.SetBudget(date, 0).Totals(date).Budget);
    }

    [Fact]
    public void ParsesRussianStatementAndReportsInvalidRows()
    {
        const string statement = """
            Дата операции;Сумма;Описание;Валюта
            04.12.2026;-1 250,45;"ВкусВилл; кампус";RUB
            2026-12-01;12000;Стипендия;₽
            31.02.2026;-40;Кафе;RUB
            03.12.2026;0;Кафе;RUB
            02.12.2026;-50;Кафе;USD
            """;

        var rows = StatementImport.Preview(statement, []);
        Assert.Equal(5, rows.Count);
        Assert.Equal("ВкусВилл; кампус", rows[0].Transaction!.Description);
        Assert.Equal(1250.45m, rows[0].Transaction!.Amount);
        Assert.Equal(Category.Food, rows[0].Transaction!.Category);
        Assert.Equal(Direction.Expense, rows[0].Transaction!.Direction);
        Assert.Equal(Category.Scholarship, rows[1].Transaction!.Category);
        Assert.Equal(ImportIssue.InvalidDate, rows[2].Issue);
        Assert.Equal(ImportIssue.InvalidAmount, rows[3].Issue);
        Assert.Equal(ImportIssue.UnsupportedCurrency, rows[4].Issue);
    }

    [Fact]
    public void QuotedCommaFieldsAndPositiveDebitAreSupported()
    {
        const string statement = """
            DATE,amount,description,transaction_type,type
            2026-12-03,50.25,"Bus, student fare",,Debit
            """;
        var row = Assert.Single(StatementImport.Preview(statement, []));
        Assert.False(row.IsDuplicate);
        Assert.Equal("Bus, student fare", row.Transaction!.Description);
        Assert.Equal(Direction.Expense, row.Transaction.Direction);
        Assert.Equal(Category.Transport, row.Transaction.Category);
        Assert.Throws<InvalidDataException>(() => StatementImport.Preview("something,else", []));
    }

    [Fact]
    public void ExactReimportFlagsDuplicatesWhilePreservingMultipleIdenticalPurchases()
    {
        const string csv = "date;amount;description\n2026-12-04;-340;Кафе\n2026-12-04;-340;Кафе";
        var first = StatementImport.Preview(csv, []);
        Assert.All(first, row => Assert.False(row.IsDuplicate));
        var stored = first.Select(row => row.Transaction! with { Category = Category.Other }).ToArray();
        Assert.All(StatementImport.Preview(csv, stored), row => Assert.True(row.IsDuplicate));
        Assert.False(StatementImport.Preview(csv, [stored[0]])[1].IsDuplicate);
    }

    [Fact]
    public void ImportIdentitySurvivesEditsAndExplicitReferencesDistinguishPurchases()
    {
        const string csv = "date;amount;description;id\n2026-12-04;-340;Кафе;1\n2026-12-04;-340;Кафе;2\n2026-12-04;-340;Кафе;2";
        var first = StatementImport.Preview(csv, []);
        var stored = first[0].Transaction! with { Description = "Lunch", Amount = 350m };
        Assert.False(first[1].IsDuplicate);
        Assert.True(first[2].IsDuplicate);
        Assert.True(StatementImport.Preview(csv, [stored])[0].IsDuplicate);
    }

    [Fact]
    public void BackupRoundTripIncludesBudgetsPreferencesAndImportIdentity()
    {
        var imported = Assert.Single(StatementImport.Preview("date;amount;description\n2026-12-04;-340;Кафе", [])).Transaction!;
        var ledger = Ledger.Empty.Upsert(imported).SetBudget(imported.Date, 500m) with
        {
            Settings = new Preferences(Language.English, Appearance.Dark)
        };
        using var buffer = new MemoryStream();
        LedgerStore.Write(buffer, ledger);
        buffer.Position = 0;
        var loaded = LedgerStore.Read(buffer);

        Assert.Equal(ledger.Settings, loaded.Settings);
        Assert.Equal(imported, Assert.Single(loaded.Transactions));
        Assert.Equal(500m, loaded.Totals(imported.Date).Budget);
        Assert.Throws<InvalidDataException>(() => LedgerStore.Read(new MemoryStream(Encoding.UTF8.GetBytes("""{"Version":0}"""))));
    }

    [Fact]
    public void FailedSaveKeepsThePreviousFile()
    {
        string directory = Directory.CreateTempSubdirectory("student-finance-").FullName;
        string file = Path.Combine(directory, "ledger.json");
        try
        {
            var store = new LedgerStore(file);
            var baseline = Ledger.Empty.SetBudget(new DateOnly(2026, 12, 1), 2890m);
            store.Save(baseline);
            Assert.Throws<InvalidDataException>(() => store.Save(baseline with { Version = -1 }));
            Assert.Equal(2890m, Assert.Single(store.Load().Budgets).Limit);
            Assert.Equal(file, Assert.Single(Directory.GetFiles(directory)));
        }
        finally
        {
            File.Delete(file);
            Directory.Delete(directory);
        }
    }
}
