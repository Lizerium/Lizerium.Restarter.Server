/*
 * Author: Nikolay Dvurechensky
 * Site: https://dvurechensky.pro/
 * Gmail: dvurechenskysoft@gmail.com
 * Last Updated: 12 декабря 2026 06:53:00
 * Version: 1.0.235
 */

using System.Globalization;

namespace Lizerium.Restarter.Server.Services;

internal sealed class RestarterLog(string directory)
{
    private const string Prefix = "restarter-";
    private const int RetentionDays = 30;
    private readonly object gate = new();
    private DateOnly? lastCleanup;
    private bool reportedFailure;

    public void Write(string message)
    {
        lock (gate)
        {
            var now = DateTimeOffset.UtcNow;
            var today = DateOnly.FromDateTime(now.UtcDateTime);
            try
            {
                Directory.CreateDirectory(directory);
                var name = Prefix + today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".log";
                File.AppendAllText(Path.Combine(directory, name), $"{now:O} {message}{Environment.NewLine}");

                if (lastCleanup != today)
                {
                    lastCleanup = today;
                    DeleteExpiredLogs(today);
                }
                reportedFailure = false;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (!reportedFailure)
                    Console.Error.WriteLine(ex.Message);
                reportedFailure = true;
            }
        }
    }

    private void DeleteExpiredLogs(DateOnly today)
    {
        var oldestDay = today.AddDays(1 - RetentionDays);
        foreach (var path in Directory.EnumerateFiles(directory, Prefix + "*.log"))
        {
            var name = Path.GetFileNameWithoutExtension(path);
            if (DateOnly.TryParseExact(name.AsSpan(Prefix.Length), "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) && day < oldestDay)
            {
                try
                {
                    File.Delete(path);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    File.AppendAllText(Path.Combine(directory,
                        Prefix + today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".log"),
                        $"Log cleanup failed for {name}: {ex.Message}{Environment.NewLine}");
                }
            }
        }
    }
}
