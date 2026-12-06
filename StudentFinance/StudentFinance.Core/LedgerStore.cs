using System.Text.Json;
using System.Text.Json.Serialization;

namespace StudentFinance.Core;

public sealed class LedgerStore(string path)
{
    public const int MaximumBackupBytes = 32 * 1024 * 1024;
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    public Ledger Load()
    {
        try
        {
            using var input = File.OpenRead(path);
            return Read(input);
        }
        catch (FileNotFoundException) { return Ledger.Empty; }
        catch (DirectoryNotFoundException) { return Ledger.Empty; }
    }

    public static Ledger Read(Stream input)
    {
        if (input.CanSeek && input.Length > MaximumBackupBytes)
            throw new InvalidDataException("Backup is too large.");
        var ledger = JsonSerializer.Deserialize<Ledger>(input, Options)
            ?? throw new InvalidDataException("Backup is empty.");
        ledger.Validate();
        return ledger;
    }

    public static void Write(Stream output, Ledger ledger)
    {
        ledger.Validate();
        JsonSerializer.Serialize(output, ledger, Options);
    }

    public void Save(Ledger ledger) => AtomicFile.Write(path, output => Write(output, ledger));
}
