// Import tools for parsing and formatting numbers and dates by culture.
using System.Globalization;
// Import the JSON serializer or JSON error types used by the app.
using System.Text.Json;
// Import Avalonia’s base application, properties, and layout types.
using Avalonia;
// Import screen reader labels and accessible status announcements.
using Avalonia.Automation;
// Import UI controls such as windows, buttons, and text inputs.
using Avalonia.Controls;
// Import basic control types and shared options used by larger controls.
using Avalonia.Controls.Primitives;
// Import alignment values used to place controls inside a layout.
using Avalonia.Layout;
// Import drawing, color, and typography types for the UI.
using Avalonia.Media;
// Import theme variants and styling types for the interface.
using Avalonia.Styling;
// Import the finance models and services for transactions, accounts, and files.
using StudentFinance.Core;

// Put this file’s types in the StudentFinance.Desktop namespace.
namespace StudentFinance.Desktop;

// Own the finance app window, account session, navigation, and shared interface controls.
internal sealed partial class MainWindow : Window
{
    // Define the named page choices including overview, transactions, budget, import, settings.
    private enum Page { Overview, Transactions, Budget, Import, Settings }

    // Keep track of accounts between method calls.
    private readonly AccountStore accounts;
    // Keep track of account between method calls.
    private Account? account;
    // Hold the ledger store for the currently signed-in account.
    private LedgerStore? store;
    // Hold the account’s exclusive session handle until sign-out.
    private IDisposable? accountSession;
    // Keep the active account’s saved transactions, budgets, and preferences in memory.
    private Ledger ledger = Ledger.Empty;
    // Keep track of page between method calls.
    private Page page;
    // Start on the current calendar month using its first day as the key.
    private DateOnly month = Ledger.MonthOf(DateOnly.FromDateTime(DateTime.Today));
    // Keep track of notice between method calls.
    private string? notice;
    // Keep track of notice is error between method calls.
    private bool noticeIsError;
    // Prevent replacing unreadable data until the user explicitly restores a backup.
    private bool requiresRestore;
    // Keep track of transaction page between method calls.
    private int transactionPage;
    // Keep track of transaction filter between method calls.
    private Direction? transactionFilter;
    // Block overlapping dialogs or file operations while an asynchronous action finishes.
    private bool pendingAction;
    // Start `SignInLanguage` with `Language.Russian` or `Language.English` based on the condition.
    private Language SignInLanguage { get; set; } =
        // Use `Language.Russian` or `Language.English` based on the condition.
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru" ? Language.Russian : Language.English;

    // Use the login screen’s language before sign-in and the account’s preference afterward.
    private Language CurrentLanguage => account is null ? SignInLanguage : ledger.Settings.Language;
    // Expose the result of calling `GetCultureInfo` with `CurrentLanguage == Language.Russian ? "ru-RU" : "en-GB"` through
    // `Culture`.
    private CultureInfo Culture => CultureInfo.GetCultureInfo(CurrentLanguage == Language.Russian ? "ru-RU" : "en-GB");
    // Return the Russian or English wording based on the active language.
    private string L(string russian, string english) => CurrentLanguage == Language.Russian ? russian : english;
    // Format the amount for the current culture and append the ruble symbol.
    private string Money(decimal amount) => $"{amount.ToString("N2", Culture)} ₽";

    // Set up a new `MainWindow` instance and connect its starting values or handlers.
    public MainWindow(AccountStore accounts)
    {
        // Set `this.accounts` to `accounts`.
        this.accounts = accounts;
        // Set `Width` to `1190`.
        Width = 1190;
        // Set `Height` to `704`.
        Height = 704;
        // Set `MinWidth` to `850`.
        MinWidth = 850;
        // Set `MinHeight` to `600`.
        MinHeight = 600;
        // Set `WindowStartupLocation` to `WindowStartupLocation.CenterScreen`.
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        // Register a callback for `Closed` that runs when the event is raised.
        Closed += (_, _) => accountSession?.Dispose();
        // Call `RenderSignIn`.
        RenderSignIn();
    }

    // Open the signed-in account’s ledger and apply its saved preferences.
    private void OpenAccount(Account signedIn)
    {
        // Set `accountSession` to the result of calling `AcquireSession` with `signedIn`.
        accountSession = accounts.AcquireSession(signedIn);
        // Set `account` to `signedIn`.
        account = signedIn;
        // Keep the result of calling `ForAccount` with `signedIn` in `activeStore`.
        var activeStore = accounts.ForAccount(signedIn);
        // Set `store` to `activeStore`.
        store = activeStore;
        // Set `requiresRestore` to `false`.
        requiresRestore = false;
        // Set `ledger` to `Ledger.Empty with { Settings = new Preferences(SignInLanguage) }`.
        ledger = Ledger.Empty with { Settings = new Preferences(SignInLanguage) };
        // Run the operation inside a try block so exceptions can be handled below.
        try { ledger = activeStore.Load(); }
        // Handle Exception when `IsFileError` returns true.
        catch (Exception exception) when (IsFileError(exception))
        {
            // Set `requiresRestore` to `true`.
            requiresRestore = true;
        }
        // Set `month` to the result of calling `MonthOf` with `DateOnly.FromDateTime(DateTime.Today)`.
        month = Ledger.MonthOf(DateOnly.FromDateTime(DateTime.Today));
        // Set `transactionPage` to `0`.
        transactionPage = 0;
        // Set `transactionFilter` to null.
        transactionFilter = null;
        // Open the overview page.
        Navigate(Page.Overview);
    }

    // Switch the active finance page and discard stale status or import preview state as needed.
    private void Navigate(Page destination)
    {
        // Stop here if `pendingAction` is true.
        if (pendingAction) return;
        // Run this branch if `page` equals `Page.Import` and `destination` differs from `Page.Import`.
        if (page == Page.Import && destination != Page.Import)
        {
            // Call `ClearImportPreview`.
            ClearImportPreview();
        }
        // Set `page` to `destination`.
        page = destination;
        // Set `notice` to null.
        notice = null;
        // Rebuild the visible page using the current app state.
        Render();
    }

    // Move the finance views to another supported month.
    private void GoToMonth(DateOnly destination)
    {
        // Stop here if `pendingAction` is true or `SupportsDate` returns false.
        if (pendingAction || !Ledger.SupportsDate(destination)) return;
        // Set `month` to the result of calling `MonthOf` with `destination`.
        month = Ledger.MonthOf(destination);
        // Set `transactionPage` to `0`.
        transactionPage = 0;
        // Set `notice` to null.
        notice = null;
        // Rebuild the visible page using the current app state.
        Render();
    }

    // Save the new ledger to disk and use it in the UI only after the write succeeds.
    private bool Commit(Ledger next, bool restore = false)
    {
        // If `store` is null, return `false`.
        if (store is null) return false;
        // Run this branch if `requiresRestore` is true and `restore` is false.
        if (requiresRestore && !restore)
        {
            // Show the result of calling `L` with `"Откройте настройки и восстановите данные из резервной копии."`,
            // `"Open Settings and restore your data from a backup."` as feedback in the window.
            Feedback(L("Откройте настройки и восстановите данные из резервной копии.",
                // Supply this text to the surrounding call or data entry.
                "Open Settings and restore your data from a backup."), error: true);
            // Return `false`.
            return false;
        }
        // Try to save the updated data before changing the version shown on screen.
        try
        {
            // Call `Save` with `next`.
            store.Save(next);
            // Set `ledger` to `next`.
            ledger = next;
            // Set `requiresRestore` to `false`.
            requiresRestore = false;
            // Return `true`.
            return true;
        }
        // Handle Exception when `IsFileError` returns true.
        catch (Exception exception) when (IsFileError(exception))
        {
            // Show the result of calling `L` with `"Не удалось сохранить данные. Проверьте доступ к папке приложения."`,
            // `"Couldn't save the data. Check access to the app's data folder."` as feedback in the window.
            Feedback(L("Не удалось сохранить данные. Проверьте доступ к папке приложения.",
                // Supply this text to the surrounding call or data entry.
                "Couldn't save the data. Check access to the app's data folder."), error: true);
            // Return `false`.
            return false;
        }
    }

    // Identify expected file and format problems that can be reported to the user.
    private static bool IsFileError(Exception exception) =>
        // Use `exception is IOException or UnauthorizedAccessException or JsonException or…`.
        exception is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or NotSupportedException;

    // Store a status message and redraw the page so it appears in the window.
    private void Feedback(string message, bool error = false)
    {
        // Set `notice` to `message`.
        notice = message;
        // Set `noticeIsError` to `error`.
        noticeIsError = error;
        // Rebuild the visible page using the current app state.
        Render();
    }

    // Rebuild the main page with the current language, theme, and account data.
    private void Render()
    {
        // Set `Title` to the result of calling `L` with `"Студенческий бюджет"`, `"Student Finance"`.
        Title = L("Студенческий бюджет", "Student Finance");
        // Set `Application.Current!.RequestedThemeVariant` to `ThemeVariant.Dark` or `ThemeVariant.Light` based on the
        // condition.
        Application.Current!.RequestedThemeVariant = ledger.Settings.Appearance == Appearance.Dark
            // Use `ThemeVariant.Dark` when the condition is true.
            ? ThemeVariant.Dark
            // Use `ThemeVariant.Light` when the condition is false.
            : ThemeVariant.Light;

        // Keep the result of calling `Stack` with `19` in `body`.
        var body = Stack(19);
        // Set `body.Margin` to a new `Thickness`.
        body.Margin = new Thickness(30, 26, 30, 30);
        // Set `body.MaxWidth` to `1240`.
        body.MaxWidth = 1240;
        // Add the result of calling `Header` to `body.Children`.
        body.Children.Add(Header());
        // Run this branch if `requiresRestore` is true.
        if (requiresRestore)
            // Add the result of calling `Tinted` with
            // `Text(L("Данные на диске не открылись. Восстановите резервную копию в настро…` to `body.Children`.
            body.Children.Add(Tinted(Text(L("Данные на диске не открылись. Восстановите резервную копию в настройках.",
                // Supply this text to the surrounding call or data entry.
                "The saved data couldn't be opened. Restore a backup in Settings."), style: "warning")));
        // Run this branch if `notice` is not null.
        if (notice is not null)
        {
            // Keep the result of calling `Text` with `notice`, `noticeIsError ? "warning" : "positive"` in `status`.
            var status = Text(notice, style: noticeIsError ? "warning" : "positive");
            // Let assistive technology announce updates to this control.
            AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
            // Add the result of calling `Tinted` with `status` to `body.Children`.
            body.Children.Add(Tinted(status));
        }

        // Add the value chosen for `page` to `body.Children`.
        body.Children.Add(page switch
        {
            // For `Page.Transactions`, use the result of calling `TransactionsPage`.
            Page.Transactions => TransactionsPage(),
            // For `Page.Budget`, use the result of calling `BudgetPage`.
            Page.Budget => BudgetPage(),
            // For `Page.Import`, use the result of calling `ImportPage`.
            Page.Import => ImportPage(),
            // For `Page.Settings`, use the result of calling `SettingsPage`.
            Page.Settings => SettingsPage(),
            // For the remaining cases, use the result of calling `OverviewPage`.
            _ => OverviewPage()
        });

        // Keep a new `Grid` in `shell`.
        var shell = new Grid { ColumnDefinitions = new("214,*") };
        // Place the result of calling `Sidebar` in `shell`.
        Place(shell, Sidebar(), 0);
        // Place a new `ScrollViewer` in `shell`.
        Place(shell, new ScrollViewer
        {
            // Set `Content` to `body`.
            Content = body,
            // Set `HorizontalScrollBarVisibility` to `ScrollBarVisibility.Disabled`.
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        }, 1);
        // Set `Content` to `shell`.
        Content = shell;
    }

    // Build the navigation buttons, account name, and sign-out control.
    private Control Sidebar()
    {
        // Keep the result of calling `Text` with `L("Студенческий\nбюджет", "Student\nFinance")`, `24`, `FontWeight.Bold`
        // and the remaining inputs in `brand`.
        var brand = Text(L("Студенческий\nбюджет", "Student\nFinance"), 24, FontWeight.Bold, resource: "OnForest");
        // Keep the result of calling `Stack` with `6` in `nav`.
        var nav = Stack(6);
        // Set `nav.Margin` to a new `Thickness`.
        nav.Margin = new Thickness(0, 25, 0, 0);
        // Use `destination` for each item in the result of calling `GetValues`.
        foreach (var destination in Enum.GetValues<Page>())
        {
            // Keep the result of calling `Button` with `PageName(destination)`, a callback, `"nav"` in `button`.
            var button = Button(PageName(destination), () => Navigate(destination), "nav");
            // Run this branch if `destination` equals `page`.
            if (destination == page) button.Classes.Add("selected");
            // Add `button` to `nav.Children`.
            nav.Children.Add(button);
        }
        // Keep the result of calling `Stack` with `7`,
        // `Text(account!.Username, 14, FontWeight.SemiBold, resource: "OnForest")`,
        // `Button(L("Выйти", "Sign out"), SignOut, "nav")` in `accountFooter`.
        var accountFooter = Stack(7,
            // Call `Text` with `account!.Username`, `14`, `FontWeight.SemiBold` and the remaining inputs.
            Text(account!.Username, 14, FontWeight.SemiBold, resource: "OnForest"),
            // Call `Button` with `L("Выйти", "Sign out")`, `SignOut`, `"nav"`.
            Button(L("Выйти", "Sign out"), SignOut, "nav"));
        // Keep a new `Grid` in `layout`.
        var layout = new Grid { RowDefinitions = new("Auto,*,Auto") };
        // Place `brand` in `layout`.
        Place(layout, brand, row: 0);
        // Place `nav` in `layout`.
        Place(layout, nav, row: 1);
        // Place `accountFooter` in `layout`.
        Place(layout, accountFooter, row: 2);
        // Keep a new `Border` in `sidebar`.
        var sidebar = new Border { Padding = new Thickness(17, 26), Child = layout };
        // Bind the control property so it can follow the supplied value or resource.
        sidebar.Bind(Border.BackgroundProperty, new Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("Forest"));
        // Return `sidebar`.
        return sidebar;
    }

    // Use the value chosen for `destination`.
    private string PageName(Page destination) => destination switch
    {
        // For `Page.Transactions`, use the result of calling `L` with `"Операции"`, `"Transactions"`.
        Page.Transactions => L("Операции", "Transactions"),
        // For `Page.Budget`, use the result of calling `L` with `"Бюджет"`, `"Budget"`.
        Page.Budget => L("Бюджет", "Budget"),
        // For `Page.Import`, use the result of calling `L` with `"Импорт выписки"`, `"Import statement"`.
        Page.Import => L("Импорт выписки", "Import statement"),
        // For `Page.Settings`, use the result of calling `L` with `"Настройки"`, `"Settings"`.
        Page.Settings => L("Настройки", "Settings"),
        // For the remaining cases, use the result of calling `L` with `"Обзор"`, `"Overview"`.
        _ => L("Обзор", "Overview")
    };

    // Build the page heading and month navigation controls.
    private Control Header()
    {
        // Keep a new `Grid` in `header`.
        var header = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 12 };
        // Place the result of calling `Text` with `PageName(page)`, `32`, `FontWeight.Bold` in `header`.
        Place(header, Text(PageName(page), 32, FontWeight.Bold));
        // Run this branch if `page` matches `Page.Overview or Page.Transactions or Page.Budget`.
        if (page is Page.Overview or Page.Transactions or Page.Budget)
        {
            // Keep the result of calling `Button` with `"‹"`, a callback in `previous`.
            var previous = Button("‹", () => GoToMonth(month.AddMonths(-1)));
            // Keep the result of calling `Button` with `"›"`, a callback in `next`.
            var next = Button("›", () => GoToMonth(month.AddMonths(1)));
            // Set `previous.IsEnabled` to `month > new DateOnly(1900, 1, 1)`.
            previous.IsEnabled = month > new DateOnly(1900, 1, 1);
            // Set `next.IsEnabled` to `month < new DateOnly(9998, 12, 1)`.
            next.IsEnabled = month < new DateOnly(9998, 12, 1);
            // Give the control an accessible name for screen readers.
            AutomationProperties.SetName(previous, L("Предыдущий месяц", "Previous month"));
            // Give the control an accessible name for screen readers.
            AutomationProperties.SetName(next, L("Следующий месяц", "Next month"));
            // Keep the result of calling `Text` with `Culture.TextInfo.ToTitleCase(month.ToString("MMMM yyyy", Culture))`,
            // `14`, `FontWeight.SemiBold` in `label`.
            var label = Text(Culture.TextInfo.ToTitleCase(month.ToString("MMMM yyyy", Culture)), 14, FontWeight.SemiBold);
            // Set `label.VerticalAlignment` to `VerticalAlignment.Center`.
            label.VerticalAlignment = VerticalAlignment.Center;
            // Place the result of calling `Inline` with `previous`, `label`, `next` in `header`.
            Place(header, Inline(previous, label, next), 1);
        }
        // Return `header`.
        return header;
    }

    // Use the result of calling `L` with `"Доход"`, `"Income"` or the result of calling `L` with `"Расход"`, `"Expense"`
    // based on the condition.
    private string Label(Direction direction) => direction == Direction.Income
        // Use the result of calling `L` with `"Доход"`, `"Income"` when the condition is true.
        ? L("Доход", "Income") : L("Расход", "Expense");

    // Use the value chosen for `category`.
    private string Label(Category category) => category switch
    {
        // For `Category.Food`, use the result of calling `L` with `"Еда"`, `"Food"`.
        Category.Food => L("Еда", "Food"),
        // For `Category.Transport`, use the result of calling `L` with `"Транспорт"`, `"Transport"`.
        Category.Transport => L("Транспорт", "Transport"),
        // For `Category.Education`, use the result of calling `L` with `"Учёба"`, `"Education"`.
        Category.Education => L("Учёба", "Education"),
        // For `Category.Housing`, use the result of calling `L` with `"Жильё"`, `"Housing"`.
        Category.Housing => L("Жильё", "Housing"),
        // For `Category.Leisure`, use the result of calling `L` with `"Досуг"`, `"Leisure"`.
        Category.Leisure => L("Досуг", "Leisure"),
        // For `Category.Health`, use the result of calling `L` with `"Здоровье"`, `"Health"`.
        Category.Health => L("Здоровье", "Health"),
        // For `Category.Shopping`, use the result of calling `L` with `"Покупки"`, `"Shopping"`.
        Category.Shopping => L("Покупки", "Shopping"),
        // For `Category.Salary`, use the result of calling `L` with `"Зарплата"`, `"Salary"`.
        Category.Salary => L("Зарплата", "Salary"),
        // For `Category.Scholarship`, use the result of calling `L` with `"Стипендия"`, `"Scholarship"`.
        Category.Scholarship => L("Стипендия", "Scholarship"),
        // For `Category.Gift`, use the result of calling `L` with `"Подарки"`, `"Gifts"`.
        Category.Gift => L("Подарки", "Gifts"),
        // For the remaining cases, use the result of calling `L` with `"Другое"`, `"Other"`.
        _ => L("Другое", "Other")
    };

    // Text when this method is called.
    private static TextBlock Text(string text, double size = 14, FontWeight? weight = null, string? style = null, string? resource = null)
    {
        // Keep a new `TextBlock` in `block`.
        var block = new TextBlock { Text = text, FontSize = size, FontWeight = weight ?? FontWeight.Normal, TextWrapping = TextWrapping.Wrap };
        // Run this branch if `style` is not null.
        if (style is not null) block.Classes.Add(style);
        // Run this branch if `resource` is not null.
        if (resource is not null)
            // Bind the control property so it can follow the supplied value or resource.
            block.Bind(TextBlock.ForegroundProperty, new Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension(resource));
        // Return `block`.
        return block;
    }

    // Stack when this method is called.
    private static StackPanel Stack(double spacing, params Control[] children)
    {
        // Keep a new `StackPanel` in `stack`.
        var stack = new StackPanel { Spacing = spacing };
        // Use `child` for each item in `children`.
        foreach (var child in children) stack.Children.Add(child);
        // Return `stack`.
        return stack;
    }

    // Inline when this method is called.
    private static WrapPanel Inline(params Control[] children)
    {
        // Keep a new `WrapPanel` in `row`.
        var row = new WrapPanel { ItemSpacing = 8, LineSpacing = 8 };
        // Use `child` for each item in `children`.
        foreach (var child in children) row.Children.Add(child);
        // Return `row`.
        return row;
    }

    // Place when this method is called.
    private static void Place(Grid grid, Control control, int column = 0, int row = 0)
    {
        // Set the grid column for `control`.
        Grid.SetColumn(control, column);
        // Set the grid row for `control`.
        Grid.SetRow(control, row);
        // Add `control` to `grid.Children`.
        grid.Children.Add(control);
    }

    // Card when this method is called.
    private static Border Card(Control child)
    {
        // Keep a new `Border` in `border`.
        var border = new Border { Child = child };
        // Add `"card"` to `border.Classes`.
        border.Classes.Add("card");
        // Return `border`.
        return border;
    }

    // Tinted when this method is called.
    private static Border Tinted(Control child)
    {
        // Keep a new `Border` in `border`.
        var border = new Border { Child = child };
        // Add `"tinted"` to `border.Classes`.
        border.Classes.Add("tinted");
        // Return `border`.
        return border;
    }

    // Button when this method is called.
    private static Button Button(string label, Action click, string? style = null)
    {
        // Keep a new `Button` in `button`.
        var button = new Button { Content = label };
        // Run this branch if `style` is not null.
        if (style is not null) button.Classes.Add(style);
        // Register a callback for `button.Click` that runs when the event is raised.
        button.Click += (_, _) => click();
        // Return `button`.
        return button;
    }

    // Async button when this method is called.
    private Button AsyncButton(string label, Func<Task> click, string? style = null)
    {
        // Keep a new `Button` in `button`.
        var button = new Button { Content = label };
        // Run this branch if `style` is not null.
        if (style is not null) button.Classes.Add(style);
        // Register a callback for `button.Click` that runs when the event is raised.
        button.Click += async (_, _) =>
        {
            // Stop here if `pendingAction` is true.
            if (pendingAction) return;
            // Set `pendingAction` to `true`.
            pendingAction = true;
            // Set `button.IsEnabled` to `false`.
            button.IsEnabled = false;
            // Run the operation inside a try block so exceptions can be handled below.
            try { await click(); }
            // Run this cleanup whether the operation succeeds or throws an exception.
            finally
            {
                // Set `pendingAction` to `false`.
                pendingAction = false;
                // Set `button.IsEnabled` to `true`.
                button.IsEnabled = true;
            }
        };
        // Return `button`.
        return button;
    }

    // Create value of the expected type.
    private static ComboBox Choices(IEnumerable<string> names, int selected)
        // Create value of the expected type.
        => new() { ItemsSource = names.ToArray(), SelectedIndex = selected, HorizontalAlignment = HorizontalAlignment.Stretch };

    // Call `Text` with `title`, `19`, `FontWeight.SemiBold`.
    private static TextBlock Heading(string title) => Text(title, 19, FontWeight.SemiBold);

    // Ask the user to confirm an action and wait for their choice.
    private async Task<bool> ConfirmAsync(string title, string message, string action)
    {
        // Keep the result of calling `Dialog` with `title`, `430` in `dialog`.
        var dialog = Dialog(title, 430);
        // Keep the result of calling `Button` with `action`, a callback, `"primary"` in `confirm`.
        var confirm = Button(action, () => dialog.Close(true), "primary");
        // Keep the result of calling `Button` with `L("Отмена", "Cancel")`, a callback in `cancel`.
        var cancel = Button(L("Отмена", "Cancel"), () => dialog.Close(false));
        // Set `dialog.Content` to the result of calling `DialogBody` with
        // `Stack(15, Heading(title), Text(message, style: "muted"), Inline(confirm, ca…`.
        dialog.Content = DialogBody(Stack(15, Heading(title), Text(message, style: "muted"), Inline(confirm, cancel)));
        // Return the result after awaiting calling `ShowDialog` with `this`.
        return await dialog.ShowDialog<bool>(this);
    }

    // Set up a form window that opens above its owner.
    private static Window Dialog(string title, double width) =>
        // Create value of the expected type.
        new()
        {
            // Set `Title` to `title`.
            Title = title,
            // Set `Width` to `width`.
            Width = width,
            // Set `SizeToContent` to `SizeToContent.Height`.
            SizeToContent = SizeToContent.Height,
            // Set `MaxHeight` to `650`.
            MaxHeight = 650,
            // Set `CanResize` to `false`.
            CanResize = false,
            // Set `WindowStartupLocation` to `WindowStartupLocation.CenterOwner`.
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };

    // Create `ScrollViewer`.
    private static Control DialogBody(Control content) =>
        // Create `ScrollViewer`.
        new ScrollViewer { Content = new Border { Padding = new Thickness(22), Child = content } };
}
