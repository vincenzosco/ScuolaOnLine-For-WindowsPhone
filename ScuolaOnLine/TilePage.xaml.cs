using System;
using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Navigation;
using Microsoft.Phone.Controls;
using ScuolaOnLine.Api;

namespace ScuolaOnLine
{
    public partial class TilePage : PhoneApplicationPage
    {
        public TilePage()
        {
            InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            Refresh();
        }

        private void Refresh()
        {
            TileSnapshot snapshot = TileState.Load();
            if (snapshot == null)
            {
                StatusText.Text = "Nessun aggiornamento registrato.";
                SummaryText.Text = String.Empty;
            }
            else if (snapshot.NeedsLogin)
            {
                StatusText.Text = "Nessun dato disponibile.";
                SummaryText.Text = "Accedi per vedere compiti e media nella tile.";
            }
            else
            {
                StatusText.Text = snapshot.UpdatedUnix > 0
                    ? "Aggiornata " + TileSnapshot.FromUnix(snapshot.UpdatedUnix).ToString("dddd d MMMM 'alle' HH:mm", ScuolaOnLineClient.Italian)
                    : "Mai aggiornata.";
                SummaryText.Text = "Oggi: " + snapshot.TodaySummary + "\nDomani: " + snapshot.TomorrowSummary + "\n" + snapshot.MediaLine +
                                   (snapshot.MediaVotes > 0 ? " (" + snapshot.MediaVotes + " voti)" : String.Empty);
            }

            if (snapshot != null && snapshot.IsError)
            {
                ErrorText.Text = snapshot.Error + " " + AppLog.LogHintShort;
                ErrorText.Visibility = Visibility.Visible;
            }
            else if (snapshot != null && snapshot.NeedsLogin)
            {
                ErrorText.Text = "Apri la dashboard e fai il login: la tile verrà popolata automaticamente.";
                ErrorText.Visibility = Visibility.Visible;
            }
            else
            {
                ErrorText.Visibility = Visibility.Collapsed;
            }

            bool agent = TileService.IsAgentEnabled;
            AgentText.Text = agent
                ? "Attivo: la tile si aggiorna da sola circa ogni 30 minuti."
                : "Non attivo: la tile si aggiorna solo quando apri l'app.";
            AgentButton.Content = agent ? "DISATTIVA" : "ATTIVA";

            FlipButton.Content = TileUpdater.Exists(TileKind.Flip) ? "RIMUOVI TILE COMPITI (FLIP)" : "AGGIUNGI TILE COMPITI (FLIP)";
            IconicButton.Content = TileUpdater.Exists(TileKind.Iconic) ? "RIMUOVI TILE MEDIA (ICONIC)" : "AGGIUNGI TILE MEDIA (ICONIC)";
            CycleButton.Content = TileUpdater.Exists(TileKind.Cycle) ? "RIMUOVI TILE COMPITI (CYCLE)" : "AGGIUNGI TILE COMPITI (CYCLE)";
        }

        private void Update_Click(object sender, RoutedEventArgs e)
        {
            ScuolaOnLineClient client = ScuolaOnLineClient.Shared;
            ChildInfo child = AppState.SelectedChild;
            ClassInfo cls = AppState.SelectedClass;
            if (client.Session == null || child == null || cls == null)
            {
                MessageBox.Show("Accedi e apri la dashboard per aggiornare la tile con i tuoi dati.",
                    "Tile", MessageBoxButton.OK);
                return;
            }

            long periodStart = AppState.PeriodStart;
            UpdateButton.IsEnabled = false;
            ThreadPool.QueueUserWorkItem(delegate
            {
                TileSnapshot snapshot = TileService.RefreshNow(client, child, cls, periodStart);
                Deployment.Current.Dispatcher.BeginInvoke(delegate
                {
                    UpdateButton.IsEnabled = true;
                    if (snapshot == null)
                    {
                        MessageBox.Show(ErrorReport.Compose("Impossibile aggiornare la tile", "compiti o voti non disponibili."),
                            "Tile", MessageBoxButton.OK);
                        return;
                    }

                    try
                    {
                        if (TileUpdater.Exists(TileKind.Cycle))
                            TileImages.Ensure(snapshot);
                        TileUpdater.Apply(snapshot);
                    }
                    catch (Exception ex)
                    {
                        AppLog.Error("tile", "Aggiornamento manuale della tile non riuscito", ex);
                        MessageBox.Show(ErrorReport.Compose("Impossibile aggiornare la tile", ex.Message),
                            "Tile", MessageBoxButton.OK);
                    }
                    Refresh();
                });
            });
        }

        private void Agent_Click(object sender, RoutedEventArgs e)
        {
            if (TileService.IsAgentEnabled)
            {
                TileService.RemoveAgent();
            }
            else if (!TileService.EnsureAgent())
            {
                MessageBox.Show(ErrorReport.Compose("Impossibile attivare l'aggiornamento automatico",
                    "il telefono ha raggiunto il numero massimo di agenti in background oppure sono disattivati."),
                    "Tile", MessageBoxButton.OK);
            }
            Refresh();
        }

        private void Flip_Click(object sender, RoutedEventArgs e)
        {
            Toggle(TileKind.Flip);
        }

        private void Iconic_Click(object sender, RoutedEventArgs e)
        {
            Toggle(TileKind.Iconic);
        }

        private void Cycle_Click(object sender, RoutedEventArgs e)
        {
            Toggle(TileKind.Cycle);
        }

        private void Toggle(TileKind kind)
        {
            try
            {
                if (TileUpdater.Exists(kind))
                    TileUpdater.Unpin(kind);
                else if (!TileUpdater.Pin(kind))
                    MessageBox.Show("La tile è già presente sulla schermata Start.", "Tile", MessageBoxButton.OK);
            }
            catch (Exception ex)
            {
                AppLog.Error("tile", "Modifica della tile aggiuntiva non riuscita: " + kind, ex);
                MessageBox.Show(ErrorReport.Compose("Impossibile modificare la tile", ex.Message),
                    "Tile", MessageBoxButton.OK);
            }
            Refresh();
        }
    }
}
