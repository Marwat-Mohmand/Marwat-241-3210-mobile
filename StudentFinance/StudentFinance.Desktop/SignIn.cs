using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Styling;
using StudentFinance.Core;

namespace StudentFinance.Desktop;

internal sealed partial class MainWindow
{
    private void RenderSignIn(bool creating = false, string? usernameHint = null)
    {
        Title = L("Студенческий бюджет", "Student Finance");
        Application.Current!.RequestedThemeVariant = ThemeVariant.Light;
        var error = Text("", style: "warning");
        var name = new TextBox { Text = usernameHint, MaxLength = 32 };
        var password = new TextBox { PasswordChar = '●', MaxLength = 128 };
        var confirmation = new TextBox { PasswordChar = '●', MaxLength = 128 };
        var adopt = new CheckBox
        {
            Content = L("Перенести предыдущие операции и настройки",
                "Keep my previous transactions and settings"),
            IsChecked = true
        };
        if (creating)
        {
            try { adopt.IsVisible = accounts.CanAdoptLegacyLedger; }
            catch (Exception exception) when (IsFileError(exception))
            {
                adopt.IsVisible = false;
                error.Text = L("Не удалось прочитать данные аккаунтов.", "Couldn't read the account data.");
            }
        }

        void Submit()
        {
            string username = name.Text?.Trim() ?? "";
            string secret = password.Text ?? "";
            string retyped = confirmation.Text ?? "";
            if (creating && !AccountStore.IsValidUsername(username))
            {
                error.Text = L("Имя пользователя должно содержать от 3 до 32 букв, цифр, точек, дефисов или подчёркиваний.",
                    "Use 3 to 32 letters, numbers, dots, hyphens or underscores for your username.");
                return;
            }
            if (creating && !AccountStore.IsValidPassword(secret))
            {
                error.Text = L("Пароль должен содержать от 8 до 128 символов.", "Use a password of 8 to 128 characters.");
                return;
            }
            if (creating && secret != retyped)
            {
                error.Text = L("Пароли не совпадают.", "The passwords don’t match.");
                return;
            }
            try
            {
                if (creating && accounts.UsernameExists(username))
                {
                    error.Text = L("Это имя пользователя уже занято.", "That username is already taken.");
                    return;
                }
                Account? profile = creating
                    ? accounts.Create(username, secret, adopt.IsVisible && adopt.IsChecked == true,
                        new Preferences(SignInLanguage))
                    : accounts.SignIn(username, secret);
                if (profile is null)
                {
                    error.Text = L("Неверное имя пользователя или пароль.", "Incorrect username or password.");
                    return;
                }
                password.Text = "";
                confirmation.Text = "";
                OpenAccount(profile);
            }
            catch (Exception exception) when (IsFileError(exception))
            {
                error.Text = L("Не удалось открыть аккаунт. Если он открыт в другом окне, выйдите из него.",
                    "Couldn't open the account. If it’s open in another window, sign out there.");
            }
            catch (InvalidOperationException)
            {
                error.Text = L("Не удалось создать аккаунт. Проверьте имя и попробуйте ещё раз.",
                    "Couldn't create the account. Check the username and try again.");
            }
        }

        string title = creating ? L("Создать аккаунт", "Create account") : L("Вход в аккаунт", "Sign in");
        var form = Stack(12, Text(title, 28, FontWeight.Bold),
            Field(L("Имя пользователя", "Username"), name),
            Field(L("Пароль", "Password"), password));
        if (creating)
        {
            form.Children.Add(Field(L("Повторите пароль", "Confirm password"), confirmation));
            if (adopt.IsVisible) form.Children.Add(adopt);
        }
        form.Children.Add(error);
        var submit = Button(creating ? title : L("Войти", "Sign in"), Submit, "primary");
        submit.IsDefault = true;
        var switchPage = Button(creating ? L("Уже есть аккаунт?", "Already have an account?")
            : L("Создать аккаунт", "Create account"), () => RenderSignIn(!creating, name.Text));
        form.Children.Add(Inline(submit, switchPage));

        var language = Button(SignInLanguage == Language.Russian ? "English" : "Русский", () =>
        {
            SignInLanguage = SignInLanguage == Language.Russian ? Language.English : Language.Russian;
            RenderSignIn(creating, name.Text);
        });
        var intro = new Border
        {
            Padding = new Thickness(27), CornerRadius = new CornerRadius(18),
            Child = Stack(15,
                Text(Title!, 32, FontWeight.Bold, resource: "OnForest"),
                Text(L("Личный бюджет, операции и выписки в одном аккаунте.",
                    "Keep your budget, transactions and statements together."), 16, resource: "ForestMuted"))
        };
        intro.Bind(Border.BackgroundProperty, new DynamicResourceExtension("Forest"));
        var grid = new Grid { ColumnDefinitions = new("*,1.25*"), ColumnSpacing = 16, RowDefinitions = new("Auto,Auto"), RowSpacing = 12 };
        language.HorizontalAlignment = HorizontalAlignment.Right;
        Place(grid, language, column: 1);
        Place(grid, intro, row: 1);
        Place(grid, Card(Stack(9, form, Text(L("Аккаунт хранится на этом устройстве.",
            "Your account is stored on this device."), 12, style: "muted"))), column: 1, row: 1);
        Content = new Border { Padding = new Thickness(30), MaxWidth = 1000, VerticalAlignment = VerticalAlignment.Center, Child = grid };
    }

    private void SignOut()
    {
        if (pendingAction) return;
        string? username = account?.Username;
        SignInLanguage = ledger.Settings.Language;
        account = null;
        accountSession?.Dispose();
        accountSession = null;
        store = null;
        ledger = Ledger.Empty;
        notice = null;
        requiresRestore = false;
        ClearImportPreview();
        lastStatementFolder = null;
        RenderSignIn(usernameHint: username);
    }
}
