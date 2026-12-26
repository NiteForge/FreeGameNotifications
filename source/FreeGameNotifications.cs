using Playnite.SDK;
using Playnite.SDK.Events;
using Playnite.SDK.Plugins;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Windows.Controls;

namespace FreeGameNotifications
{
    public class FreeGameNotifications : GenericPlugin
    {
        private static readonly ILogger logger = LogManager.GetLogger();
        private readonly SemaphoreSlim _checkGate = new SemaphoreSlim(1, 1);
        private readonly object _timerLock = new object();
        private System.Timers.Timer _timer;
        private CancellationTokenSource _shutdownCts = new CancellationTokenSource();

        public FreeGameNotificationsSettingsViewModel Settings { get; private set; }

        public override Guid Id { get; } = Guid.Parse("e053a9fe-117f-40fd-ab46-0e09ac442ca9");

        public FreeGameNotifications(IPlayniteAPI api) : base(api)
        {
            Settings = new FreeGameNotificationsSettingsViewModel(this);
            Properties = new GenericPluginProperties
            {
                HasSettings = true
            };
        }

        public void ResetTimer(int intervalHours)
        {
            int clamped = Math.Max(1, Math.Min(24, intervalHours));
            double intervalMs = clamped * 3600000.0;

            lock (_timerLock)
            {
                if (_timer == null)
                {
                    _timer = new System.Timers.Timer(intervalMs)
                    {
                        AutoReset = true
                    };
                    _timer.Elapsed += OnTimerElapsed;
                }
                else
                {
                    _timer.Stop();
                    _timer.Interval = intervalMs;
                }

                _timer.Start();
            }
        }

        private void OnTimerElapsed(object sender, ElapsedEventArgs e)
        {
            _ = CheckAllStoresAsync();
        }

        public override void OnApplicationStarted(OnApplicationStartedEventArgs args)
        {
            logger.Info("FreeGameNotificationsNG started.");
            ResetTimer(Settings.Settings.CheckInterval);
            _ = CheckAllStoresAsync();
        }

        public override void OnApplicationStopped(OnApplicationStoppedEventArgs args)
        {
            try { _shutdownCts?.Cancel(); } catch { }

            lock (_timerLock)
            {
                if (_timer != null)
                {
                    try { _timer.Stop(); } catch { }
                    try { _timer.Elapsed -= OnTimerElapsed; } catch { }
                    try { _timer.Dispose(); } catch { }
                    _timer = null;
                }
            }

            try { _shutdownCts?.Dispose(); } catch { }
            _shutdownCts = null;
        }

        public override IEnumerable<MainMenuItem> GetMainMenuItems(GetMainMenuItemsArgs args)
        {
            yield return new MainMenuItem
            {
                MenuSection = "@FreeGameNotifications Reforged",
                Description = ResourceProvider.GetString("LOCFgnCheckNow") ?? "Check for free games now",
                Action = (actionArgs) => { _ = CheckAllStoresAsync(manualTrigger: true); }
            };
        }

        public override ISettings GetSettings(bool firstRunSettings) => Settings;

        public override UserControl GetSettingsView(bool firstRunSettings) => new FreeGameNotificationsSettingsView();

        public async Task<int> CheckAllStoresAsync(bool manualTrigger = false)
        {
            if (!await _checkGate.WaitAsync(0).ConfigureAwait(false))
            {
                logger.Debug("Free game check already in progress, skipping overlapping trigger.");
                return 0;
            }

            int notifiedCount = 0;
            try
            {
                CancellationToken token = _shutdownCts?.Token ?? CancellationToken.None;
                var activeSettings = Settings.Settings;
                var allGames = new List<Notification>();

                if (activeSettings.EnableEpic)
                {
                    var epicGames = await EpicGamesWebApi.GetGamesAsync(token).ConfigureAwait(false);
                    allGames.AddRange(epicGames);
                }

                var multiStoreGames = await GamerPowerWebApi.GetGamesAsync(activeSettings, token).ConfigureAwait(false);
                allGames.AddRange(multiStoreGames);

                logger.Info($"Found {allGames.Count} active free game promotion(s) across enabled stores.");

                // Pre-normalize owned game titles once for fast O(1) lookup
                HashSet<string> ownedTitles = null;
                if (!activeSettings.AlwaysShowNotifications)
                {
                    ownedTitles = new HashSet<string>(
                        PlayniteApi.Database.Games
                            .Where(g => !string.IsNullOrWhiteSpace(g.Name))
                            .Select(g => NormalizeTitle(g.Name)),
                        StringComparer.OrdinalIgnoreCase);
                }

                bool historyDirty = false;
                var historyList = activeSettings.History ?? new List<string>();
                activeSettings.History = historyList;

                foreach (var game in allGames)
                {
                    if (token.IsCancellationRequested)
                    {
                        break;
                    }

                    if (activeSettings.UseNotificationHistory &&
                        (historyList.Contains(game.HistoryKey) || historyList.Contains(game.Title)))
                    {
                        logger.Debug($"Skipping '{game.HistoryKey}': already in notification history.");
                        continue;
                    }

                    if (ownedTitles != null && ownedTitles.Contains(NormalizeTitle(game.Title)))
                    {
                        logger.Debug($"Skipping '{game.HistoryKey}': already owned in Playnite library.");
                        continue;
                    }

                    string safeUrl = game.Url;
                    string notifId = $"FGN_{game.Store}_{game.Title}";

                    var notification = new NotificationMessage(
                        notifId,
                        game.Description,
                        NotificationType.Info,
                        () => OpenSafeHttpsUrl(safeUrl));

                    PlayniteApi.Notifications.Add(notification);
                    notifiedCount++;

                    if (activeSettings.UseNotificationHistory && !historyList.Contains(game.HistoryKey))
                    {
                        historyList.Insert(0, game.HistoryKey);
                        historyDirty = true;
                    }
                }

                if (historyDirty)
                {
                    // Cap history to 250 entries to prevent unbounded growth
                    if (historyList.Count > 250)
                    {
                        historyList.RemoveRange(250, historyList.Count - 250);
                    }
                    SavePluginSettings(activeSettings);
                    Settings.NotifyHistoryChanged();
                }

                if (manualTrigger && notifiedCount == 0)
                {
                    string msg = ResourceProvider.GetString("LOCFgnNoNewFreeGames") ?? "No new free games found right now.";
                    PlayniteApi.Notifications.Add(new NotificationMessage("FGN_NoNewGames", msg, NotificationType.Info));
                }
            }
            catch (OperationCanceledException)
            {
                // Ignored on shutdown
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Unexpected error while checking for free games.");
            }
            finally
            {
                _checkGate.Release();
            }

            return notifiedCount;
        }

        private static void OpenSafeHttpsUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return;
            }

            if (Uri.TryCreate(url, UriKind.Absolute, out Uri uri) && uri.Scheme == Uri.UriSchemeHttps)
            {
                try
                {
                    Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    logger.Warn(ex, $"Failed to open URL: {uri.AbsoluteUri}");
                }
            }
            else
            {
                logger.Warn($"Blocked opening non-HTTPS URL: {url}");
            }
        }

        private static string NormalizeTitle(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return string.Empty;
            }

            var sb = new StringBuilder(raw.Length);
            foreach (char ch in raw)
            {
                if (ch == '™' || ch == '®' || ch == '©')
                {
                    continue;
                }
                if (char.IsLetterOrDigit(ch))
                {
                    sb.Append(char.ToLowerInvariant(ch));
                }
            }
            return sb.ToString();
        }
    }
}
