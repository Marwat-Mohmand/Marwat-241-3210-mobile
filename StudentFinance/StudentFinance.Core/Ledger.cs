// Put this file’s types in the StudentFinance.Core namespace.
namespace StudentFinance.Core;

// Define the named direction choices including expense, income.
public enum Direction { Expense, Income }
// Define the named category choices.
public enum Category { Food, Transport, Education, Housing, Leisure, Health, Shopping, Other, Salary, Scholarship, Gift }
// Define the named language choices including russian, english.
public enum Language { Russian, English }
// Define the named appearance choices including light, dark.
public enum Appearance { Light, Dark }

// Group the preferences data into a record whose constructor parameters become properties.
public sealed record Preferences(Language Language = Language.Russian, Appearance Appearance = Appearance.Light);

// Store the date, amount, category, direction, and description of one finance entry.
public sealed record Transaction(Guid Id, DateOnly Date, Direction Direction, decimal Amount,
    // Expose `Category` as a record property.
    Category Category, string Description, string? ImportKey = null)
{
    // Use `100_000_000m` as the fixed value for maximum amount.
    public const decimal MaximumAmount = 100_000_000m;
    // Use `180` as the fixed value for maximum description length.
    public const int MaximumDescriptionLength = 180;

    // Require a positive amount within the supported range and with at most two decimal places.
    public static bool IsAmountValid(decimal amount) =>
        // Check whether `amount` is greater than `0` and `amount` is at most `MaximumAmount` and the result of calling
        // `Round` with `amount`, `2` equals `amount`.
        amount > 0 && amount <= MaximumAmount && decimal.Round(amount, 2) == amount;
}

// Group the budget data into a record whose constructor parameters become properties.
public sealed record Budget(DateOnly Month, decimal Limit);
// Group the income, expenses, and budget for one month so the app can compute balance and remaining funds.
public sealed record MonthTotals(decimal Income, decimal Expenses, decimal Budget)
{
    // Expose `Income` minus `Expenses` through `Balance`.
    public decimal Balance => Income - Expenses;
    // Expose `Budget` minus `Expenses` through `Remaining`.
    public decimal Remaining => Budget - Expenses;
}

// Keep one finance account’s preferences, transactions, and budgets together.
public sealed record Ledger(int Version, Preferences Settings, Transaction[] Transactions, Budget[] Budgets)
{
    // Expose a new value of the expected type through `Empty`.
    public static Ledger Empty => new(1, new Preferences(), [], []);
    // Use `25_000` as the fixed value for maximum transactions.
    public const int MaximumTransactions = 25_000;

    // Use the first day of a date’s month as its shared lookup key.
    public static DateOnly MonthOf(DateOnly date) => new(date.Year, date.Month, 1);
    // Use `date.Year is >= 1900 and <= 9998`.
    public static bool SupportsDate(DateOnly date) => date.Year is >= 1900 and <= 9998;

    // Keep the items that match `IsCategoryValid(direction, category)`.
    public static IEnumerable<Category> CategoriesFor(Direction direction) =>
        // Keep the items that match `IsCategoryValid(direction, category)`.
        Enum.GetValues<Category>().Where(category => IsCategoryValid(direction, category));

    // Check that the category belongs to this transaction direction.
    public static bool IsCategoryValid(Direction direction, Category category) =>
        // Check whether `category` equals `Category.Other` or
        // `category is Category.Salary or Category.Scholarship or Category.Gift` or
        // `category is >= Category.Food and <= Category.Shopping` based on the condition is true.
        category == Category.Other || (direction == Direction.Income
            // Use `category is Category.Salary or Category.Scholarship or Category.Gift` when the condition is true.
            ? category is Category.Salary or Category.Scholarship or Category.Gift
            // Use `category is >= Category.Food and <= Category.Shopping` when the condition is false.
            : category is >= Category.Food and <= Category.Shopping);

    // Select the transactions that belong to the requested month.
    public IEnumerable<Transaction> ForMonth(DateOnly month) =>
        // Keep the items that match `MonthOf(transaction.Date) == MonthOf(month)`.
        Transactions.Where(transaction => MonthOf(transaction.Date) == MonthOf(month));

    // Calculate income, expenses, and the budget limit for the requested month.
    public MonthTotals Totals(DateOnly month)
    {
        // Keep the result of calling `ToArray` in `records`.
        var records = ForMonth(month).ToArray();
        // Return a new value of the expected type.
        return new(records.Where(r => r.Direction == Direction.Income).Sum(r => r.Amount),
            // Add the values together.
            records.Where(r => r.Direction == Direction.Expense).Sum(r => r.Amount),
            // Read the first available match or use the default value.
            Budgets.FirstOrDefault(budget => budget.Month == MonthOf(month))?.Limit ?? 0m);
    }

    // Add the transaction or replace the earlier entry with the same ID.
    public Ledger Upsert(Transaction transaction) =>
        // Use `this with { Transactions = [.. Transactions.Where(item => item.Id != transa…`.
        this with { Transactions = [.. Transactions.Where(item => item.Id != transaction.Id), transaction] };

    // Use `this with { Transactions = Transactions.Where(transaction => transaction.Id…`.
    public Ledger Remove(Guid id) =>
        // Use `this with { Transactions = Transactions.Where(transaction => transaction.Id…`.
        this with { Transactions = Transactions.Where(transaction => transaction.Id != id).ToArray() };

    // Set the month’s limit or remove it when the limit is zero.
    public Ledger SetBudget(DateOnly month, decimal limit)
    {
        // Set `month` to the result of calling `MonthOf` with `month`.
        month = MonthOf(month);
        // Keep the result of calling `Where` with a callback in `others`.
        var others = Budgets.Where(budget => budget.Month != month);
        // Return `this with { Budgets = limit == 0 ? others.ToArray() : [.. others, new(month…`.
        return this with { Budgets = limit == 0 ? others.ToArray() : [.. others, new(month, limit)] };
    }

    // Check the ledger’s schema, transaction values, and monthly budget entries before saving or restoring.
    public void Validate()
    {
        // Reject the input if `Version` differs from `Empty.Version` or `Settings` is null or `IsDefined` returns false or
        // `IsDefined` returns false or `Transactions` is null or `Budgets` is null or `Transactions.Length` is greater than
        // `MaximumTransactions`.
        if (Version != Empty.Version || Settings is null || !Enum.IsDefined(Settings.Language)
            // Also match when `IsDefined` returns false.
            || !Enum.IsDefined(Settings.Appearance) || Transactions is null || Budgets is null
            // Also match when `Transactions.Length` is greater than `MaximumTransactions`.
            || Transactions.Length > MaximumTransactions)
            // Signal the problem by throwing a new `InvalidDataException` using `"Invalid finance data."`.
            throw new InvalidDataException("Invalid finance data.");

        // Keep a new `HashSet<Guid>` in `ids`.
        var ids = new HashSet<Guid>();
        // Use `transaction` for each item in `Transactions`.
        foreach (var transaction in Transactions)
        {
            // Reject the input if `transaction` is null or `transaction.Id` equals `Guid.Empty` or `Add` returns false or
            // `SupportsDate` returns false or `IsDefined` returns false or `IsCategoryValid` returns false or
            // `IsAmountValid` returns false or `IsNullOrWhiteSpace` returns true or `transaction.Description.Length` is
            // greater than `Transaction.MaximumDescriptionLength` or `transaction.ImportKey` matches `{ } key` and
            // `key.Length` differs from `64` or `All` returns false.
            if (transaction is null || transaction.Id == Guid.Empty || !ids.Add(transaction.Id)
                // Also match when `SupportsDate` returns false.
                || !SupportsDate(transaction.Date) || !Enum.IsDefined(transaction.Direction)
                // Also match when `IsCategoryValid` returns false.
                || !IsCategoryValid(transaction.Direction, transaction.Category)
                // Also match when `IsAmountValid` returns false.
                || !Transaction.IsAmountValid(transaction.Amount)
                // Also match when `IsNullOrWhiteSpace` returns true.
                || string.IsNullOrWhiteSpace(transaction.Description)
                // Also match when `transaction.Description.Length` is greater than `Transaction.MaximumDescriptionLength`.
                || transaction.Description.Length > Transaction.MaximumDescriptionLength
                // Also match when `transaction.ImportKey` matches `{ } key` and `key.Length` differs from `64` or `All`
                // returns false.
                || (transaction.ImportKey is { } key && (key.Length != 64 || !key.All(Uri.IsHexDigit))))
                // Signal the problem by throwing a new `InvalidDataException` using `"Invalid transaction."`.
                throw new InvalidDataException("Invalid transaction.");
        }

        // Keep a new `HashSet<DateOnly>` in `months`.
        var months = new HashSet<DateOnly>();
        // Use `budget` for each item in `Budgets`.
        foreach (var budget in Budgets)
        {
            // Reject the input if `budget` is null or `budget.Month.Day` differs from `1` or `SupportsDate` returns false or
            // `Add` returns false or `IsAmountValid` returns false.
            if (budget is null || budget.Month.Day != 1 || !SupportsDate(budget.Month)
                // Also match when `Add` returns false.
                || !months.Add(budget.Month) || !Transaction.IsAmountValid(budget.Limit))
                // Signal the problem by throwing a new `InvalidDataException` using `"Invalid monthly budget."`.
                throw new InvalidDataException("Invalid monthly budget.");
        }
    }
}
