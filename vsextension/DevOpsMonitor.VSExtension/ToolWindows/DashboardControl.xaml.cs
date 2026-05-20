using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using DevOpsMonitor.VSExtension.Services;
using Microsoft.VisualStudio.Shell;

namespace DevOpsMonitor.VSExtension.ToolWindows
{
    public partial class DashboardControl : UserControl
    {
        private SettingsStore _settings;
        private ApiClient _api;
        private ActivityTracker _tracker;

        public DashboardControl()
        {
            InitializeComponent();
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            // Pull the singletons that DevOpsMonitorPackage initialized.
            var pkg = (DevOpsMonitorPackage)Package.GetGlobalService(typeof(DevOpsMonitorPackage));
            if (pkg == null)
            {
                _settings = SettingsStore.Load();
                _api = new ApiClient(_settings);
            }
            else
            {
                _settings = pkg.Settings;
                _api = pkg.Api;
                _tracker = pkg.Tracker;
            }

            ServerUrlBox.Text = _settings.ServerUrl;
            RefreshUi();
        }

        private void RefreshUi()
        {
            if (_settings.IsAuthenticated)
            {
                LoginPanel.Visibility = Visibility.Collapsed;
                ConnectedPanel.Visibility = Visibility.Visible;
                WelcomeText.Text = "Hi, " + (string.IsNullOrEmpty(_settings.UserFullName) ? _settings.UserEmail : _settings.UserFullName);
                TrackingText.Text = _settings.TrackingPaused ? "Paused" : "Active";
                PauseButton.Visibility  = _settings.TrackingPaused ? Visibility.Collapsed : Visibility.Visible;
                ResumeButton.Visibility = _settings.TrackingPaused ? Visibility.Visible : Visibility.Collapsed;
            }
            else
            {
                LoginPanel.Visibility = Visibility.Visible;
                ConnectedPanel.Visibility = Visibility.Collapsed;
            }
        }

        private async void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            LoginError.Text = "";
            LoginButton.IsEnabled = false;
            try
            {
                _settings.ServerUrl = string.IsNullOrWhiteSpace(ServerUrlBox.Text) ? "http://localhost:5050" : ServerUrlBox.Text.Trim();
                _settings.Save();

                var resp = await _api.LoginAsync(EmailBox.Text?.Trim(), PasswordBox.Password);
                if (resp == null)
                {
                    LoginError.Text = "Sign-in failed — check the server URL and your credentials.";
                    return;
                }

                var pkg = (DevOpsMonitorPackage)Package.GetGlobalService(typeof(DevOpsMonitorPackage));
                if (pkg?.Tracker != null)
                {
                    await pkg.Tracker.InitializeAsync(pkg);
                    _tracker = pkg.Tracker;
                }
                RefreshUi();
            }
            catch (Exception ex)
            {
                LoginError.Text = ex.Message;
            }
            finally
            {
                LoginButton.IsEnabled = true;
            }
        }

        private void PauseButton_Click(object sender, RoutedEventArgs e)
        {
            _settings.TrackingPaused = true;
            _settings.Save();
            RefreshUi();
        }

        private void ResumeButton_Click(object sender, RoutedEventArgs e)
        {
            _settings.TrackingPaused = false;
            _settings.Save();
            RefreshUi();
        }

        private async void SignOutButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_tracker != null) await _tracker.ShutdownAsync();
            }
            catch { /* best-effort */ }
            _settings.Clear();
            RefreshUi();
        }
    }
}
