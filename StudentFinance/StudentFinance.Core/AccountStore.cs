// Import cryptographic tools for hashing, password derivation, or secure random bytes.
using System.Security.Cryptography;
// Import tools for building text and converting it between bytes and characters.
using System.Text;
// Import the JSON serializer or JSON error types used by the app.
using System.Text.Json;

// Put this file’s types in the StudentFinance.Core namespace.
namespace StudentFinance.Core;

// Group the account data into a record whose constructor parameters become properties.
public sealed record Account(Guid Id, string Username);

// Manage local accounts and keep each account’s ledger in its own folder.
public sealed class AccountStore(string directory)
{
    // Use `600_000` as the fixed value for iterations.
    private const int Iterations = 600_000;
    // Use `16` as the fixed value for salt bytes.
    private const int SaltBytes = 16;
    // Use `32` as the fixed value for hash bytes.
    private const int HashBytes = 32;
    // Use `1` as the fixed value for registry version.
    private const int RegistryVersion = 1;
    // Keep the result of calling `GetFullPath` with `directory` in `root` for this class to reuse.
    private readonly string root = Path.GetFullPath(directory);
    // Expose the result of calling `Combine` with `root`, `"accounts.json"` through `RegistryPath`.
    private string RegistryPath => Path.Combine(root, "accounts.json");
    // Expose the result of calling `Combine` with `root`, `"ledger.json"` through `LegacyPath`.
    private string LegacyPath => Path.Combine(root, "ledger.json");

    // Expose `File.Exists(LegacyPath) && ReadRegistry().Accounts.Length == 0` through `CanAdoptLegacyLedger`.
    public bool CanAdoptLegacyLedger => File.Exists(LegacyPath) && ReadRegistry().Accounts.Length == 0;

    // Create value of the expected type.
    public LedgerStore ForAccount(Account account) =>
        // Create value of the expected type.
        new(Path.Combine(ProfileDirectory(account), "ledger.json"));

    // Call `OpenLock` with `ProfileDirectory(account)`, `"session.lock"`.
    public IDisposable AcquireSession(Account account) => OpenLock(ProfileDirectory(account), "session.lock");

    // Is valid username when this method is called.
    public static bool IsValidUsername(string username)
    {
        // Keep the result of calling `Normalize` with `username` in `normalized`.
        string normalized = Normalize(username);
        // Return `normalized.Length is >= 3 and <= 32 && normalized.All(character => char.IsL…`.
        return normalized.Length is >= 3 and <= 32 && normalized.All(character =>
            // Call `IsLetterOrDigit` with `character`.
            char.IsLetterOrDigit(character) || character is '.' or '-' or '_');
    }

    // Use `password.Length is >= 8 and <= 128`.
    public static bool IsValidPassword(string password) => password.Length is >= 8 and <= 128;

    // Username exists when this method is called.
    public bool UsernameExists(string username)
    {
        // Keep the result of calling `Normalize` with `username` in `normalized`.
        string normalized = Normalize(username);
        // Return the result of calling `Any` with a callback.
        return ReadRegistry().Accounts.Any(entry => Matches(entry, normalized));
    }

    // Create the first or next account, hash its password, and write its starting ledger.
    public Account Create(string username, string password, bool adoptLegacyLedger, Preferences? initialSettings = null)
    {
        // Set `username` to the result of calling `Normalize` with `username`.
        username = Normalize(username);
        // Reject the input if `IsValidUsername` returns false.
        if (!IsValidUsername(username))
            // Signal the problem by throwing a new `ArgumentException`.
            throw new ArgumentException("Invalid username.", nameof(username));
        // Reject the input if `IsValidPassword` returns false.
        if (!IsValidPassword(password))
            // Signal the problem by throwing a new `ArgumentException`.
            throw new ArgumentException("Invalid password length.", nameof(password));

        // Use `registryLock` for the result of calling `OpenLock` with `root`, `"accounts.lock"` and dispose of it when the
        // scope ends.
        using var registryLock = OpenLock(root, "accounts.lock");
        // Keep the result of calling `ReadRegistry` in `registry`.
        var registry = ReadRegistry();
        // Reject the input if `Any` returns true.
        if (registry.Accounts.Any(entry => Matches(entry, username)))
            // Signal the problem by throwing a new `InvalidOperationException` using `"The username already exists."`.
            throw new InvalidOperationException("The username already exists.");
        // Reject the input if `adoptLegacyLedger` is true and `registry.Accounts.Length` differs from `0`.
        if (adoptLegacyLedger && registry.Accounts.Length != 0)
            // Signal the problem by throwing a new `InvalidOperationException` using
            // `"Only the first account can adopt the previous ledger."`.
            throw new InvalidOperationException("Only the first account can adopt the previous ledger.");

        // Keep a new `Account` in `account`.
        var account = new Account(Guid.NewGuid(), username);
        // Generate a random salt for this account before deriving the password hash.
        var salt = RandomNumberGenerator.GetBytes(SaltBytes);
        // Keep a new `Credentials` in `credentials`.
        var credentials = new Credentials(account.Id, account.Username, Convert.ToHexString(salt),
            // Call `ToHexString` with `Derive(password, salt)`.
            Convert.ToHexString(Derive(password, salt)));

        // Keep the result of calling `Load` or `Ledger.Empty with { Settings = initialSettings ?? new Preferences() }` based
        // on the condition in `initialLedger`.
        var initialLedger = adoptLegacyLedger
            // Use the result of calling `Load` when the condition is true.
            ? new LedgerStore(LegacyPath).Load()
            // Use `Ledger.Empty with { Settings = initialSettings ?? new Preferences() }` when the condition is false.
            : Ledger.Empty with { Settings = initialSettings ?? new Preferences() };
        // Call `Save` with `initialLedger`.
        ForAccount(account).Save(initialLedger);

        // Publish the account only after its existing data has been copied successfully.
        var updated = registry with { Accounts = [.. registry.Accounts, credentials] };
        // Write `RegistryPath` through `AtomicFile`.
        AtomicFile.Write(RegistryPath, output => JsonSerializer.Serialize(output, updated));
        // Return `account`.
        return account;
    }

    // Look up the username and verify the submitted password against the stored hash.
    public Account? SignIn(string username, string password)
    {
        // Set `username` to the result of calling `Normalize` with `username`.
        username = Normalize(username);
        // If `IsValidUsername` returns false or `IsValidPassword` returns false, return null.
        if (!IsValidUsername(username) || !IsValidPassword(password)) return null;
        // Keep the result of calling `FirstOrDefault` with a callback in `entry`.
        var entry = ReadRegistry().Accounts.FirstOrDefault(entry => Matches(entry, username));
        // If `entry` is null, return null.
        if (entry is null) return null;
        // Decode the account’s saved hash from its hexadecimal representation.
        byte[] expected = Convert.FromHexString(entry.Hash);
        // Derive a hash from the password the user supplied and the account’s saved salt.
        byte[] actual = Derive(password, Convert.FromHexString(entry.Salt));
        // Compare the derived password hash with the stored hash and return the account only when the hashes match.
        return CryptographicOperations.FixedTimeEquals(actual, expected) ? new Account(entry.Id, entry.Username) : null;
    }

    // Read the account index and reject missing fields, duplicate accounts, or damaged hashes.
    private Registry ReadRegistry()
    {
        // Try to read the saved file and handle the cases where it is unavailable.
        try
        {
            // Use `input` for the result of calling `OpenRead` with `RegistryPath` and dispose of it when the scope ends.
            using var input = File.OpenRead(RegistryPath);
            // Keep the result of calling `Deserialize` with `input` in `registry`.
            var registry = JsonSerializer.Deserialize<Registry>(input);
            // Reject the input if `registry` matches `not { Version: RegistryVersion, Accounts: not null }`.
            if (registry is not { Version: RegistryVersion, Accounts: not null })
                // Signal the problem by throwing a new `InvalidDataException` using `"Invalid account registry."`.
                throw new InvalidDataException("Invalid account registry.");
            // Keep a new `HashSet<string>` using `StringComparer.OrdinalIgnoreCase` in `names`.
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            // Keep a new `HashSet<Guid>` in `identifiers`.
            var identifiers = new HashSet<Guid>();
            // Use `entry` for each item in `registry.Accounts`.
            foreach (var entry in registry.Accounts)
            {
                // Reject the input if `entry` is null or `entry.Id` equals `Guid.Empty` or `Add` returns false or
                // `entry.Username` is null or `IsValidUsername` returns false or `Add` returns false or `IsHex` returns
                // false or `IsHex` returns false.
                if (entry is null || entry.Id == Guid.Empty || !identifiers.Add(entry.Id)
                    // Also match when `entry.Username` is null.
                    || entry.Username is null || !IsValidUsername(entry.Username) || !names.Add(entry.Username)
                    // Also match when `IsHex` returns false.
                    || !IsHex(entry.Salt, SaltBytes) || !IsHex(entry.Hash, HashBytes))
                    // Signal the problem by throwing a new `InvalidDataException` using `"Invalid account entry."`.
                    throw new InvalidDataException("Invalid account entry.");
            }
            // Return `registry`.
            return registry;
        }
        // Use the described fallback when there is no saved file to open.
        catch (FileNotFoundException) { return new Registry(RegistryVersion, []); }
        // Use the described fallback when the save folder does not exist yet.
        catch (DirectoryNotFoundException) { return new Registry(RegistryVersion, []); }
    }

    // Check whether `value?.Length` equals `bytes` multiplied by `2` and `All` returns true.
    private static bool IsHex(string? value, int bytes) => value?.Length == bytes * 2 && value.All(Uri.IsHexDigit);
    // Call `Combine` with `root`, `"profiles"`, `account.Id.ToString("N")`.
    private string ProfileDirectory(Account account) => Path.Combine(root, "profiles", account.Id.ToString("N"));

    // Hold an exclusive file handle so another window cannot use the same local resource simultaneously.
    private static FileStream OpenLock(string directory, string name)
    {
        // Ensure the destination directory exists.
        Directory.CreateDirectory(directory);
        // Return a new `FileStream`.
        return new FileStream(Path.Combine(directory, name), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
    }

    // Call `Equals` with `name`, `StringComparison.OrdinalIgnoreCase`.
    private static bool Matches(Credentials entry, string name) => entry.Username.Equals(name, StringComparison.OrdinalIgnoreCase);
    // Normalize the text so equivalent input can be compared consistently.
    private static string Normalize(string username) => username.Trim().Normalize(NormalizationForm.FormKC);
    // Use PBKDF2 to derive a fixed-length hash from the password and account salt.
    private static byte[] Derive(string password, byte[] salt) =>
        // Call `Pbkdf2` with `password`, `salt`, `Iterations` and the remaining inputs.
        Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashBytes);

    // Store only the account details, salt, and password hash needed for sign-in.
    private sealed record Credentials(Guid Id, string Username, string Salt, string Hash);
    // Wrap the local credential list with a version for loading and validation.
    private sealed record Registry(int Version, Credentials[] Accounts);
}
