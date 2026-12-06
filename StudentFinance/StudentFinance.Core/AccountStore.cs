using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace StudentFinance.Core;

public sealed record Account(Guid Id, string Username);

public sealed class AccountStore(string directory)
{
    private const int Iterations = 600_000;
    private const int SaltBytes = 16;
    private const int HashBytes = 32;
    private const int RegistryVersion = 1;
    private readonly string root = Path.GetFullPath(directory);
    private string RegistryPath => Path.Combine(root, "accounts.json");
    private string LegacyPath => Path.Combine(root, "ledger.json");

    public bool CanAdoptLegacyLedger => File.Exists(LegacyPath) && ReadRegistry().Accounts.Length == 0;

    public LedgerStore ForAccount(Account account) =>
        new(Path.Combine(ProfileDirectory(account), "ledger.json"));

    public IDisposable AcquireSession(Account account) => OpenLock(ProfileDirectory(account), "session.lock");

    public static bool IsValidUsername(string username)
    {
        string normalized = Normalize(username);
        return normalized.Length is >= 3 and <= 32 && normalized.All(character =>
            char.IsLetterOrDigit(character) || character is '.' or '-' or '_');
    }

    public static bool IsValidPassword(string password) => password.Length is >= 8 and <= 128;

    public bool UsernameExists(string username)
    {
        string normalized = Normalize(username);
        return ReadRegistry().Accounts.Any(entry => Matches(entry, normalized));
    }

    public Account Create(string username, string password, bool adoptLegacyLedger, Preferences? initialSettings = null)
    {
        username = Normalize(username);
        if (!IsValidUsername(username))
            throw new ArgumentException("Invalid username.", nameof(username));
        if (!IsValidPassword(password))
            throw new ArgumentException("Invalid password length.", nameof(password));

        using var registryLock = OpenLock(root, "accounts.lock");
        var registry = ReadRegistry();
        if (registry.Accounts.Any(entry => Matches(entry, username)))
            throw new InvalidOperationException("The username already exists.");
        if (adoptLegacyLedger && registry.Accounts.Length != 0)
            throw new InvalidOperationException("Only the first account can adopt the previous ledger.");

        var account = new Account(Guid.NewGuid(), username);
        var salt = RandomNumberGenerator.GetBytes(SaltBytes);
        var credentials = new Credentials(account.Id, account.Username, Convert.ToHexString(salt),
            Convert.ToHexString(Derive(password, salt)));

        var initialLedger = adoptLegacyLedger
            ? new LedgerStore(LegacyPath).Load()
            : Ledger.Empty with { Settings = initialSettings ?? new Preferences() };
        ForAccount(account).Save(initialLedger);

        // Publish the account only after its existing data has been copied successfully.
        var updated = registry with { Accounts = [.. registry.Accounts, credentials] };
        AtomicFile.Write(RegistryPath, output => JsonSerializer.Serialize(output, updated));
        return account;
    }

    public Account? SignIn(string username, string password)
    {
        username = Normalize(username);
        if (!IsValidUsername(username) || !IsValidPassword(password)) return null;
        var entry = ReadRegistry().Accounts.FirstOrDefault(entry => Matches(entry, username));
        if (entry is null) return null;
        byte[] expected = Convert.FromHexString(entry.Hash);
        byte[] actual = Derive(password, Convert.FromHexString(entry.Salt));
        return CryptographicOperations.FixedTimeEquals(actual, expected) ? new Account(entry.Id, entry.Username) : null;
    }

    private Registry ReadRegistry()
    {
        try
        {
            using var input = File.OpenRead(RegistryPath);
            var registry = JsonSerializer.Deserialize<Registry>(input);
            if (registry is not { Version: RegistryVersion, Accounts: not null })
                throw new InvalidDataException("Invalid account registry.");
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var identifiers = new HashSet<Guid>();
            foreach (var entry in registry.Accounts)
            {
                if (entry is null || entry.Id == Guid.Empty || !identifiers.Add(entry.Id)
                    || entry.Username is null || !IsValidUsername(entry.Username) || !names.Add(entry.Username)
                    || !IsHex(entry.Salt, SaltBytes) || !IsHex(entry.Hash, HashBytes))
                    throw new InvalidDataException("Invalid account entry.");
            }
            return registry;
        }
        catch (FileNotFoundException) { return new Registry(RegistryVersion, []); }
        catch (DirectoryNotFoundException) { return new Registry(RegistryVersion, []); }
    }

    private static bool IsHex(string? value, int bytes) => value?.Length == bytes * 2 && value.All(Uri.IsHexDigit);
    private string ProfileDirectory(Account account) => Path.Combine(root, "profiles", account.Id.ToString("N"));

    private static FileStream OpenLock(string directory, string name)
    {
        Directory.CreateDirectory(directory);
        return new FileStream(Path.Combine(directory, name), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
    }

    private static bool Matches(Credentials entry, string name) => entry.Username.Equals(name, StringComparison.OrdinalIgnoreCase);
    private static string Normalize(string username) => username.Trim().Normalize(NormalizationForm.FormKC);
    private static byte[] Derive(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashBytes);

    private sealed record Credentials(Guid Id, string Username, string Salt, string Hash);
    private sealed record Registry(int Version, Credentials[] Accounts);
}
