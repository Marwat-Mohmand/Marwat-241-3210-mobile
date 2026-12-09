// Put this file’s types in the StudentFinance.Core namespace.
namespace StudentFinance.Core;

// Keep file updates in one assembly-only helper. The static class is called directly without constructing an object.
internal static class AtomicFile
{
    // Write through the supplied stream callback and publish the finished file in one replace operation.
    public static void Write(string path, Action<Stream> write)
    {
        // Resolve the absolute destination so the temporary file uses the same folder and drive.
        string destination = Path.GetFullPath(path);
        // Create the parent folder if needed. The ! tells C# to treat the folder path as non-null.
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        // Use a unique temporary filename so another write cannot reuse the same staging file.
        string temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        // Write and replace the file inside a try block so the finally block can remove any leftovers.
        try
        {
            // Create a fresh file for writing and close the stream automatically before replacing the destination.
            using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
            {
                // Call the writer supplied by the caller so it can fill the temporary file with JSON, CSV, or another
                // format.
                write(output);
                // Flush buffered writes so the file is complete before publishing it.
                output.Flush(flushToDisk: true);
            }
            // Replace the destination only after the new file is fully written and closed.
            File.Move(temporary, destination, overwrite: true);
        }
        // Run this cleanup whether the operation succeeds or throws an exception.
        finally
        {
            // Check whether a failed write or rename left a temporary file behind.
            if (File.Exists(temporary))
                // Remove the leftover staging file after an error.
                File.Delete(temporary);
        }
    }
}
