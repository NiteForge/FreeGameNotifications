using Playnite.SDK;
using Playnite.SDK.Data;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace FreeGameNotifications
{
    public class FreeGameNotificationsSettings : ObservableObject
    {
        private bool alwaysShowNotifications = false;
        private int checkInterval = 6; // hours (1..24)
        private bool useNotificationHistory = true;
        private List<string> history = new List<string>();

        // Enabled Store Sources
        private bool enableEpic = true;
        private bool enableSteam = true;
        private bool enableGog = true;
        private bool enableItchIo = false;
        private bool enableUbisoft = false;
        private bool enablePrimeGaming = false;

        public bool AlwaysShowNotifications { get => alwaysShowNotifications; set => SetValue(ref alwaysShowNotifications, value); }
        public int CheckInterval { get => checkInterval; set => SetValue(ref checkInterval, value); }
        public bool UseNotificationHistory { get => useNotificationHistory; set => SetValue(ref useNotificationHistory, value); }
        public List<string> History { get => history; set => SetValue(ref history, value); }

        public bool EnableEpic { get => enableEpic; set => SetValue(ref enableEpic, value); }
        public bool EnableSteam { get => enableSteam; set => SetValue(ref enableSteam, value); }
        public bool EnableGog { get => enableGog; set => SetValue(ref enableGog, value); }
        public bool EnableItchIo { get => enableItchIo; set => SetValue(ref enableItchIo, value); }
        public bool EnableUbisoft { get => enableUbisoft; set => SetValue(ref enableUbisoft, value); }
        public bool EnablePrimeGaming { get => enablePrimeGaming; set => SetValue(ref enablePrimeGaming, value); }
    }

    public class FreeGameNotificationsSettingsViewModel : ObservableObject, ISettings
    {
        private readonly FreeGameNotifications plugin;
        private FreeGameNotificationsSettings EditingClone { get; set; }

        private FreeGameNotificationsSettings settings;
        public FreeGameNotificationsSettings Settings
        {
            get => settings;
            set
            {
                settings = value;
                OnPropertyChanged();
                SyncHistoryObservable();
            }
        }

        private string statusMessage = string.Empty;
        public string StatusMessage
        {
            get => statusMessage;
            set => SetValue(ref statusMessage, value);
        }

        public ObservableCollection<string> HistoryItems { get; } = new ObservableCollection<string>();

        public RelayCommand CheckNowCommand { get; }
        public RelayCommand ClearHistoryCommand { get; }

        public FreeGameNotificationsSettingsViewModel(FreeGameNotifications plugin)
        {
            this.plugin = plugin;

            var savedSettings = plugin.LoadPluginSettings<FreeGameNotificationsSettings>();
            Settings = savedSettings ?? new FreeGameNotificationsSettings();
            if (Settings.History == null)
            {
                Settings.History = new List<string>();
            }
            SyncHistoryObservable();

            CheckNowCommand = new RelayCommand(() => _ = RunManualCheckAsync());
            ClearHistoryCommand = new RelayCommand(ClearHistory);
        }

        public void NotifyHistoryChanged()
        {
            var app = System.Windows.Application.Current;
            if (app?.Dispatcher != null && !app.Dispatcher.CheckAccess())
            {
                app.Dispatcher.BeginInvoke(new System.Action(SyncHistoryObservable));
            }
            else
            {
                SyncHistoryObservable();
            }
        }

        private void SyncHistoryObservable()
        {
            HistoryItems.Clear();
            if (Settings?.History != null)
            {
                foreach (var item in Settings.History)
                {
                    HistoryItems.Add(item);
                }
            }
        }

        private async Task RunManualCheckAsync()
        {
            StatusMessage = ResourceProvider.GetString("LOCFgnChecking") ?? "Checking enabled stores...";
            int found = await plugin.CheckAllStoresAsync(manualTrigger: false);
            StatusMessage = found > 0
                ? string.Format(ResourceProvider.GetString("LOCFgnFoundNewCount") ?? "Found {0} new free game(s)!", found)
                : (ResourceProvider.GetString("LOCFgnNoNewFreeGames") ?? "No new free games found right now.");
        }

        private void ClearHistory()
        {
            if (Settings.History == null)
            {
                Settings.History = new List<string>();
            }
            Settings.History.Clear();
            SyncHistoryObservable();
            StatusMessage = ResourceProvider.GetString("LOCFgnHistoryCleared") ?? "Notification history cleared.";
        }

        public void BeginEdit()
        {
            EditingClone = Serialization.GetClone(Settings);
            StatusMessage = string.Empty;
            SyncHistoryObservable();
        }

        public void CancelEdit()
        {
            Settings = EditingClone;
            StatusMessage = string.Empty;
        }

        public void EndEdit()
        {
            plugin.SavePluginSettings(Settings);
            plugin.ResetTimer(Settings.CheckInterval);
            _ = plugin.CheckAllStoresAsync();
        }

        public bool VerifySettings(out List<string> errors)
        {
            errors = new List<string>();

            if (Settings.CheckInterval < 1)
            {
                Settings.CheckInterval = 1;
            }
            else if (Settings.CheckInterval > 24)
            {
                Settings.CheckInterval = 24;
            }

            return true;
        }
    }
}
