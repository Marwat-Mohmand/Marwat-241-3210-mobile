namespace StudentFinance.Core;

public enum Direction { Expense, Income }
public enum Category { Food, Transport, Education, Housing, Leisure, Health, Shopping, Other, Salary, Scholarship, Gift }
public enum Language { Russian, English }
public enum Appearance { Light, Dark }

public sealed record Preferences(Language Language = Language.Russian, Appearance Appearance = Appearance.Light);

public sealed record Transaction(Guid Id, DateOnly Date, Direction Direction, decimal Amount,
    Category Category, string Description, string? ImportKey = null)
{
    public const decimal MaximumAmount = 100_000_000m;
    public const int MaximumDescriptionLength = 180;

    public static bool IsAmountValid(decimal amount) =>
        amount > 0 && amount <= MaximumAmount && decimal.Round(amount, 2) == amount;
}

public sealed record Budget(DateOnly Month, decimal Limit);
public sealed record MonthTotals(decimal Income, decimal Expenses, decimal Budget)
{
    public decimal Balance => Income - Expenses;
    public decimal Remaining => Budget - Expenses;
}

public sealed record Ledger(int Version, Preferences Settings, Transaction[] Transactions, Budget[] Budgets)
{
    public static Ledger Empty => new(1, new Preferences(), [], []);
    public const int MaximumTransactions = 25_000;

    public static DateOnly MonthOf(DateOnly date) => new(date.Year, date.Month, 1);
    public static bool SupportsDate(DateOnly date) => date.Year is >= 1900 and <= 9998;

    public static IEnumerable<Category> CategoriesFor(Direction direction) =>
        Enum.GetValues<Category>().Where(category => IsCategoryValid(direction, category));

    public static bool IsCategoryValid(Direction direction, Category category) =>
        category == Category.Other || (direction == Direction.Income
            ? category is Category.Salary or Category.Scholarship or Category.Gift
            : category is >= Category.Food and <= Category.Shopping);

    public IEnumerable<Transaction> ForMonth(DateOnly month) =>
        Transactions.Where(transaction => MonthOf(transaction.Date) == MonthOf(month));

    public MonthTotals Totals(DateOnly month)
    {
        var records = ForMonth(month).ToArray();
        return new(records.Where(r => r.Direction == Direction.Income).Sum(r => r.Amount),
            records.Where(r => r.Direction == Direction.Expense).Sum(r => r.Amount),
            Budgets.FirstOrDefault(budget => budget.Month == MonthOf(month))?.Limit ?? 0m);
    }

    public Ledger Upsert(Transaction transaction) =>
        this with { Transactions = [.. Transactions.Where(item => item.Id != transaction.Id), transaction] };

    public Ledger Remove(Guid id) =>
        this with { Transactions = Transactions.Where(transaction => transaction.Id != id).ToArray() };

    public Ledger SetBudget(DateOnly month, decimal limit)
    {
        month = MonthOf(month);
        var others = Budgets.Where(budget => budget.Month != month);
        return this with { Budgets = limit == 0 ? others.ToArray() : [.. others, new(month, limit)] };
    }

    public void Validate()
    {
        if (Version != Empty.Version || Settings is null || !Enum.IsDefined(Settings.Language)
            || !Enum.IsDefined(Settings.Appearance) || Transactions is null || Budgets is null
            || Transactions.Length > MaximumTransactions)
            throw new InvalidDataException("Invalid finance data.");

        var ids = new HashSet<Guid>();
        foreach (var transaction in Transactions)
        {
            if (transaction is null || transaction.Id == Guid.Empty || !ids.Add(transaction.Id)
                || !SupportsDate(transaction.Date) || !Enum.IsDefined(transaction.Direction)
                || !IsCategoryValid(transaction.Direction, transaction.Category)
                || !Transaction.IsAmountValid(transaction.Amount)
                || string.IsNullOrWhiteSpace(transaction.Description)
                || transaction.Description.Length > Transaction.MaximumDescriptionLength
                || (transaction.ImportKey is { } key && (key.Length != 64 || !key.All(Uri.IsHexDigit))))
                throw new InvalidDataException("Invalid transaction.");
        }

        var months = new HashSet<DateOnly>();
        foreach (var budget in Budgets)
        {
            if (budget is null || budget.Month.Day != 1 || !SupportsDate(budget.Month)
                || !months.Add(budget.Month) || !Transaction.IsAmountValid(budget.Limit))
                throw new InvalidDataException("Invalid monthly budget.");
        }
    }
}
