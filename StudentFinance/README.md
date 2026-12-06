# Student Finance

Приложение для учёта личных финансов студентов. Оно работает локально как настольное приложение на C#, .NET 10 и Avalonia.

## Run from VS Code

Open the **StudentFinance** folder in VS Code. With the Microsoft C# extension installed, open **Run and Debug**, pick **StudentFinance — build + run**, and press **F5**.

From a terminal in this folder:

```powershell
dotnet restore StudentFinance.slnx
dotnet build StudentFinance.slnx --no-restore
dotnet test StudentFinance.slnx --no-build
dotnet run --project StudentFinance.Desktop --no-build
```

## Demonstration

1. Select **Create account** and choose a username and password. If you already used the app, the first account can keep the existing transactions, budgets and preferences.
2. Open **Импорт выписки** or **Import statement**. **Choose CSV** opens an existing file from your computer and displays its path in the preview. Use **Load sample** for a preview, or open [the fictional CSV fixture](Examples/statement.csv).
3. Change a suggested category, clear a row's checkbox if desired, and click **Import**. The dashboard opens on the latest imported month with balances, a six-month chart, and spending by category.
4. Open **Transactions** to add, edit, or delete an entry. Use the month arrows and transaction type filter to find entries. **Export month CSV** saves the signed-in account’s transactions for the selected month as CSV for re-import. **Export month Excel** saves the same transactions in a formatted workbook with a wider date column for reading in Excel.
5. Open **Budget**, set a monthly limit, and see spending, the remaining balance or overrun.
6. Import the same statement again to demonstrate duplicate detection. Only selected, valid, nonduplicate records can be imported.
7. Open **Settings** to switch between Russian and English or light and dark themes. Settings also has JSON backup and restore, with confirmation before restore replaces the account's data.
8. Use **Sign out** at the bottom of the sidebar. Sign back in to see your saved ledger, or create a separate account with its own data.

## CSV format

The importer accepts UTF-8, BOM-marked UTF-16, and Windows-1251. Separators may be semicolons, commas, or tabs. Quote fields containing a separator. Use the first row for headings.

| Field | Example headers | Values |
|---|---|---|
| Date | `Date`, `Дата операции` | `2026-12-03` or `03.12.2026` |
| Amount | `Amount`, `Сумма` | Signed amount in rubles, such as `-1850,45`. Positive values are income when no type is supplied. |
| Description | `Description`, `Описание` | Merchant name or transaction description |
| Type (optional) | `Type`, `Тип` | `Income`, `Expense`, `Credit`, `Debit`, `Зачисление`, or `Списание` |
| Category (optional) | `Category`, `Категория` | A hint used for categorization. Categories can be changed in the preview. |
| Currency (optional) | `Currency`, `Валюта` | Rubles only |
| Reference (optional) | `ID`, `Номер операции` | A transaction reference that helps distinguish otherwise identical purchases. |

Use a CSV statement or transaction table prepared in this format. The included sample is fictional. The preview identifies malformed records and highlights duplicates using normalized date, amount, description, direction and the optional reference. Two identical purchases without a reference can both be imported from one statement, and their occurrence count is used on re-import.

## Storage and structure

On Windows, the app autosaves under `%LOCALAPPDATA%\StudentFinance\profiles`. Each account has its own ledger. Local sign-in uses salted password hashes and works offline. Ledger files and exported backups are readable by anyone who can access those files through the operating system. JSON backup and restore cover the signed-in account’s ledger, budget and preferences.

- **Core** contains transaction validation, budget calculations, statement parsing, categorization, duplicate detection and persistence.
- **Desktop** contains the Avalonia interface and file pickers.
- **Tests** exercise the ledger, import and storage.
