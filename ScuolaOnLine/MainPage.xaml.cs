using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Navigation;
using Microsoft.Phone.Controls;
using Microsoft.Phone.Tasks;
using ScuolaOnLine.Api;

namespace ScuolaOnLine
{
    public partial class MainPage : PhoneApplicationPage
    {
        private readonly ScuolaOnLineClient client = ScuolaOnLineClient.Shared;
        private bool loading;

        public MainPage()
        {
            InitializeComponent();
            ModuleCatalog.Populate(DidatticaModules, "didattica", ModuleSelected);
            ModuleCatalog.Populate(DiarioModules, "diario", ModuleSelected);
            ModuleCatalog.Populate(ValutazioniModules, "valutazioni", ModuleSelected);
            ModuleCatalog.Populate(ServiziModules, "servizi", ModuleSelected);
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);

            if (client.Session == null)
            {
                ShowLogin();
                if (String.IsNullOrEmpty(SchoolCodeBox.Text))
                    SchoolCodeBox.Text = SessionStore.LoadSchoolCode();
                if (String.IsNullOrEmpty(UsernameBox.Text))
                    UsernameBox.Text = SessionStore.LoadUsername();
                return;
            }

            ShowDashboard();
            if (AppState.Children.Count == 0)
                LoadDashboard();
        }

        // ------------------------------------------------------------------
        // Login
        // ------------------------------------------------------------------

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            string schoolCode = ScuolaOnLineClient.NormalizeSchoolCode(SchoolCodeBox.Text);
            if (schoolCode == null)
            {
                ShowLoginError("Inserisci il codice numerico della scuola (max 4 cifre).");
                SchoolCodeBox.Focus();
                return;
            }

            string username = (UsernameBox.Text ?? String.Empty).Trim();
            if (username.Length == 0)
            {
                ShowLoginError("Inserisci il nome utente.");
                UsernameBox.Focus();
                return;
            }

            if (PasswordBox.Password.Length == 0)
            {
                ShowLoginError("Inserisci la password.");
                PasswordBox.Focus();
                return;
            }

            ShowLoginError(null);
            LoginButton.IsEnabled = false;
            SchoolCodeBox.Text = schoolCode;
            AppLog.Info("auth", "Tentativo di login: scuola=" + schoolCode + " utente=" + username);

            client.LoginAsync(schoolCode, username, PasswordBox.Password, delegate(ApiResult result)
            {
                Deployment.Current.Dispatcher.BeginInvoke(delegate
                {
                    LoginButton.IsEnabled = true;
                    if (!result.Ok)
                    {
                        ShowLoginError(ErrorReport.Compose("Accesso non riuscito", result.Error));
                        return;
                    }

                    SessionStore.SaveLogin(schoolCode, username);
                    CredentialStore.Save(schoolCode, username, PasswordBox.Password);
                    PasswordBox.Password = String.Empty;
                    ShowDashboard();
                    LoadDashboard();
                });
            });
        }

        private void ShowLoginError(string message)
        {
            if (String.IsNullOrEmpty(message))
            {
                LoginErrorText.Visibility = Visibility.Collapsed;
                LoginErrorText.Text = String.Empty;
                return;
            }

            LoginErrorText.Text = message;
            LoginErrorText.Visibility = Visibility.Visible;
        }

        private void ShowLogin()
        {
            LoginPanel.Visibility = Visibility.Visible;
            UserPanel.Visibility = Visibility.Collapsed;
            PageTitle.Text = "Benvenuto";
            OggiPanel.Children.Clear();
            TodayStatusText.Text = "Accedi per vedere le lezioni di oggi.";
        }

        // ------------------------------------------------------------------
        // Dashboard
        // ------------------------------------------------------------------

        private void ShowDashboard()
        {
            UserSession session = client.Session;
            LoginPanel.Visibility = Visibility.Collapsed;
            UserPanel.Visibility = Visibility.Visible;

            PageTitle.Text = String.IsNullOrEmpty(session.Nome) ? "Registro" : session.Nome;
            WelcomeText.Text = "Ciao, " + (String.IsNullOrEmpty(session.Nome) ? session.Username : session.Nome);
            UserRoleText.Text = String.Equals(session.Ruolo, "Alunni", StringComparison.OrdinalIgnoreCase)
                ? "Profilo alunno"
                : "Profilo genitore";
            UserSchoolText.Text = client.Database + " \u00B7 " + session.Username;
            SchoolCodeBox.Text = client.SchoolCode;
            UsernameBox.Text = session.Username;
        }

        private void LoadDashboard()
        {
            if (loading || client.Session == null)
                return;

            loading = true;
            DashboardStatusText.Text = "Aggiornamento in corso...";
            TodayStatusText.Text = "Caricamento...";
            AppLog.Info("ui", "Aggiornamento dashboard per " + client.Session.Username);

            ThreadPool.QueueUserWorkItem(delegate
            {
                ApiResult badge = client.GetBadge();
                ApiResult menu = client.GetMenu(">");
                ApiResult childrenResult = client.GetChildren();

                List<ChildInfo> children = new List<ChildInfo>();
                List<object> figli = childrenResult.Ok ? childrenResult.Object.GetList("figli") : new List<object>();
                for (int i = 0; i < figli.Count; i++)
                {
                    JsonObject item = Json.AsObject(figli[i]);
                    ChildInfo child = new ChildInfo();
                    child.Id = item.GetString("id");
                    child.Name = item.GetString("nome");
                    child.ClassName = item.GetString("classe");
                    if (!String.IsNullOrEmpty(child.Id))
                        children.Add(child);
                }

                if (children.Count == 0 && client.Session != null &&
                    String.Equals(client.Session.Ruolo, "Alunni", StringComparison.OrdinalIgnoreCase))
                {
                    ChildInfo self = new ChildInfo();
                    self.Id = (client.Session.Code ?? String.Empty).Replace("A", String.Empty);
                    self.Name = client.Session.Nome;
                    if (self.Id.Length > 0)
                        children.Add(self);
                }

                AppState.SetChildren(children);

                string ids = String.Empty;
                for (int i = 0; i < children.Count; i++)
                {
                    if (ids.Length > 0)
                        ids += "|";
                    ids += children[i].Id;
                }

                ApiResult classes = ids.Length > 0 ? client.GetClasses(ids) : null;
                string selected = AppState.SelectedChildId;
                ApiResult today = selected != null ? client.GetTodayTomorrow(selected) : null;

                Deployment.Current.Dispatcher.BeginInvoke(delegate
                {
                    loading = false;
                    RenderDashboard(badge, menu, childrenResult, classes, today);
                });
            });
        }

        private void RenderDashboard(ApiResult badge, ApiResult menu, ApiResult childrenResult, ApiResult classes, ApiResult today)
        {
            if (IsExpired(badge) || IsExpired(menu) || IsExpired(childrenResult) || IsExpired(classes) || IsExpired(today))
            {
                HandleExpiredSession("Sessione scaduta: effettua di nuovo il login.");
                return;
            }

            List<string> problems = new List<string>();

            if (badge.Ok)
            {
                JsonObject data = badge.Object;
                int note = data.GetInt("note", 0);
                int notices = data.GetInt("avvisi", 0);
                int messages = data.GetInt("messaggi", 0);
                int video = data.GetInt("videolezioni", 0);

                List<string> parts = new List<string>();
                if (note > 0) parts.Add(note + (note == 1 ? " nota" : " note"));
                if (notices > 0) parts.Add(notices + (notices == 1 ? " avviso" : " avvisi"));
                if (messages > 0) parts.Add(messages + (messages == 1 ? " messaggio" : " messaggi"));
                if (video > 0) parts.Add(video + (video == 1 ? " videolezione" : " videolezioni"));

                BadgeText.Text = parts.Count == 0 ? "Nessuna novità." : String.Join(" \u00B7 ", parts.ToArray());
            }
            else
            {
                BadgeText.Text = "Riepilogo non disponibile.";
                problems.Add(badge.Error);
            }

            if (menu.Ok)
            {
                AppState.SetHiddenModules(menu.Items);
                ModuleCatalog.Populate(DidatticaModules, "didattica", ModuleSelected);
                ModuleCatalog.Populate(DiarioModules, "diario", ModuleSelected);
                ModuleCatalog.Populate(ValutazioniModules, "valutazioni", ModuleSelected);
                ModuleCatalog.Populate(ServiziModules, "servizi", ModuleSelected);
            }

            if (classes != null)
            {
                if (classes.Ok)
                    AppState.SetClasses(classes.Object);
                else
                    problems.Add(classes.Error);
            }
            else if (!childrenResult.Ok)
            {
                problems.Add(childrenResult.Error);
            }

            BuildChildrenButtons();
            RenderToday(today, problems);
            TodayTitle.Text = AppState.SelectedChild != null
                ? "La giornata di " + AppState.SelectedChild.Name
                : "La giornata di oggi";

            if (problems.Count == 0)
            {
                DashboardStatusText.Text = String.Empty;
            }
            else
            {
                AppLog.Warn("ui", "Dashboard con problemi: " + String.Join(" | ", problems.ToArray()));
                DashboardStatusText.Text = String.Join("\n", problems.ToArray()) + "\n\n" + ErrorReport.LogHintShort;
            }

            UpdateTile();
        }

        /// <summary>Ricalcola compiti e media per la tile con la sessione già aperta.</summary>
        private void UpdateTile()
        {
            ChildInfo child = AppState.SelectedChild;
            ClassInfo cls = AppState.SelectedClass;
            if (client.Session == null || child == null || cls == null)
                return;

            long periodStart = AppState.PeriodStart;
            ThreadPool.QueueUserWorkItem(delegate
            {
                TileSnapshot snapshot = TileService.RefreshNow(client, child, cls, periodStart);
                if (snapshot == null)
                    return;

                Deployment.Current.Dispatcher.BeginInvoke(delegate
                {
                    try
                    {
                        if (TileUpdater.Exists(TileKind.Cycle))
                            TileImages.Ensure(snapshot);
                        TileUpdater.Apply(snapshot);
                    }
                    catch (Exception ex)
                    {
                        AppLog.Error("tile", "Aggiornamento della tile non riuscito", ex);
                    }
                });
            });
        }

        private void BuildChildrenButtons()
        {
            ChildrenPanel.Children.Clear();
            if (AppState.Children.Count <= 1)
            {
                ChildrenPanel.Visibility = Visibility.Collapsed;
                return;
            }

            ChildrenPanel.Visibility = Visibility.Visible;
            for (int i = 0; i < AppState.Children.Count; i++)
            {
                ChildInfo child = AppState.Children[i];
                Button button = new Button();
                button.Content = child.Name;
                button.Tag = child.Id;
                button.Margin = new Thickness(0, 0, 8, 0);
                button.Padding = new Thickness(14, 6, 14, 6);
                button.FontSize = 18;
                if (child.Id == AppState.SelectedChildId)
                    button.Foreground = (Brush)Application.Current.Resources["PhoneAccentBrush"];
                AutomationProperties.SetName(button, child.DisplayName);
                button.Click += ChildSelected;
                ChildrenPanel.Children.Add(button);
            }
        }

        private void ChildSelected(object sender, RoutedEventArgs e)
        {
            Button button = sender as Button;
            if (button == null || button.Tag == null)
                return;

            AppState.SelectedChildId = Convert.ToString(button.Tag);
            BuildChildrenButtons();
            LoadDashboard();
        }

        private void RenderToday(ApiResult today, List<string> problems)
        {
            OggiPanel.Children.Clear();

            if (today == null)
            {
                AddLine(OggiPanel, "Nessun alunno associato al profilo.", false, 0.8);
                TodayStatusText.Text = String.Empty;
                return;
            }

            if (!today.Ok)
            {
                problems.Add(today.Error);
                AddLine(OggiPanel, "Dati di oggi non disponibili.", false, 0.8);
                TodayStatusText.Text = String.Empty;
                return;
            }

            JsonObject data = today.Object;
            List<object> lessons = data.GetList("oggi_ore");
            List<object> tomorrow = data.GetList("domani_ore");

            // domani_compiti e' un oggetto indicizzato per alunno: ogni valore e'
            // l'elenco dei compiti di quel figlio (non un elenco piatto).
            List<object> homework = new List<object>();
            JsonObject homeworkByChild = data.GetObject("domani_compiti");
            if (homeworkByChild.Count > 0)
            {
                string selectedChild = AppState.SelectedChildId ?? String.Empty;
                homework = homeworkByChild.GetList(selectedChild);
                if (homework.Count == 0 && homeworkByChild.Count == 1)
                {
                    foreach (KeyValuePair<string, object> pair in homeworkByChild)
                    {
                        homework = Json.AsList(pair.Value);
                        break;
                    }
                }
            }
            else
            {
                homework = data.GetList("domani_compiti");
            }

            AddLine(OggiPanel, "LEZIONI DI OGGI", true, 1);
            if (lessons.Count == 0)
                AddLine(OggiPanel, "Nessuna lezione registrata.", false, 0.7);
            for (int i = 0; i < lessons.Count; i++)
            {
                JsonObject lesson = Json.AsObject(lessons[i]);
                // mp/me e dp/de: l'app ufficiale preferisce me/de solo se diversi.
                string subject = lesson.GetString("mp");
                string effective = lesson.GetString("me");
                if (effective.Length > 0 && effective != subject)
                    subject = effective;
                string teacher = lesson.GetString("dp");
                string effectiveTeacher = lesson.GetString("de");
                if (effectiveTeacher.Length > 0 && effectiveTeacher != teacher)
                    teacher = effectiveTeacher;
                string row = lesson.GetString("no") + " " + lesson.GetString("or") + " \u00B7 " + subject;
                if (teacher.Length > 0)
                    row += " \u00B7 " + teacher;
                if (lesson.GetString("fi") == "1")
                    row += "  \u2713";
                AddLine(OggiPanel, row.Trim(), false, 1);
            }

            AddLine(OggiPanel, "DOMANI", true, 1);
            if (tomorrow.Count == 0)
                AddLine(OggiPanel, "Nessuna lezione in orario.", false, 0.7);
            for (int i = 0; i < tomorrow.Count; i++)
            {
                JsonObject lesson = Json.AsObject(tomorrow[i]);
                string subject = AppState.SubjectLabel(lesson.GetString("mp"));
                if (subject.Length == 0)
                    subject = lesson.GetString("mp");
                string row = lesson.GetString("no") + " " + lesson.GetString("or") + " \u00B7 " + subject;
                AddLine(OggiPanel, row.Trim(), false, 1);
            }

            if (homework.Count > 0)
            {
                AddLine(OggiPanel, "COMPITI PER DOMANI", true, 1);
                for (int i = 0; i < homework.Count; i++)
                {
                    JsonObject item = Json.AsObject(homework[i]);
                    string subject = AppState.SubjectLabel(item.GetString("materia_id"));
                    string text = HtmlText.ToSingleLine(item.GetString("descrizione"));
                    if (text.Length == 0)
                        text = HtmlText.ToSingleLine(item.GetString("titolo"));
                    string row = String.IsNullOrEmpty(subject) ? text : subject + ": " + text;
                    AddLine(OggiPanel, (item.GetBool("fatto", false) ? "\u2713 " : "\u25CB ") + row, false, 1);
                }
            }

            TodayStatusText.Text = String.Empty;
        }

        private static void AddLine(Panel panel, string text, bool bold, double opacity)
        {
            TextBlock block = new TextBlock();
            block.Text = text;
            block.TextWrapping = TextWrapping.Wrap;
            block.FontSize = bold ? 20 : 18;
            block.Margin = new Thickness(0, bold ? 14 : 2, 0, bold ? 4 : 0);
            block.Opacity = opacity;
            if (bold)
                block.Foreground = (Brush)Application.Current.Resources["PhoneAccentBrush"];
            panel.Children.Add(block);
        }

        private static bool IsExpired(ApiResult result)
        {
            return result != null && result.SessionExpired;
        }

        private void HandleExpiredSession(string message)
        {
            AppLog.Warn("auth", "Sessione scaduta: ritorno al login. " + message);
            client.ClearSession();
            AppState.Reset();
            ShowLogin();
            ShowLoginError(ErrorReport.Compose("Sessione scaduta", String.IsNullOrEmpty(message) ? "effettua di nuovo il login." : message));
        }

        // ------------------------------------------------------------------
        // Navigazione e comandi
        // ------------------------------------------------------------------

        private void ModuleSelected(object sender, RoutedEventArgs e)
        {
            Button button = sender as Button;
            if (button == null || button.Tag == null)
                return;

            if (client.Session == null)
            {
                MainPivot.SelectedItem = AccessPivot;
                ShowLoginError("Accedi per aprire i moduli del registro.");
                return;
            }

            if (AppState.SelectedChild == null)
            {
                ShowLoginError("Nessun alunno associato al profilo.");
                MainPivot.SelectedItem = AccessPivot;
                return;
            }

            string key = Convert.ToString(button.Tag);
            if (NavigationService == null)
                return;
            AppLog.Info("ui", "Apertura modulo " + key + " per " + AppState.SelectedChildId);
            NavigationService.Navigate(new Uri("/ModulePage.xaml?m=" + key, UriKind.Relative));
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            if (client.Session == null)
            {
                MainPivot.SelectedItem = AccessPivot;
                return;
            }
            LoadDashboard();
        }

        private void OpenLog_Click(object sender, RoutedEventArgs e)
        {
            AppLog.Info("ui", "Apertura pagina log");
            if (NavigationService != null)
                NavigationService.Navigate(new Uri("/LogPage.xaml", UriKind.Relative));
        }

        private void OpenTile_Click(object sender, RoutedEventArgs e)
        {
            AppLog.Info("ui", "Apertura pagina tile");
            if (NavigationService != null)
                NavigationService.Navigate(new Uri("/TilePage.xaml", UriKind.Relative));
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            AppLog.Info("auth", "Logout richiesto dall'utente");
            client.ClearSession();
            AppState.Reset();
            SessionStore.Clear();
            CredentialStore.Clear();
            try
            {
                TileUpdater.Apply(TileSnapshot.SignedOut());
            }
            catch (Exception ex)
            {
                AppLog.Error("tile", "Ripristino della tile dopo il logout non riuscito", ex);
            }
            PasswordBox.Password = String.Empty;
            ShowLogin();
            ShowLoginError(null);
            BuildChildrenButtons();
            OggiPanel.Children.Clear();
        }

        private void OpenPortal_Click(object sender, RoutedEventArgs e)
        {
            OpenOfficialPortal();
        }

        private void OpenOfficialPortal()
        {
            Uri portalUri;
            try
            {
                portalUri = PortalLink.CreateUri(SchoolCodeBox.Text);
            }
            catch (ArgumentException)
            {
                MainPivot.SelectedItem = AccessPivot;
                SchoolCodeBox.Focus();
                MessageBox.Show("Inserisci il codice numerico della tua scuola per continuare.", "Codice scuola", MessageBoxButton.OK);
                return;
            }

            try
            {
                WebBrowserTask task = new WebBrowserTask { Uri = portalUri };
                task.Show();
            }
            catch (InvalidOperationException ex)
            {
                AppLog.Error("ui", "Apertura del portale non riuscita", ex);
                MessageBox.Show(ErrorReport.Compose("Impossibile aprire il browser in questo momento. Riprova più tardi.", ex.Message), "Portale non disponibile", MessageBoxButton.OK);
            }
        }
    }
}
