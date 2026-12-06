using System.Globalization;
using System.Text.Json;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using StudentFinance.Core;

namespace StudentFinance.Desktop;

internal sealed partial class MainWindow : Window
{
    private enum Page { Overview, Transactions, Budget, Import, Settings }

    private readonly AccountStore accounts;
    private Account? account;
    private LedgerStore? store;
    private IDisposable? accountSession;
    private Ledger ledger = Ledger.Empty;
    private Page page;
    private DateOnly month = Ledger.MonthOf(DateOnly.FromDateTime(DateTime.Today));
    private string? notice;
    private bool noticeIsError;
    private bool requiresRestore;
    private int transactionPage;
    private Direction? transactionFilter;
    private bool pendingAction;
    private Language SignInLanguage { get; set; } =
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru" ? Language.Russian : Language.English;

    private Language CurrentLanguage => account is null ? SignInLanguage : ledger.Settings.Language;
    private CultureInfo Culture => CultureInfo.GetCultureInfo(CurrentLanguage == Language.Russian ? "ru-RU" : "en-GB");
    private string L(string russian, string english) => CurrentLanguage == Language.Russian ? russian : english;
    private string Money(decimal amount) => $"{amount.ToString("N2", Culture)} ₽";

    public MainWindow(AccountStore accounts)
    {
        this.accounts = accounts;
        Width = 1190;
        Height = 704;
        MinWidth = 850;
        MinHeight = 600;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Closed += (_, _) => accountSession?.Dispose();
        RenderSignIn();
    }

    private void OpenAccount(Account signedIn)
    {
        accountSession = accounts.AcquireSession(signedIn);
        account = signedIn;
        var activeStore = accounts.ForAccount(signedIn);
        store = activeStore;
        requiresRestore = false;
        ledger = Ledger.Empty with { Settings = new Preferences(SignInLanguage) };
        try { ledger = activeStore.Load(); }
        catch (Exception exception) when (IsFileError(exception))
        {
            requiresRestore = true;
        }
        month = Ledger.MonthOf(DateOnly.FromDateTime(DateTime.Today));
        transactionPage = 0;
        transactionFilter = null;
        Navigate(Page.Overview);
    }

    private void Navigate(Page destination)
    {
        if (pendingAction) return;
        if (page == Page.Import && destination != Page.Import)
        {
            ClearImportPreview();
        }
        page = destination;
        notice = null;
        Render();
    }

    private void GoToMonth(DateOnly destination)
    {
        if (pendingAction || !Ledger.SupportsDate(destination)) return;
        month = Ledger.MonthOf(destination);
        transactionPage = 0;
        notice = null;
        Render();
    }

    private bool Commit(Ledger next, bool restore = false)
    {
        if (store is null) return false;
        if (requiresRestore && !restore)
        {
            Feedback(L("Откройте настройки и восстановите данные из резервной копии.",
                "Open Settings and restore your data from a backup."), error: true);
            return false;
        }
        try
        {
            store.Save(next);
            ledger = next;
            requiresRestore = false;
            return true;
        }
        catch (Exception exception) when (IsFileError(exception))
        {
            Feedback(L("Не удалось сохранить данные. Проверьте доступ к папке приложения.",
                "Couldn't save the data. Check access to the app's data folder."), error: true);
            return false;
        }
    }

    private static bool IsFileError(Exception exception) =>
        exception is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or NotSupportedException;

    private void Feedback(string message, bool error = false)
    {
        notice = message;
        noticeIsError = error;
        Render();
    }

    private void Render()
    {
        Title = L("Студенческий бюджет", "Student Finance");
        Application.Current!.RequestedThemeVariant = ledger.Settings.Appearance == Appearance.Dark
            ? ThemeVariant.Dark
            : ThemeVariant.Light;

        var body = Stack(19);
        body.Margin = new Thickness(30, 26, 30, 30);
        body.MaxWidth = 1240;
        body.Children.Add(Header());
        if (requiresRestore)
            body.Children.Add(Tinted(Text(L("Данные на диске не открылись. Восстановите резервную копию в настройках.",
                "The saved data couldn't be opened. Restore a backup in Settings."), style: "warning")));
        if (notice is not null)
        {
            var status = Text(notice, style: noticeIsError ? "warning" : "positive");
            AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
            body.Children.Add(Tinted(status));
        }

        body.Children.Add(page switch
        {
            Page.Transactions => TransactionsPage(),
            Page.Budget => BudgetPage(),
            Page.Import => ImportPage(),
            Page.Settings => SettingsPage(),
            _ => OverviewPage()
        });

        var shell = new Grid { ColumnDefinitions = new("214,*") };
        Place(shell, Sidebar(), 0);
        Place(shell, new ScrollViewer
        {
            Content = body,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        }, 1);
        Content = shell;
    }

    private Control Sidebar()
    {
        var brand = Text(L("Студенческий\nбюджет", "Student\nFinance"), 24, FontWeight.Bold, resource: "OnForest");
        var nav = Stack(6);
        nav.Margin = new Thickness(0, 25, 0, 0);
        foreach (var destination in Enum.GetValues<Page>())
        {
            var button = Button(PageName(destination), () => Navigate(destination), "nav");
            if (destination == page) button.Classes.Add("selected");
            nav.Children.Add(button);
        }
        var accountFooter = Stack(7,
            Text(account!.Username, 14, FontWeight.SemiBold, resource: "OnForest"),
            Button(L("Выйти", "Sign out"), SignOut, "nav"));
        var layout = new Grid { RowDefinitions = new("Auto,*,Auto") };
        Place(layout, brand, row: 0);
        Place(layout, nav, row: 1);
        Place(layout, accountFooter, row: 2);
        var sidebar = new Border { Padding = new Thickness(17, 26), Child = layout };
        sidebar.Bind(Border.BackgroundProperty, new Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("Forest"));
        return sidebar;
    }

    private string PageName(Page destination) => destination switch
    {
        Page.Transactions => L("Операции", "Transactions"),
        Page.Budget => L("Бюджет", "Budget"),
        Page.Import => L("Импорт выписки", "Import statement"),
        Page.Settings => L("Настройки", "Settings"),
        _ => L("Обзор", "Overview")
    };

    private Control Header()
    {
        var header = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 12 };
        Place(header, Text(PageName(page), 32, FontWeight.Bold));
        if (page is Page.Overview or Page.Transactions or Page.Budget)
        {
            var previous = Button("‹", () => GoToMonth(month.AddMonths(-1)));
            var next = Button("›", () => GoToMonth(month.AddMonths(1)));
            previous.IsEnabled = month > new DateOnly(1900, 1, 1);
            next.IsEnabled = month < new DateOnly(9998, 12, 1);
            AutomationProperties.SetName(previous, L("Предыдущий месяц", "Previous month"));
            AutomationProperties.SetName(next, L("Следующий месяц", "Next month"));
            var label = Text(Culture.TextInfo.ToTitleCase(month.ToString("MMMM yyyy", Culture)), 14, FontWeight.SemiBold);
            label.VerticalAlignment = VerticalAlignment.Center;
            Place(header, Inline(previous, label, next), 1);
        }
        return header;
    }

    private string Label(Direction direction) => direction == Direction.Income
        ? L("Доход", "Income") : L("Расход", "Expense");

    private string Label(Category category) => category switch
    {
        Category.Food => L("Еда", "Food"),
        Category.Transport => L("Транспорт", "Transport"),
        Category.Education => L("Учёба", "Education"),
        Category.Housing => L("Жильё", "Housing"),
        Category.Leisure => L("Досуг", "Leisure"),
        Category.Health => L("Здоровье", "Health"),
        Category.Shopping => L("Покупки", "Shopping"),
        Category.Salary => L("Зарплата", "Salary"),
        Category.Scholarship => L("Стипендия", "Scholarship"),
        Category.Gift => L("Подарки", "Gifts"),
        _ => L("Другое", "Other")
    };

    private static TextBlock Text(string text, double size = 14, FontWeight? weight = null, string? style = null, string? resource = null)
    {
        var block = new TextBlock { Text = text, FontSize = size, FontWeight = weight ?? FontWeight.Normal, TextWrapping = TextWrapping.Wrap };
        if (style is not null) block.Classes.Add(style);
        if (resource is not null)
            block.Bind(TextBlock.ForegroundProperty, new Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension(resource));
        return block;
    }

    private static StackPanel Stack(double spacing, params Control[] children)
    {
        var stack = new StackPanel { Spacing = spacing };
        foreach (var child in children) stack.Children.Add(child);
        return stack;
    }

    private static WrapPanel Inline(params Control[] children)
    {
        var row = new WrapPanel { ItemSpacing = 8, LineSpacing = 8 };
        foreach (var child in children) row.Children.Add(child);
        return row;
    }

    private static void Place(Grid grid, Control control, int column = 0, int row = 0)
    {
        Grid.SetColumn(control, column);
        Grid.SetRow(control, row);
        grid.Children.Add(control);
    }

    private static Border Card(Control child)
    {
        var border = new Border { Child = child };
        border.Classes.Add("card");
        return border;
    }

    private static Border Tinted(Control child)
    {
        var border = new Border { Child = child };
        border.Classes.Add("tinted");
        return border;
    }

    private static Button Button(string label, Action click, string? style = null)
    {
        var button = new Button { Content = label };
        if (style is not null) button.Classes.Add(style);
        button.Click += (_, _) => click();
        return button;
    }

    private Button AsyncButton(string label, Func<Task> click, string? style = null)
    {
        var button = new Button { Content = label };
        if (style is not null) button.Classes.Add(style);
        button.Click += async (_, _) =>
        {
            if (pendingAction) return;
            pendingAction = true;
            button.IsEnabled = false;
            try { await click(); }
            finally
            {
                pendingAction = false;
                button.IsEnabled = true;
            }
        };
        return button;
    }

    private static ComboBox Choices(IEnumerable<string> names, int selected)
        => new() { ItemsSource = names.ToArray(), SelectedIndex = selected, HorizontalAlignment = HorizontalAlignment.Stretch };

    private static TextBlock Heading(string title) => Text(title, 19, FontWeight.SemiBold);

    private async Task<bool> ConfirmAsync(string title, string message, string action)
    {
        var dialog = Dialog(title, 430);
        var confirm = Button(action, () => dialog.Close(true), "primary");
        var cancel = Button(L("Отмена", "Cancel"), () => dialog.Close(false));
        dialog.Content = DialogBody(Stack(15, Heading(title), Text(message, style: "muted"), Inline(confirm, cancel)));
        return await dialog.ShowDialog<bool>(this);
    }

    private static Window Dialog(string title, double width) =>
        new()
        {
            Title = title,
            Width = width,
            SizeToContent = SizeToContent.Height,
            MaxHeight = 650,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };

    private static Control DialogBody(Control content) =>
        new ScrollViewer { Content = new Border { Padding = new Thickness(22), Child = content } };
}
