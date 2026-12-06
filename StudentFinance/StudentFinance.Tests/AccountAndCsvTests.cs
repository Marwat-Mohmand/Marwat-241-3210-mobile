using ClosedXML.Excel;
using StudentFinance.Core;

namespace StudentFinance.Tests;

public sealed class AccountAndCsvTests
{
    [Fact]
    public void FirstAccountKeepsLegacyDataAndSecondAccountStartsEmpty()
    {
        using var sandbox = new TestFolder();
        var date = new DateOnly(2026, 12, 6);
        var legacy = Ledger.Empty.Upsert(new(Guid.NewGuid(), date, Direction.Expense, 220.50m, Category.Food, "Lunch"))
            .SetBudget(date, 5_000m) with { Settings = new Preferences(Language.English, Appearance.Dark) };
        var legacyStore = new LedgerStore(sandbox.File("ledger.json"));
        legacyStore.Save(legacy);
        var accounts = new AccountStore(sandbox.Root);
        Assert.True(accounts.CanAdoptLegacyLedger);
        var first = accounts.Create("Student.One", "sample-password-1", adoptLegacyLedger: true);
        Assert.False(accounts.CanAdoptLegacyLedger);
        var second = accounts.Create("student.two", "sample-password-2", adoptLegacyLedger: false);

        var reopened = new AccountStore(sandbox.Root);
        Assert.Equal(first, reopened.SignIn("student.one", "sample-password-1"));
        Assert.Null(reopened.SignIn("student.one", "sample-password-2"));
        Assert.Throws<InvalidOperationException>(() => reopened.Create("student.ONE", "password-unique", false));
        Assert.Throws<InvalidOperationException>(() => reopened.Create("student.three", "password-unique", true));
        Assert.Equal(legacy.Transactions, reopened.ForAccount(first).Load().Transactions);
        Assert.Equal(legacy.Budgets, reopened.ForAccount(first).Load().Budgets);
        Assert.Equal(legacy.Settings, reopened.ForAccount(first).Load().Settings);
        Assert.Empty(reopened.ForAccount(second).Load().Transactions);
        Assert.Empty(reopened.ForAccount(second).Load().Budgets);
        Assert.Equal(legacy.Transactions, legacyStore.Load().Transactions);
        Assert.DoesNotContain("sample-password", File.ReadAllText(sandbox.File("accounts.json")));
    }

    [Fact]
    public void SigningOutReleasesAccountSessionAndTheDataRemainsSaved()
    {
        using var sandbox = new TestFolder();
        var accounts = new AccountStore(sandbox.Root);
        var profile = accounts.Create("student", "sample-password", false, new Preferences(Language.English));
        var date = new DateOnly(2026, 12, 6);
        using (accounts.AcquireSession(profile))
        {
            Assert.Throws<IOException>(() => accounts.AcquireSession(profile));
            var ledger = accounts.ForAccount(profile);
            Assert.Equal(Language.English, ledger.Load().Settings.Language);
            ledger.Save(ledger.Load().SetBudget(date, 800m));
        }

        var signedIn = new AccountStore(sandbox.Root).SignIn("student", "sample-password");
        Assert.NotNull(signedIn);
        using var secondSession = accounts.AcquireSession(signedIn);
        Assert.Equal(800m, accounts.ForAccount(signedIn).Load().Totals(date).Budget);
    }

    [Fact]
    public void ExportedCsvExistsAtTheChosenPathAndCanBeReadAgain()
    {
        using var sandbox = new TestFolder();
        var original = new Transaction(Guid.NewGuid(), new DateOnly(2026, 12, 6),
            Direction.Expense, 1850.45m, Category.Shopping, "=ВкусВилл; \"кампус\"",
            new string('A', 64));
        string destination = sandbox.File("Выбранная папка/Мой отчёт.csv");
        StatementCsv.Save(destination, StatementCsv.Create([original]));
        var content = StatementImport.Decode(File.ReadAllBytes(destination));
        Assert.Contains(";\"'=ВкусВилл", content);
        var row = Assert.Single(StatementImport.Preview(content, [original]));
        Assert.True(row.IsDuplicate);
        Assert.Equal(original.Description, row.Transaction!.Description);
        Assert.Equal(original.Category, row.Transaction.Category);
        Assert.Equal(original.Amount, row.Transaction.Amount);
        Assert.Equal(original.Date, row.Transaction.Date);
    }

    [Fact]
    public void MonthlyExcelExportContainsOnlyTheSelectedTransactionsAndReadableDates()
    {
        using var sandbox = new TestFolder();
        var date = new DateOnly(2026, 12, 6);
        var ledger = Ledger.Empty
            .Upsert(new Transaction(Guid.NewGuid(), date.AddMonths(-1), Direction.Expense, 900m, Category.Food, "Previous month"))
            .Upsert(new Transaction(Guid.NewGuid(), date, Direction.Income, 1000m, Category.Scholarship, "Monthly scholarship"))
            .Upsert(new Transaction(Guid.NewGuid(), date, Direction.Expense, 50m, Category.Transport, "metro"))
            .Upsert(new Transaction(Guid.NewGuid(), date, Direction.Expense, 2500m, Category.Food, "lunch"));
        string destination = sandbox.File("transactions.xlsx");
        StatementWorkbook.Save(destination, ledger.ForMonth(date), Language.English);

        using var workbook = new XLWorkbook(destination);
        var sheet = workbook.Worksheet("Transactions");
        Assert.Equal("Date", sheet.Cell("A1").GetString());
        Assert.Equal(4, sheet.LastRowUsed()?.RowNumber());
        Assert.Equal(16, sheet.Column(1).Width);
        Assert.All(sheet.Range("A2:A4").Cells(), cell =>
        {
            Assert.Equal(date, DateOnly.FromDateTime(cell.GetDateTime()));
            Assert.Equal("yyyy-mm-dd", cell.Style.NumberFormat.Format);
        });
        Assert.Equal(new[] { "Monthly scholarship", "metro", "lunch" },
            sheet.Range("B2:B4").Cells().Select(cell => cell.GetString()).ToArray());
        Assert.Equal(-1550, sheet.Range("C2:C4").Cells().Sum(cell => cell.GetDouble()));
    }

    private sealed class TestFolder : IDisposable
    {
        public string Root { get; } = Directory.CreateTempSubdirectory("student-finance-account-").FullName;

        public string File(string name) => Path.Combine(Root, name);

        public void Dispose()
        {
            foreach (string file in Directory.EnumerateFiles(Root, "*", SearchOption.AllDirectories))
                System.IO.File.Delete(file);
            foreach (string directory in Directory.EnumerateDirectories(Root, "*", SearchOption.AllDirectories)
                .OrderByDescending(path => path.Length))
                Directory.Delete(directory);
            Directory.Delete(Root);
        }
    }
}
