// Import ClosedXML controls for writing or inspecting an Excel workbook.
using ClosedXML.Excel;
// Import the finance models and services for transactions, accounts, and files.
using StudentFinance.Core;

// Put this file’s types in the StudentFinance.Tests namespace.
namespace StudentFinance.Tests;

// Collect the automated checks for account and csv.
public sealed class AccountAndCsvTests
{
    // Tell xUnit to run this test once.
    [Fact]
    // Verify that first account keeps legacy data and second account starts empty.
    public void FirstAccountKeepsLegacyDataAndSecondAccountStartsEmpty()
    {
        // Use `sandbox` for a new `TestFolder` and dispose of it when the scope ends.
        using var sandbox = new TestFolder();
        // Keep a new `DateOnly` using `2026`, `12`, `6` in `date`.
        var date = new DateOnly(2026, 12, 6);
        // Keep `Ledger.Empty.Upsert(new(Guid.NewGuid(), date, Direction.Expense, 220.50m, C…` in `legacy`.
        var legacy = Ledger.Empty.Upsert(new(Guid.NewGuid(), date, Direction.Expense, 220.50m, Category.Food, "Lunch"))
            // On that result, call `SetBudget` with `date`, `5_000m`.
            .SetBudget(date, 5_000m) with { Settings = new Preferences(Language.English, Appearance.Dark) };
        // Keep a new `LedgerStore` in `legacyStore`.
        var legacyStore = new LedgerStore(sandbox.File("ledger.json"));
        // Call `Save` with `legacy`.
        legacyStore.Save(legacy);
        // Keep a new `AccountStore` using `sandbox.Root` in `accounts`.
        var accounts = new AccountStore(sandbox.Root);
        // Verify that `accounts.CanAdoptLegacyLedger` is true.
        Assert.True(accounts.CanAdoptLegacyLedger);
        // Keep the result of calling `Create` with `"Student.One"`, `"sample-password-1"`, `true` in `first`.
        var first = accounts.Create("Student.One", "sample-password-1", adoptLegacyLedger: true);
        // Verify that `accounts.CanAdoptLegacyLedger` is false.
        Assert.False(accounts.CanAdoptLegacyLedger);
        // Keep the result of calling `Create` with `"student.two"`, `"sample-password-2"`, `false` in `second`.
        var second = accounts.Create("student.two", "sample-password-2", adoptLegacyLedger: false);

        // Keep a new `AccountStore` using `sandbox.Root` in `reopened`.
        var reopened = new AccountStore(sandbox.Root);
        // Check that the result of calling `SignIn` with `"student.one"`, `"sample-password-1"` equals the expected `first`.
        Assert.Equal(first, reopened.SignIn("student.one", "sample-password-1"));
        // Verify that the result of calling `SignIn` with `"student.one"`, `"sample-password-2"` is null.
        Assert.Null(reopened.SignIn("student.one", "sample-password-2"));
        // Verify that the callback throws the expected exception.
        Assert.Throws<InvalidOperationException>(() => reopened.Create("student.ONE", "password-unique", false));
        // Verify that the callback throws the expected exception.
        Assert.Throws<InvalidOperationException>(() => reopened.Create("student.three", "password-unique", true));
        // Check that `reopened.ForAccount(first).Load().Transactions` equals the expected `legacy.Transactions`.
        Assert.Equal(legacy.Transactions, reopened.ForAccount(first).Load().Transactions);
        // Check that `reopened.ForAccount(first).Load().Budgets` equals the expected `legacy.Budgets`.
        Assert.Equal(legacy.Budgets, reopened.ForAccount(first).Load().Budgets);
        // Check that `reopened.ForAccount(first).Load().Settings` equals the expected `legacy.Settings`.
        Assert.Equal(legacy.Settings, reopened.ForAccount(first).Load().Settings);
        // Verify that `reopened.ForAccount(second).Load().Transactions` has no entries.
        Assert.Empty(reopened.ForAccount(second).Load().Transactions);
        // Verify that `reopened.ForAccount(second).Load().Budgets` has no entries.
        Assert.Empty(reopened.ForAccount(second).Load().Budgets);
        // Check that `legacyStore.Load().Transactions` equals the expected `legacy.Transactions`.
        Assert.Equal(legacy.Transactions, legacyStore.Load().Transactions);
        // Call `DoesNotContain` with `"sample-password"`, `File.ReadAllText(sandbox.File("accounts.json"))`.
        Assert.DoesNotContain("sample-password", File.ReadAllText(sandbox.File("accounts.json")));
    }

    // Tell xUnit to run this test once.
    [Fact]
    // Verify that signing out releases account session and the data remains saved.
    public void SigningOutReleasesAccountSessionAndTheDataRemainsSaved()
    {
        // Use `sandbox` for a new `TestFolder` and dispose of it when the scope ends.
        using var sandbox = new TestFolder();
        // Keep a new `AccountStore` using `sandbox.Root` in `accounts`.
        var accounts = new AccountStore(sandbox.Root);
        // Keep the result of calling `Create` with `"student"`, `"sample-password"`, `false` and the remaining inputs in
        // `profile`.
        var profile = accounts.Create("student", "sample-password", false, new Preferences(Language.English));
        // Keep a new `DateOnly` using `2026`, `12`, `6` in `date`.
        var date = new DateOnly(2026, 12, 6);
        // Dispose of the result of calling `AcquireSession` with `profile` when the block ends.
        using (accounts.AcquireSession(profile))
        {
            // Verify that the callback throws the expected exception.
            Assert.Throws<IOException>(() => accounts.AcquireSession(profile));
            // Keep the result of calling `ForAccount` with `profile` in `ledger`.
            var ledger = accounts.ForAccount(profile);
            // Check that `ledger.Load().Settings.Language` equals the expected `Language.English`.
            Assert.Equal(Language.English, ledger.Load().Settings.Language);
            // Call `Save` with `ledger.Load().SetBudget(date, 800m)`.
            ledger.Save(ledger.Load().SetBudget(date, 800m));
        }

        // Keep the result of calling `SignIn` with `"student"`, `"sample-password"` in `signedIn`.
        var signedIn = new AccountStore(sandbox.Root).SignIn("student", "sample-password");
        // Require a value for `signedIn`.
        Assert.NotNull(signedIn);
        // Use `secondSession` for the result of calling `AcquireSession` with `signedIn` and dispose of it when the scope
        // ends.
        using var secondSession = accounts.AcquireSession(signedIn);
        // Check that `accounts.ForAccount(signedIn).Load().Totals(date).Budget` equals the expected `800m`.
        Assert.Equal(800m, accounts.ForAccount(signedIn).Load().Totals(date).Budget);
    }

    // Tell xUnit to run this test once.
    [Fact]
    // Verify that exported csv exists at the chosen path and can be read again.
    public void ExportedCsvExistsAtTheChosenPathAndCanBeReadAgain()
    {
        // Use `sandbox` for a new `TestFolder` and dispose of it when the scope ends.
        using var sandbox = new TestFolder();
        // Keep a new `Transaction` in `original`.
        var original = new Transaction(Guid.NewGuid(), new DateOnly(2026, 12, 6),
            // Supply `Direction.Expense` as part of the surrounding call or data.
            Direction.Expense, 1850.45m, Category.Shopping, "=ВкусВилл; \"кампус\"",
            // Supply a new `string` using `'A'`, `64` as part of the surrounding call or data.
            new string('A', 64));
        // Keep the result of calling `File` with `"Выбранная папка/Мой отчёт.csv"` in `destination`.
        string destination = sandbox.File("Выбранная папка/Мой отчёт.csv");
        // Call `Save` with `destination`, `StatementCsv.Create([original])`.
        StatementCsv.Save(destination, StatementCsv.Create([original]));
        // Keep the result of calling `Decode` with `File.ReadAllBytes(destination)` in `content`.
        var content = StatementImport.Decode(File.ReadAllBytes(destination));
        // Call `Contains` with `";\"'=ВкусВилл"`, `content`.
        Assert.Contains(";\"'=ВкусВилл", content);
        // Keep the result of calling `Single` with `StatementImport.Preview(content, [original])` in `row`.
        var row = Assert.Single(StatementImport.Preview(content, [original]));
        // Verify that `row.IsDuplicate` is true.
        Assert.True(row.IsDuplicate);
        // Check that `row.Transaction!.Description` equals the expected `original.Description`.
        Assert.Equal(original.Description, row.Transaction!.Description);
        // Check that `row.Transaction.Category` equals the expected `original.Category`.
        Assert.Equal(original.Category, row.Transaction.Category);
        // Check that `row.Transaction.Amount` equals the expected `original.Amount`.
        Assert.Equal(original.Amount, row.Transaction.Amount);
        // Check that `row.Transaction.Date` equals the expected `original.Date`.
        Assert.Equal(original.Date, row.Transaction.Date);
    }

    // Tell xUnit to run this test once.
    [Fact]
    // Verify that monthly excel export contains only the selected transactions and readable dates.
    public void MonthlyExcelExportContainsOnlyTheSelectedTransactionsAndReadableDates()
    {
        // Use `sandbox` for a new `TestFolder` and dispose of it when the scope ends.
        using var sandbox = new TestFolder();
        // Keep a new `DateOnly` using `2026`, `12`, `6` in `date`.
        var date = new DateOnly(2026, 12, 6);
        // Keep the result of calling `Upsert` with
        // `new Transaction(Guid.NewGuid(), date, Direction.Expense, 2500m, Category.Fo…` in `ledger`.
        var ledger = Ledger.Empty
            // On that result, call `Upsert` with
            // `new Transaction(Guid.NewGuid(), date.AddMonths(-1), Direction.Expense, 900m…`.
            .Upsert(new Transaction(Guid.NewGuid(), date.AddMonths(-1), Direction.Expense, 900m, Category.Food, "Previous month"))
            // On that result, call `Upsert` with
            // `new Transaction(Guid.NewGuid(), date, Direction.Income, 1000m, Category.Sch…`.
            .Upsert(new Transaction(Guid.NewGuid(), date, Direction.Income, 1000m, Category.Scholarship, "Monthly scholarship"))
            // On that result, call `Upsert` with
            // `new Transaction(Guid.NewGuid(), date, Direction.Expense, 50m, Category.Tran…`.
            .Upsert(new Transaction(Guid.NewGuid(), date, Direction.Expense, 50m, Category.Transport, "metro"))
            // On that result, call `Upsert` with
            // `new Transaction(Guid.NewGuid(), date, Direction.Expense, 2500m, Category.Fo…`.
            .Upsert(new Transaction(Guid.NewGuid(), date, Direction.Expense, 2500m, Category.Food, "lunch"));
        // Keep the result of calling `File` with `"transactions.xlsx"` in `destination`.
        string destination = sandbox.File("transactions.xlsx");
        // Call `Save` with `destination`, `ledger.ForMonth(date)`, `Language.English`.
        StatementWorkbook.Save(destination, ledger.ForMonth(date), Language.English);

        // Use `workbook` for a new `XLWorkbook` using `destination` and dispose of it when the scope ends.
        using var workbook = new XLWorkbook(destination);
        // Keep the result of calling `Worksheet` with `"Transactions"` in `sheet`.
        var sheet = workbook.Worksheet("Transactions");
        // Check that the result of calling `GetString` equals the expected `"Date"`.
        Assert.Equal("Date", sheet.Cell("A1").GetString());
        // Check that `sheet.LastRowUsed()?.RowNumber()` equals the expected `4`.
        Assert.Equal(4, sheet.LastRowUsed()?.RowNumber());
        // Check that `sheet.Column(1).Width` equals the expected `16`.
        Assert.Equal(16, sheet.Column(1).Width);
        // Apply the assertion to each item in the result of calling `Cells`.
        Assert.All(sheet.Range("A2:A4").Cells(), cell =>
        {
            // Check that the result of calling `FromDateTime` with `cell.GetDateTime()` equals the expected `date`.
            Assert.Equal(date, DateOnly.FromDateTime(cell.GetDateTime()));
            // Check that `cell.Style.NumberFormat.Format` equals the expected `"yyyy-mm-dd"`.
            Assert.Equal("yyyy-mm-dd", cell.Style.NumberFormat.Format);
        });
        // Check that the result of calling `ToArray` equals the expected
        // `new[] { "Monthly scholarship", "metro", "lunch" }`.
        Assert.Equal(new[] { "Monthly scholarship", "metro", "lunch" },
            // Collect the results in an array.
            sheet.Range("B2:B4").Cells().Select(cell => cell.GetString()).ToArray());
        // Check that the result of calling `Sum` with a callback equals the expected `-1550`.
        Assert.Equal(-1550, sheet.Range("C2:C4").Cells().Sum(cell => cell.GetDouble()));
    }

    // Verify that exports in either app language can be imported with their original values.
    [Theory]
    [InlineData(Language.English)]
    [InlineData(Language.Russian)]
    public void ExcelExportCanBeImported(Language language)
    {
        var date = new DateOnly(2026, 12, 6);
        var purchase = new Transaction(Guid.NewGuid(), date, Direction.Expense, 1850.45m, Category.Food, "Campus");
        var income = new Transaction(Guid.NewGuid(), date.AddDays(1), Direction.Income, 2500m, Category.Gift, "Transfer");
        using var buffer = new MemoryStream();
        StatementWorkbook.Write(buffer, [purchase, income], language);
        buffer.Position = 0;

        var rows = StatementImport.PreviewWorkbook(buffer, [purchase]);

        Assert.Collection(rows,
            row => AssertRow(row, purchase, duplicate: true),
            row => AssertRow(row, income, duplicate: false));

        static void AssertRow(ImportRow row, Transaction expected, bool duplicate)
        {
            Assert.Null(row.Issue);
            Assert.Equal(duplicate, row.IsDuplicate);
            var actual = Assert.IsType<Transaction>(row.Transaction);
            Assert.Equal(expected, actual with { Id = expected.Id, ImportKey = null });
        }
    }

    // Verify column matching and validation on a workbook prepared outside the app.
    [Fact]
    public void ExcelStatementUsesHeadersAndReportsInvalidRows()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Statement");
        sheet.Cell("A1").Value = "Описание";
        sheet.Cell("B1").Value = "Сумма";
        sheet.Cell("D1").Value = "Дата операции";
        sheet.Cell("A3").Value = "Метро";
        sheet.Cell("B3").Value = -50.25m;
        sheet.Cell("D3").Value = "06.12.2026";
        sheet.Cell("A4").Value = "Cafe";
        sheet.Cell("B4").Value = -800m;
        sheet.Cell("D4").Value = "invalid date";
        using var buffer = new MemoryStream();
        workbook.SaveAs(buffer);
        buffer.Position = 0;

        var rows = StatementImport.PreviewWorkbook(buffer, []);

        Assert.Collection(rows,
            row =>
            {
                Assert.Equal(3, row.Line);
                var transaction = Assert.IsType<Transaction>(row.Transaction);
                Assert.Equal(Category.Transport, transaction.Category);
                Assert.Equal(Direction.Expense, transaction.Direction);
                Assert.Equal(50.25m, transaction.Amount);
            },
            row =>
            {
                Assert.Equal(4, row.Line);
                Assert.Equal(ImportIssue.InvalidDate, row.Issue);
            });
    }

    // Reject a text file even when it was given a workbook extension.
    [Fact]
    public void ExcelImportRejectsAFileThatIsNotAWorkbook()
    {
        using var buffer = new MemoryStream("date;amount;description"u8.ToArray());
        Assert.Throws<InvalidDataException>(() => StatementImport.PreviewWorkbook(buffer, []));
    }

    // Collect the automated checks for test folder.
    private sealed class TestFolder : IDisposable
    {
        // Start `Root` with `Directory.CreateTempSubdirectory("student-finance-account-").FullName`.
        public string Root { get; } = Directory.CreateTempSubdirectory("student-finance-account-").FullName;

        // Verify that file.
        public string File(string name) => Path.Combine(Root, name);

        // Verify that dispose.
        public void Dispose()
        {
            // Use `file` for each item in the result of calling `EnumerateFiles` with `Root`, `"*"`,
            // `SearchOption.AllDirectories`.
            foreach (string file in Directory.EnumerateFiles(Root, "*", SearchOption.AllDirectories))
                // Call `Delete` with `file`.
                System.IO.File.Delete(file);
            // Use `directory` for each item in the result of calling `OrderByDescending` with a callback.
            foreach (string directory in Directory.EnumerateDirectories(Root, "*", SearchOption.AllDirectories)
                // On that result, sort by `path.Length` from highest to lowest.
                .OrderByDescending(path => path.Length))
                // Remove the temporary directory at `directory`.
                Directory.Delete(directory);
            // Remove the temporary directory at `Root`.
            Directory.Delete(Root);
        }
    }
}
