using Newtonsoft.Json.Linq;
using Playnite.SDK;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace FreeGameNotifications
{
    /// <summary>
    /// Fetches active free-to-keep PC game giveaways from the public GamerPower API
    /// (Steam, GOG, itch.io, Ubisoft, Prime Gaming) with zero API key required.
    /// </summary>
    public static class GamerPowerWebApi
    {
        private static readonly ILogger logger = LogManager.GetLogger();
        private static readonly HttpClient HttpClient = CreateHttpClient();
        private const string EndpointUrl = "https://www.gamerpower.com/api/giveaways?type=game&sort-by=date";

        private static HttpClient CreateHttpClient()
        {
            var client = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(15)
            };
            client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "FreeGameNotificationsNG/1.0.0 (Playnite)");
            return client;
        }

        public static async Task<List<Notification>> GetGamesAsync(
            FreeGameNotificationsSettings settings,
            CancellationToken cancellationToken = default)
        {
            var games = new List<Notification>();
            if (settings == null)
            {
                return games;
            }

            bool anyEnabled = settings.EnableSteam || settings.EnableGog || settings.EnableItchIo ||
                              settings.EnableUbisoft || settings.EnablePrimeGaming;
            if (!anyEnabled)
            {
                return games;
            }

            try
            {
                using (var response = await HttpClient.GetAsync(EndpointUrl, cancellationToken).ConfigureAwait(false))
                {
                    if (!response.IsSuccessStatusCode)
                    {
                        logger.Warn($"[GamerPower] API returned HTTP {(int)response.StatusCode} {response.ReasonPhrase}.");
                        return games;
                    }

                    string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (string.IsNullOrWhiteSpace(json))
                    {
                        return games;
                    }

                    JToken parsed = JToken.Parse(json);
                    if (parsed.Type != JTokenType.Array)
                    {
                        return games;
                    }

                    DateTime nowUtc = DateTime.UtcNow;

                    foreach (JToken item in (JArray)parsed)
                    {
                        string status = item["status"]?.Value<string>();
                        if (!string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        string platforms = item["platforms"]?.Value<string>() ?? string.Empty;
                        string matchedStore = MatchEnabledStore(platforms, settings);
                        if (string.IsNullOrEmpty(matchedStore))
                        {
                            continue;
                        }

                        string rawTitle = item["title"]?.Value<string>()?.Trim();
                        if (string.IsNullOrWhiteSpace(rawTitle))
                        {
                            continue;
                        }

                        string cleanTitle = CleanGiveawayTitle(rawTitle);

                        DateTime? endsAtUtc = null;
                        string endRaw = item["end_date"]?.Value<string>();
                        if (!string.IsNullOrWhiteSpace(endRaw) &&
                            !string.Equals(endRaw, "N/A", StringComparison.OrdinalIgnoreCase) &&
                            DateTime.TryParse(endRaw, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime endDt))
                        {
                            if (endDt < nowUtc)
                            {
                                continue;
                            }
                            endsAtUtc = endDt;
                        }

                        string url = item["open_giveaway_url"]?.Value<string>()?.Trim();
                        if (string.IsNullOrWhiteSpace(url) || !IsSafeHttpsUrl(url))
                        {
                            continue;
                        }

                        string untilSuffix = endsAtUtc.HasValue
                            ? $"\nEnds: {endsAtUtc.Value.ToLocalTime():g}"
                            : string.Empty;

                        games.Add(new Notification
                        {
                            Store = matchedStore,
                            Title = cleanTitle,
                            Url = url,
                            EndsAtUtc = endsAtUtc,
                            Description = $"Free on {matchedStore}:\n{cleanTitle}{untilSuffix}"
                        });
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Shutdown or timeout
            }
            catch (Exception ex)
            {
                logger.Warn(ex, "[GamerPower] Failed to fetch multi-store giveaways.");
            }

            return games;
        }

        private static string MatchEnabledStore(string platforms, FreeGameNotificationsSettings settings)
        {
            if (string.IsNullOrWhiteSpace(platforms))
            {
                return null;
            }

            if (settings.EnableSteam && platforms.IndexOf("Steam", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Steam";
            if (settings.EnableGog && platforms.IndexOf("GOG", StringComparison.OrdinalIgnoreCase) >= 0)
                return "GOG";
            if (settings.EnableItchIo && platforms.IndexOf("Itch.io", StringComparison.OrdinalIgnoreCase) >= 0)
                return "itch.io";
            if (settings.EnableUbisoft && platforms.IndexOf("Ubisoft", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Ubisoft";
            if (settings.EnablePrimeGaming &&
                (platforms.IndexOf("Prime Gaming", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 platforms.IndexOf("Amazon", StringComparison.OrdinalIgnoreCase) >= 0))
                return "Prime Gaming";

            return null;
        }

        private static string CleanGiveawayTitle(string rawTitle)
        {
            string title = rawTitle.Trim();
            string[] suffixes =
            {
                " Giveaway",
                " (Steam) Giveaway",
                " (GOG) Giveaway",
                " (itch.io) Giveaway",
                " (Epic Games) Giveaway",
                " (Prime Gaming) Giveaway",
                " (Ubisoft) Giveaway"
            };
            foreach (string s in suffixes)
            {
                if (title.EndsWith(s, StringComparison.OrdinalIgnoreCase))
                {
                    title = title.Substring(0, title.Length - s.Length).Trim();
                }
            }
            return title;
        }

        private static bool IsSafeHttpsUrl(string url)
        {
            return Uri.TryCreate(url, UriKind.Absolute, out Uri uri) &&
                   uri.Scheme == Uri.UriSchemeHttps;
        }
    }
}
