// Import Avalonia’s base application, properties, and layout types.
using Avalonia;
// Import UI controls such as windows, buttons, and text inputs.
using Avalonia.Controls;
// Import alignment values used to place controls inside a layout.
using Avalonia.Layout;
// Import the extension used to bind theme resources to controls.
using Avalonia.Markup.Xaml.MarkupExtensions;
// Import drawing, color, and typography types for the UI.
using Avalonia.Media;
// Import theme variants and styling types for the interface.
using Avalonia.Styling;
// Import the finance models and services for transactions, accounts, and files.
using StudentFinance.Core;

// Put this file’s types in the StudentFinance.Desktop namespace.
namespace StudentFinance.Desktop;

// Add the local account creation, sign-in, and sign-out screens to the window.
internal sealed partial class MainWindow
{
    // Build the sign-in or account-creation form in the chosen language.
    private void RenderSignIn(bool creating = false, string? usernameHint = null)
    {
        // Set `Title` to the result of calling `L` with `"Студенческий бюджет"`, `"Student Finance"`.
        Title = L("Студенческий бюджет", "Student Finance");
        // Set `Application.Current!.RequestedThemeVariant` to `ThemeVariant.Light`.
        Application.Current!.RequestedThemeVariant = ThemeVariant.Light;
        // Keep the result of calling `Text` with `""`, `"warning"` in `error`.
        var error = Text("", style: "warning");
        // Keep a new `TextBox` in `name`.
        var name = new TextBox { Text = usernameHint, MaxLength = 32 };
        // Keep a new `TextBox` in `password`.
        var password = new TextBox { PasswordChar = '●', MaxLength = 128 };
        // Keep a new `TextBox` in `confirmation`.
        var confirmation = new TextBox { PasswordChar = '●', MaxLength = 128 };
        // Keep a new `CheckBox` in `adopt`.
        var adopt = new CheckBox
        {
            // Set `Content` to the result of calling `L` with `"Перенести предыдущие операции и настройки"`,
            // `"Keep my previous transactions and settings"`.
            Content = L("Перенести предыдущие операции и настройки",
                // Supply this text to the surrounding call or data entry.
                "Keep my previous transactions and settings"),
            // Set `IsChecked` to `true`.
            IsChecked = true
        };
        // Run this branch if `creating` is true.
        if (creating)
        {
            // Run the operation inside a try block so exceptions can be handled below.
            try { adopt.IsVisible = accounts.CanAdoptLegacyLedger; }
            // Handle Exception when `IsFileError` returns true.
            catch (Exception exception) when (IsFileError(exception))
            {
                // Set `adopt.IsVisible` to `false`.
                adopt.IsVisible = false;
                // Set `error.Text` to the result of calling `L` with `"Не удалось прочитать данные аккаунтов."`,
                // `"Couldn't read the account data."`.
                error.Text = L("Не удалось прочитать данные аккаунтов.", "Couldn't read the account data.");
            }
        }

        // Validate the form, then create an account or check the supplied credentials.
        void Submit()
        {
            // Keep `name.Text?.Trim()`, falling back to an empty string if it is null in `username`.
            string username = name.Text?.Trim() ?? "";
            // Read the password from the masked input for validation.
            string secret = password.Text ?? "";
            // Keep `confirmation.Text`, falling back to an empty string if it is null in `retyped`.
            string retyped = confirmation.Text ?? "";
            // Run this branch if `creating` is true and `IsValidUsername` returns false.
            if (creating && !AccountStore.IsValidUsername(username))
            {
                // Set `error.Text` to the result of calling `L` with
                // `"Имя пользователя должно содержать от 3 до 32 букв, цифр, точек, дефисов ил…`,
                // `"Use 3 to 32 letters, numbers, dots, hyphens or underscores for your userna…`.
                error.Text = L("Имя пользователя должно содержать от 3 до 32 букв, цифр, точек, дефисов или подчёркиваний.",
                    // Supply this text to the surrounding call or data entry.
                    "Use 3 to 32 letters, numbers, dots, hyphens or underscores for your username.");
                // Leave this method because `creating` is true and `IsValidUsername` returns false.
                return;
            }
            // Run this branch if `creating` is true and `IsValidPassword` returns false.
            if (creating && !AccountStore.IsValidPassword(secret))
            {
                // Set `error.Text` to the result of calling `L` with `"Пароль должен содержать от 8 до 128 символов."`,
                // `"Use a password of 8 to 128 characters."`.
                error.Text = L("Пароль должен содержать от 8 до 128 символов.", "Use a password of 8 to 128 characters.");
                // Leave this method because `creating` is true and `IsValidPassword` returns false.
                return;
            }
            // Run this branch if `creating` is true and `secret` differs from `retyped`.
            if (creating && secret != retyped)
            {
                // Set `error.Text` to the result of calling `L` with `"Пароли не совпадают."`,
                // `"The passwords don’t match."`.
                error.Text = L("Пароли не совпадают.", "The passwords don’t match.");
                // Leave this method because `creating` is true and `secret` differs from `retyped`.
                return;
            }
            // Run the operation inside a try block so exceptions can be handled below.
            try
            {
                // Run this branch if `creating` is true and `UsernameExists` returns true.
                if (creating && accounts.UsernameExists(username))
                {
                    // Set `error.Text` to the result of calling `L` with `"Это имя пользователя уже занято."`,
                    // `"That username is already taken."`.
                    error.Text = L("Это имя пользователя уже занято.", "That username is already taken.");
                    // Leave this method because `creating` is true and `UsernameExists` returns true.
                    return;
                }
                // Keep the result of calling `Create` with `username`, `secret`,
                // `adopt.IsVisible && adopt.IsChecked == true` and the remaining inputs or the result of calling `SignIn`
                // with `username`, `secret` based on the condition in `profile`.
                Account? profile = creating
                    // Use the result of calling `Create` with `username`, `secret`,
                    // `adopt.IsVisible && adopt.IsChecked == true` and the remaining inputs when the condition is true.
                    ? accounts.Create(username, secret, adopt.IsVisible && adopt.IsChecked == true,
                        // Supply a new `Preferences` using `SignInLanguage` as part of the surrounding call or data.
                        new Preferences(SignInLanguage))
                    // Use the result of calling `SignIn` with `username`, `secret` when the condition is false.
                    : accounts.SignIn(username, secret);
                // Run this branch if `profile` is null.
                if (profile is null)
                {
                    // Set `error.Text` to the result of calling `L` with `"Неверное имя пользователя или пароль."`,
                    // `"Incorrect username or password."`.
                    error.Text = L("Неверное имя пользователя или пароль.", "Incorrect username or password.");
                    // Leave this method because `profile` is null.
                    return;
                }
                // Set `password.Text` to an empty string.
                password.Text = "";
                // Set `confirmation.Text` to an empty string.
                confirmation.Text = "";
                // Call `OpenAccount` with `profile`.
                OpenAccount(profile);
            }
            // Handle Exception when `IsFileError` returns true.
            catch (Exception exception) when (IsFileError(exception))
            {
                // Set `error.Text` to the result of calling `L` with
                // `"Не удалось открыть аккаунт. Если он открыт в другом окне, выйдите из него."`,
                // `"Couldn't open the account. If it’s open in another window, sign out there."`.
                error.Text = L("Не удалось открыть аккаунт. Если он открыт в другом окне, выйдите из него.",
                    // Supply this text to the surrounding call or data entry.
                    "Couldn't open the account. If it’s open in another window, sign out there.");
            }
            // Handle InvalidOperationException.
            catch (InvalidOperationException)
            {
                // Set `error.Text` to the result of calling `L` with
                // `"Не удалось создать аккаунт. Проверьте имя и попробуйте ещё раз."`,
                // `"Couldn't create the account. Check the username and try again."`.
                error.Text = L("Не удалось создать аккаунт. Проверьте имя и попробуйте ещё раз.",
                    // Supply this text to the surrounding call or data entry.
                    "Couldn't create the account. Check the username and try again.");
            }
        }

        // Keep the result of calling `L` with `"Создать аккаунт"`, `"Create account"` or the result of calling `L` with
        // `"Вход в аккаунт"`, `"Sign in"` based on the condition in `title`.
        string title = creating ? L("Создать аккаунт", "Create account") : L("Вход в аккаунт", "Sign in");
        // Keep the result of calling `Stack` with `12`, `Text(title, 28, FontWeight.Bold)`,
        // `Field(L("Имя пользователя", "Username"), name)` and the remaining inputs in `form`.
        var form = Stack(12, Text(title, 28, FontWeight.Bold),
            // Call `Field` with `L("Имя пользователя", "Username")`, `name`.
            Field(L("Имя пользователя", "Username"), name),
            // Call `Field` with `L("Пароль", "Password")`, `password`.
            Field(L("Пароль", "Password"), password));
        // Run this branch if `creating` is true.
        if (creating)
        {
            // Add the result of calling `Field` with `L("Повторите пароль", "Confirm password")`, `confirmation` to
            // `form.Children`.
            form.Children.Add(Field(L("Повторите пароль", "Confirm password"), confirmation));
            // Run this branch if `adopt.IsVisible` is true.
            if (adopt.IsVisible) form.Children.Add(adopt);
        }
        // Add `error` to `form.Children`.
        form.Children.Add(error);
        // Keep the result of calling `Button` with `creating ? title : L("Войти", "Sign in")`, `Submit`, `"primary"` in
        // `submit`.
        var submit = Button(creating ? title : L("Войти", "Sign in"), Submit, "primary");
        // Set `submit.IsDefault` to `true`.
        submit.IsDefault = true;
        // Keep the result of calling `Button` with
        // `creating ? L("Уже есть аккаунт?", "Already have an account?") : L("Создать …`, a callback in `switchPage`.
        var switchPage = Button(creating ? L("Уже есть аккаунт?", "Already have an account?")
            // Use the result of calling `L` with `"Создать аккаунт"`, `"Create account"` when the condition is false.
            : L("Создать аккаунт", "Create account"), () => RenderSignIn(!creating, name.Text));
        // Add the result of calling `Inline` with `submit`, `switchPage` to `form.Children`.
        form.Children.Add(Inline(submit, switchPage));

        // Keep the result of calling `Button` with `SignInLanguage == Language.Russian ? "English" : "Русский"`, a callback
        // in `language`.
        var language = Button(SignInLanguage == Language.Russian ? "English" : "Русский", () =>
        {
            // Set `SignInLanguage` to `Language.English` or `Language.Russian` based on the condition.
            SignInLanguage = SignInLanguage == Language.Russian ? Language.English : Language.Russian;
            // Call `RenderSignIn` with `creating`, `name.Text`.
            RenderSignIn(creating, name.Text);
        });
        // Keep a new `Border` in `intro`.
        var intro = new Border
        {
            // Set `Padding` to a new `Thickness` using `27`.
            Padding = new Thickness(27), CornerRadius = new CornerRadius(18),
            // Set `Child` to the result of calling `Stack` with `15`,
            // `Text(Title!, 32, FontWeight.Bold, resource: "OnForest")`,
            // `Text(L("Личный бюджет, операции и выписки в одном аккаунте.", "Keep your bu…`.
            Child = Stack(15,
                // Call `Text` with `Title!`, `32`, `FontWeight.Bold` and the remaining inputs.
                Text(Title!, 32, FontWeight.Bold, resource: "OnForest"),
                // Call `Text` with `L("Личный бюджет, операции и выписки в одном аккаунте.", "Keep your budget,…`, `16`,
                // `"ForestMuted"`.
                Text(L("Личный бюджет, операции и выписки в одном аккаунте.",
                    // Supply this text to the surrounding call or data entry.
                    "Keep your budget, transactions and statements together."), 16, resource: "ForestMuted"))
        };
        // Bind the control property so it can follow the supplied value or resource.
        intro.Bind(Border.BackgroundProperty, new DynamicResourceExtension("Forest"));
        // Keep a new `Grid` in `grid`.
        var grid = new Grid { ColumnDefinitions = new("*,1.25*"), ColumnSpacing = 16, RowDefinitions = new("Auto,Auto"), RowSpacing = 12 };
        // Set `language.HorizontalAlignment` to `HorizontalAlignment.Right`.
        language.HorizontalAlignment = HorizontalAlignment.Right;
        // Place `language` in `grid`.
        Place(grid, language, column: 1);
        // Place `intro` in `grid`.
        Place(grid, intro, row: 1);
        // Place the result of calling `Card` with
        // `Stack(9, form, Text(L("Аккаунт хранится на этом устройстве.", "Your account…` in `grid`.
        Place(grid, Card(Stack(9, form, Text(L("Аккаунт хранится на этом устройстве.",
            // Supply this text to the surrounding call or data entry.
            "Your account is stored on this device."), 12, style: "muted"))), column: 1, row: 1);
        // Set `Content` to a new `Border`.
        Content = new Border { Padding = new Thickness(30), MaxWidth = 1000, VerticalAlignment = VerticalAlignment.Center, Child = grid };
    }

    // Release this account’s session and return to the sign-in form.
    private void SignOut()
    {
        // Stop here if `pendingAction` is true.
        if (pendingAction) return;
        // Keep `account?.Username` in `username`.
        string? username = account?.Username;
        // Set `SignInLanguage` to `ledger.Settings.Language`.
        SignInLanguage = ledger.Settings.Language;
        // Set `account` to null.
        account = null;
        // Use `accountSession?.Dispose()`.
        accountSession?.Dispose();
        // Set `accountSession` to null.
        accountSession = null;
        // Set `store` to null.
        store = null;
        // Set `ledger` to `Ledger.Empty`.
        ledger = Ledger.Empty;
        // Set `notice` to null.
        notice = null;
        // Set `requiresRestore` to `false`.
        requiresRestore = false;
        // Call `ClearImportPreview`.
        ClearImportPreview();
        // Set `lastStatementFolder` to null.
        lastStatementFolder = null;
        // Call `RenderSignIn` with `username`.
        RenderSignIn(usernameHint: username);
    }
}
