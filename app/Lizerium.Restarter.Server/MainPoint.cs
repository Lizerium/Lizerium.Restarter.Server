/*
 * Author: Nikolay Dvurechensky
 * Site: https://dvurechensky.pro/
 * Gmail: dvurechenskysoft@gmail.com
 * Last Updated: 12 декабря 2026 06:53:00
 * Version: 1.0.235
 */

using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

using Lizerium.Restarter.Server.Components;
using Lizerium.Restarter.Server.Services;
using Lizerium.Restarter.Server.Services.Localizer;

internal class MainPoint
{
    static DateTime lastPlayerTime = DateTime.Now;
    static Config config = null!;
    static readonly RestarterLog log = new(Path.Combine(AppContext.BaseDirectory, "logs"));

    static void Main()
    {
        var exitsConfig = File.Exists("appsettings.json");
        if (!exitsConfig)
        {
            log.Write(LangService.T("config_not_found"));
            File.WriteAllText("appsettings.json", JsonSerializer.Serialize<Config>(new Config()));
            log.Write(LangService.T("fill_values"));
            return;
        }

        Config? loadedConfig;
        try
        {
            loadedConfig = JsonSerializer.Deserialize<Config>(File.ReadAllText("appsettings.json"));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            log.Write(LangService.T("config_invalid") + " " + ex.Message);
            return;
        }

        if (loadedConfig == null || !loadedConfig.IsValid)
        {
            log.Write(LangService.T("config_invalid"));
            return;
        }
        config = loadedConfig;
        LangService.Current = config.Language;

        log.Write("[Monitor] " + LangService.T("starting_monitor"));
        var lastStatusDay = DateTime.UtcNow.Date;
        int? lastPlayerCount = null;
        var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (s, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
            log.Write(LangService.T("shutdown"));
        };

        var apiPoint = new ApiPoint(config);
        apiPoint.ActionLog += (msg) =>
        {
            log.Write("[API] " + msg);
        };
        
        _ = Task.Run(async () =>
        {
            try
            {
                await apiPoint.Init(cts.Token);
            }
            catch (Exception ex)
            {
                log.Write("[API] " + ex);
            }
        });

        while (!cts.Token.IsCancellationRequested)
        {
            var today = DateTime.UtcNow.Date;
            if (today != lastStatusDay)
            {
                log.Write("[Monitor] Daily status");
                lastStatusDay = today;
            }

            if (!IsProcessRunning("flserver"))
            {
                var msg = LangService.T("server_not_running", "flserver.exe");
                log.Write(msg);
                StartServer();
                lastPlayerTime = DateTime.Now; // СЃР±СЂРѕСЃ С‚Р°Р№РјРµСЂР° РїРѕСЃР»Рµ СЂРµСЃС‚Р°СЂС‚Р°
            }

            if (File.Exists(config.StatsFilePath))
            {
                try
                {
                    Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

                    var json = File.ReadAllText(config.StatsFilePath, Encoding.GetEncoding("windows-1251"));

                    // 1. Р§РёРЅРёРј РЅРµРІР°Р»РёРґРЅС‹Рµ \uXXXX (РЅР°РїСЂРёРјРµСЂ, \uK123 в†’ \\uK123)
                    json = Regex.Replace(json, @"\\u(?![0-9A-Fa-f]{4})", @"\\u");

                    // 2. Р§РёРЅРёРј РІСЃРµ РґСЂСѓРіРёРµ РЅРµСЌРєСЂР°РЅРёСЂРѕРІР°РЅРЅС‹Рµ СЃР»СЌС€Рё
                    json = Regex.Replace(json, @"(?<!\\)\\(?![\\\/bfnrtu""])", @"\\");

                    // 3. РџСЂРѕР±СѓРµРј РґРµСЃРµСЂРёР°Р»РёР·Р°С†РёСЋ
                    Stats? stats = null;
                    try
                    {
                        stats = JsonSerializer.Deserialize<Stats>(json);
                    }
                    catch (JsonException ex)
                    {
                        log.Write(
                            LangService.T("json_deserialize_failed", DateTime.Now, ex.Message));
                        log.Write(LangService.T("corrupted_json"));
                    }

                    if (stats == null)
                    {
                        log.Write(
                            LangService.T("error_reading_file", DateTime.Now, config.StatsFilePath));
                        return;
                    }

                    int? playerCount = stats.Players?.Length;
                    bool noPlayersNow = playerCount == 0;
                    double totalUptimeMinutes = (DateTime.Now - lastPlayerTime).TotalMinutes;
                    if (playerCount.HasValue && playerCount != lastPlayerCount)
                    {
                        log.Write($"[Monitor] Players online: {playerCount}");
                        lastPlayerCount = playerCount;
                    }

                    if (noPlayersNow && totalUptimeMinutes >= config.RestartIfNoPlayersAfterMinutes)
                    {
                        log.Write(
                            LangService.T("restart_due_idle",
                            DateTime.Now,
                            totalUptimeMinutes));
                        RestartServer();
                        lastPlayerTime = DateTime.Now;
                    }
                }
                catch (Exception ex)
                {
                    log.Write(
                        LangService.T("error_reading_file", DateTime.Now, ex.Message));
                }
            }

            Thread.Sleep(config.CheckIntervalSeconds * 1000);
        }
    }

    static bool IsProcessRunning(string name)
    {
        return Process.GetProcessesByName(name).Length > 0;
    }

    static void StartServer()
    {
        var filExist = File.Exists(config.ServerExecutablePath);
        if (!filExist)
        {
            log.Write(
                LangService.T("server_file_missing",
                config.ServerExecutablePath));
            return;
        }
        var startInfo = new ProcessStartInfo
        {
            FileName = config.ServerExecutablePath,
            Arguments = "-c",
            WorkingDirectory = Path.GetDirectoryName(config.ServerExecutablePath),
            UseShellExecute = true, // РІР°Р¶РЅРѕ РґР»СЏ GUI-РїСЂРёР»РѕР¶РµРЅРёР№
            WindowStyle = ProcessWindowStyle.Normal
        };

        Process.Start(startInfo);
    }

    static void RestartServer()
    {
        foreach (var proc in Process.GetProcessesByName("flserver"))
        {
            proc.Kill(true);
        }

        Thread.Sleep(2000); // Р–РґС‘Рј РїРѕРєР° РїРѕР»РЅРѕСЃС‚СЊСЋ РІС‹РіСЂСѓР·РёС‚СЃСЏ
        StartServer();
    }
}
