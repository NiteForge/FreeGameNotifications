using System;

namespace FreeGameNotifications
{
    public class Notification
    {
        public string Store { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime? EndsAtUtc { get; set; }

        public string HistoryKey => string.IsNullOrWhiteSpace(Store)
            ? Title
            : $"[{Store}] {Title}";
    }
}
