using System.ComponentModel;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace SoftwareFactory;

public enum Verdict { ACCEPTED = 0, REJECTED = 1, NOT_EARNED = 2 }

/// <summary>The run cannot give a verdict: manual stop, missing approval or a broken environment.</summary>
public sealed class StopException(string message) : Exception(message);

public static class Files
{
    public static string FindRoot()
    {
        for (var dir = new DirectoryInfo(Environment.CurrentDirectory); dir != null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "factory", "approval.json"))) return dir.FullName;
        throw new StopException("Run this from inside the repository.");
    }

    /// <summary>Source files by relative path, without build output.</summary>
    public static SortedDictionary<string, string> List(string dir)
    {
        var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(dir, file).Replace('\\', '/');
            if (!relative.Split('/').Any(p => p is "bin" or "obj")) result[relative] = file;
        }
        return result;
    }

    // Line endings are normalised so Windows and Linux give the same hash.
    public static string Hash(string file) => Sha(File.ReadAllText(file).Replace("\r\n", "\n"));

    public static string HashAll(IEnumerable<KeyValuePair<string, string>> files) =>
        Sha(string.Join('\n', files.Select(f => $"{f.Key} {Hash(f.Value)}")));

    private static string Sha(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    public static void Copy(string from, string to)
    {
        foreach (var (relative, file) in List(from))
        {
            var target = Path.Combine(to, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target, overwrite: true);
        }
    }

    public static string TempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "sub-factory", Guid.NewGuid().ToString("N")[..12]);
        Directory.CreateDirectory(dir);
        return dir;
    }
}

public sealed record ProcessResult(int ExitCode, string Stdout, string Stderr, bool TimedOut);

public static partial class Processes
{
    [GeneratedRegex("KEY|TOKEN|SECRET|PASSWORD|CREDENTIAL", RegexOptions.IgnoreCase)]
    private static partial Regex SecretName();

    public static ProcessResult Run(string file, IEnumerable<string> args, string cwd, TimeSpan timeout,
        string? stdin = null)
    {
        var info = new ProcessStartInfo(file, args)
        {
            WorkingDirectory = cwd,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            StandardInputEncoding = new UTF8Encoding(false)
        };
        // No child process gets secrets, including the agent. Its login comes from its own saved file.
        foreach (var name in info.Environment.Keys.Where(k => SecretName().IsMatch(k)).ToList())
            info.Environment.Remove(name);

        try
        {
            using var process = Process.Start(info)!;
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            try
            {
                if (stdin != null) process.StandardInput.Write(stdin);
                process.StandardInput.Close();
            }
            catch (IOException) { /* The process ended without reading its input. */ }

            var finished = process.WaitForExit(timeout);
            if (!finished)
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit();
            }
            return new ProcessResult(finished ? process.ExitCode : -1, stdout.Result, stderr.Result, !finished);
        }
        catch (Win32Exception e)
        {
            throw new StopException($"Cannot start '{file}': {e.Message}");
        }
    }
}
