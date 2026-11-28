using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using Microsoft.Phone.Controls;
using Microsoft.Phone.Tasks;
using ScuolaOnLine.Api;

namespace ScuolaOnLine
{
    public partial class LogPage : PhoneApplicationPage
    {
        private const int MaxEmailChars = 50000;
        private string currentFile;

        public LogPage()
        {
            InitializeComponent();
            PathText.Text = "Cartella: " + AppLog.FolderPath + " (spazio dell'app)";
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            Refresh();
        }

        private void Refresh()
        {
            List<string> files = AppLog.GetFileNames();
            FilesPanel.Children.Clear();
            PathText.Text = "Cartella: " + AppLog.FolderPath + " (spazio dell'app) \u00B7 " +
                            (AppLog.TotalSize() / 1048576.0).ToString("0.00", CultureInfo.InvariantCulture) + " MB su " +
                            AppLog.LimitMegabytes.ToString("0", CultureInfo.InvariantCulture) + " MB";

            for (int i = 0; i < files.Count; i++)
            {
                string name = files[i];
                Button button = new Button();
                button.Content = name.Replace("scuolaonline-", "").Replace(".log", "");
                button.Tag = name;
                button.FontSize = 15;
                button.Padding = new Thickness(10, 4, 10, 4);
                button.Margin = new Thickness(0, 0, 6, 0);
                button.Click += FileSelected;
                FilesPanel.Children.Add(button);
            }

            string target = currentFile;
            if (String.IsNullOrEmpty(target) || !files.Contains(target))
                target = files.Count > 0 ? files[0] : null;

            ShowFile(target);
        }

        private void ShowFile(string name)
        {
            currentFile = name;
            if (String.IsNullOrEmpty(name))
            {
                FileText.Text = "Nessun log registrato.";
                ContentBox.Text = "Nessun file di log disponibile.\n\nGli errori dell'app verranno registrati qui e segnalati con un messaggio.";
                return;
            }

            string content = AppLog.ReadFile(name);
            long size = AppLog.FileSize(name);
            FileText.Text = name + " \u00B7 " + (size / 1024.0).ToString("0.0", CultureInfo.InvariantCulture) + " KB \u00B7 " +
                            (content.Length == 0 ? "vuoto" : "aggiornato");
            ContentBox.Text = content.Length == 0 ? "(file vuoto)" : content;
            ContentBox.SelectionStart = ContentBox.Text.Length;
        }

        private void FileSelected(object sender, RoutedEventArgs e)
        {
            Button button = sender as Button;
            if (button == null || button.Tag == null)
                return;
            ShowFile(Convert.ToString(button.Tag));
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            Refresh();
        }

        private void Email_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string body = ContentBox.Text ?? String.Empty;
                bool truncated = body.Length > MaxEmailChars;
                if (truncated)
                    body = body.Substring(0, MaxEmailChars) + "\n\n[... log troncato: invia il file completo dalla cartella Download ...]";

                EmailComposeTask task = new EmailComposeTask();
                task.Subject = "Log ScuolaOnLine " + (currentFile ?? "app");
                task.Body = body;
                task.Show();
                AppLog.Info("log", "Log inviato via email: " + currentFile);
            }
            catch (Exception ex)
            {
                AppLog.Error("log", "Invio email del log fallito", ex);
                MessageBox.Show(ErrorReport.Compose("Impossibile aprire l'email", ex.Message), "Log", MessageBoxButton.OK);
            }
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult answer = MessageBox.Show(
                "Cancellare tutti i file di log dell'app?", "Log", MessageBoxButton.OKCancel);
            if (answer != MessageBoxResult.OK)
                return;

            AppLog.Clear();
            currentFile = null;
            AppLog.Info("log", "Log cancellati dall'utente");
            Refresh();
        }
    }
}
