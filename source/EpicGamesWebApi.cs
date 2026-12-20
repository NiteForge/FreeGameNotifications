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
    public static class EpicGamesWebApi
    {
        private static readonly ILogger logger = LogManager.GetLogger();
        private static readonly HttpClient HttpClient = CreateHttpClient();
        private const string EndpointUrl = "https://store-site-backend-static.ak.epicgames.com/freeGamesPromotions?locale=en-US&country=US&allowCountries=US";
        private const string FallbackFreeGamesUrl = "https://store.epicgames.com/free-games";

        private static HttpClient CreateHttpClient()
        {
            var client = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(15)
            };
            client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "FreeGameNotificationsNG/1.0.0 (Playnite)");
            return client;
        }

        public static async Task<List<Notification>> GetGamesAsync(CancellationToken cancellationToken = default)
        {
            var games = new List<Notification>();

            try
            {
                using (var response = await HttpClient.GetAsync(EndpointUrl, cancellationToken).ConfigureAwait(false))
                {
                    if (!response.IsSuccessStatusCode)
                    {
                        logger.Warn($"[Epic] API returned HTTP {(int)response.StatusCode} {response.ReasonPhrase}.");
                        return games;
                    }

                    string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (string.IsNullOrWhiteSpace(json))
                    {
                        return games;
                    }

                    JToken root = JObject.Parse(json);
                    JToken elements = root.SelectToken("data.Catalog.searchStore.elements");
                    if (elements == null || elements.Type != JTokenType.Array)
                    {
                        return games;
                    }

                    DateTime nowUtc = DateTime.UtcNow;

                    foreach (JToken element in elements)
                    {
                        string gameTitle = element["title"]?.Value<string>()?.Trim();
                        if (string.IsNullOrWhiteSpace(gameTitle))
                        {
                            continue;
                        }

                        // Skip mystery game placeholders
                        if (gameTitle.StartsWith("Mystery Game", StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        bool isCodeRedemptionOnly = element["isCodeRedemptionOnly"]?.Value<bool?>() == true;
                        if (isCodeRedemptionOnly)
                        {
                            logger.Debug($"[Epic] Skipping code-redemption-only title: {gameTitle}");
                            continue;
                        }

                        int? discountPrice = element.SelectToken("price.totalPrice.discountPrice")?.Value<int?>();
                        int? originalPrice = element.SelectToken("price.totalPrice.originalPrice")?.Value<int?>();
                        if (discountPrice != 0 || (originalPrice.HasValue && originalPrice.Value == 0))
                        {
                            continue;
                        }

                        if (!TryGetActiveFreePromotionEnd(element, nowUtc, out DateTime? endsAtUtc))
                        {
                            continue;
                        }

                        string url = GetGameUrl(element);
                        string untilSuffix = endsAtUtc.HasValue
                            ? $"\nEnds: {endsAtUtc.Value.ToLocalTime():g}"
                            : string.Empty;

                        games.Add(new Notification
                        {
                            Store = "Epic Games",
                            Title = gameTitle,
                            Url = url,
                            EndsAtUtc = endsAtUtc,
                            Description = $"Free on Epic Games Store:\n{gameTitle}{untilSuffix}"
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
                logger.Warn(ex, "[Epic] Failed to fetch free games promotions.");
            }

            return games;
        }

        private static bool TryGetActiveFreePromotionEnd(JToken element, DateTime nowUtc, out DateTime? endsAtUtc)
        {
            endsAtUtc = null;
            JToken promoGroups = element.SelectToken("promotions.promotionalOffers");
            if (promoGroups == null || promoGroups.Type != JTokenType.Array)
            {
                return false;
            }

            foreach (JToken group in promoGroups)
            {
                JToken offers = group["promotionalOffers"];
                if (offers == null || offers.Type != JTokenType.Array)
                {
                    continue;
                }

                foreach (JToken offer in offers)
                {
                    int? discountPct = offer.SelectToken("discountSetting.discountPercentage")?.Value<int?>();
                    if (discountPct.HasValue && discountPct.Value != 0)
                    {
                        continue;
                    }

                    string startRaw = offer["startDate"]?.Value<string>();
                    string endRaw = offer["endDate"]?.Value<string>();

                    bool hasStart = DateTime.TryParse(startRaw, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime startUtc);
                    bool hasEnd = DateTime.TryParse(endRaw, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime endUtc);

                    if (hasStart && nowUtc < startUtc)
                    {
                        continue;
                    }
                    if (hasEnd && nowUtc > endUtc)
                    {
                        continue;
                    }

                    endsAtUtc = hasEnd ? endUtc : (DateTime?)null;
                    return true;
                }
            }

            return false;
        }

        private static string GetGameUrl(JToken element)
        {
            try
            {
                string slug = element["productSlug"]?.Value<string>()?.Trim();
                if (string.IsNullOrWhiteSpace(slug))
                {
                    slug = element.SelectToken("catalogNs.mappings[0].pageSlug")?.Value<string>()?.Trim();
                }
                if (string.IsNullOrWhiteSpace(slug))
                {
                    slug = element["urlSlug"]?.Value<string>()?.Trim();
                }

                if (!string.IsNullOrWhiteSpace(slug))
                {
                    slug = slug.Trim('/').Replace("/home", string.Empty);
                    if (!string.IsNullOrWhiteSpace(slug))
                    {
                        string candidate = $"https://store.epicgames.com/p/{Uri.EscapeUriString(slug)}";
                        if (Uri.TryCreate(candidate, UriKind.Absolute, out Uri parsed) && parsed.Scheme == Uri.UriSchemeHttps)
                        {
                            return parsed.AbsoluteUri;
                        }
                    }
                }
            }
            catch
            {
                // Fallback below
            }

            return FallbackFreeGamesUrl;
        }
    }
}
