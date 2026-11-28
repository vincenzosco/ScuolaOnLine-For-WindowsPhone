using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using Microsoft.Phone.Controls;
using Microsoft.Phone.Tasks;
using ScuolaOnLine.Api;

namespace ScuolaOnLine
{
    public partial class ModulePage : PhoneApplicationPage
    {
        private sealed class ModuleData
        {
            public List<RowItem> Rows = new List<RowItem>();
            public string Message;
            public bool ShowPortal;
        }

        private readonly ScuolaOnLineClient client = ScuolaOnLineClient.Shared;
        private readonly ObservableCollection<RowItem> rows = new ObservableCollection<RowItem>();
        private ModuleDefinition module;
        private bool loading;

        public ModulePage()
        {
            InitializeComponent();
            RowsList.ItemsSource = rows;
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);

            if (client.Session == null)
            {
                NavigationService.GoBack();
                return;
            }

            if (module == null)
            {
                string key;
                NavigationContext.QueryString.TryGetValue("m", out key);
                module = ModuleCatalog.Find(key);
                if (module == null)
                {
                    TitleText.Text = "Modulo";
                    ShowMessage("Modulo non riconosciuto.", false);
                    return;
                }
            }

            TitleText.Text = module.Title;
            string child = AppState.SelectedChild != null ? AppState.SelectedChild.DisplayName : String.Empty;
            SubtitleText.Text = child;
            LoadData();
        }

        private void LoadData()
        {
            if (loading)
                return;

            loading = true;
            LoadingBar.Visibility = Visibility.Visible;
            MessageText.Visibility = Visibility.Collapsed;
            PortalButton.Visibility = Visibility.Collapsed;
            rows.Clear();
            AppLog.Info("ui", "Modulo " + module.Key + " alunno=" + AppState.SelectedChildId);

            ThreadPool.QueueUserWorkItem(delegate
            {
                ModuleData data;
                try
                {
                    data = BuildData();
                }
                catch (Exception ex)
                {
                    AppLog.Error("ui", "Modulo " + module.Key + " non caricato", ex);
                    data = new ModuleData();
                    data.Message = "Errore durante il caricamento: " + ex.Message + "\n\n" + ErrorReport.LogHintShort;
                }

                Deployment.Current.Dispatcher.BeginInvoke(delegate
                {
                    loading = false;
                    LoadingBar.Visibility = Visibility.Collapsed;
                    for (int i = 0; i < data.Rows.Count; i++)
                        rows.Add(data.Rows[i]);

                    if (!String.IsNullOrEmpty(data.Message))
                        ShowMessage(data.Message, data.ShowPortal);
                    else if (data.Rows.Count == 0)
                        ShowMessage("Nessun dato disponibile.", false);
                });
            });
        }

        private void ShowMessage(string message, bool showPortal)
        {
            MessageText.Text = message;
            MessageText.Visibility = Visibility.Visible;
            PortalButton.Visibility = showPortal ? Visibility.Visible : Visibility.Collapsed;
        }

        // ------------------------------------------------------------------
        // Caricamento per modulo
        // ------------------------------------------------------------------

        private ModuleData BuildData()
        {
            ModuleData data = new ModuleData();
            string child = AppState.SelectedChildId;
            ClassInfo cls = AppState.SelectedClass;

            switch (module.Key)
            {
                case "registro":
                    LoadRegister(data, child, cls);
                    break;
                case "lezioni":
                    LoadLessons(data, child, cls);
                    break;
                case "compiti":
                    LoadHomework(data, child, cls);
                    break;
                case "assenze":
                    LoadAbsences(data, child);
                    break;
                case "voti":
                    LoadGrades(data, child, cls);
                    break;
                case "pagelle":
                    LoadReportCard(data, child);
                    break;
                case "note":
                    LoadNotes(data, child);
                    break;
                case "avvisi":
                    LoadNotices(data);
                    break;
                case "messaggi":
                    LoadMessages(data);
                    break;
                case "documenti":
                    LoadDocuments(data, child);
                    break;
                case "movimenti":
                    LoadMovements(data, child);
                    break;
                case "borsellino":
                    LoadWallet(data, child);
                    break;
                default:
                    data.Message = "Questo modulo non è ancora disponibile nell'app Windows Phone. Puoi consultarlo nel portale ufficiale.";
                    data.ShowPortal = true;
                    break;
            }

            return data;
        }

        private void LoadRegister(ModuleData data, string child, ClassInfo cls)
        {
            if (cls == null || String.IsNullOrEmpty(cls.Id))
            {
                data.Message = "Classe non disponibile per l'alunno selezionato.";
                return;
            }

            ApiResult result = client.GetRegister(child, cls.Id, DateTime.Now);
            if (!result.Ok)
            {
                Fail(data, result);
                return;
            }

            for (int i = 0; i < result.Items.Count; i++)
            {
                JsonObject item = Json.AsObject(result.Items[i]);
                RowItem row = new RowItem();
                row.Title = (item.GetString("ora") + " " + item.GetString("orario")).Trim();
                string subject = AppState.SubjectLabel(item.GetString("materia_id"));
                if (subject.Length == 0)
                    subject = item.GetString("materia_id");
                row.Subtitle = subject;
                string teacher = item.GetString("prof_nome");
                string room = item.GetString("aula_nome");
                row.Meta = Join(teacher, room);
                if (item.GetBool("firma", false))
                    row.Badge = "\u2713";
                row.DetailModule = "lezione";
                row.DetailId = item.GetString("lez_id");
                row.DetailTitle = row.Title;
                data.Rows.Add(row);
            }

            if (data.Rows.Count == 0)
                data.Message = "Nessuna lezione registrata per oggi.";
        }

        private void LoadLessons(ModuleData data, string child, ClassInfo cls)
        {
            if (cls == null || String.IsNullOrEmpty(cls.Id))
            {
                data.Message = "Classe non disponibile per l'alunno selezionato.";
                return;
            }

            ApiResult result = client.GetClassLessons(child, cls.Id);
            if (!result.Ok)
            {
                Fail(data, result);
                return;
            }

            List<JsonObject> lessons = new List<JsonObject>();
            for (int i = 0; i < result.Items.Count; i++)
                lessons.Add(Json.AsObject(result.Items[i]));
            lessons.Sort(delegate(JsonObject a, JsonObject b)
            {
                int byDay = a.GetLong("giorno", 0).CompareTo(b.GetLong("giorno", 0));
                if (byDay != 0)
                    return byDay;
                return String.Compare(a.GetString("ora"), b.GetString("ora"), StringComparison.CurrentCulture);
            });

            for (int i = 0; i < lessons.Count; i++)
            {
                JsonObject item = lessons[i];
                RowItem row = new RowItem();
                long day = item.GetLong("giorno", 0);
                row.Title = day > 0 ? ScuolaOnLineClient.FormatDate(day) : item.GetString("ora");
                string subject = AppState.SubjectLabel(item.GetString("materia_id"));
                if (subject.Length == 0)
                    subject = item.GetString("materia");
                row.Subtitle = subject;
                string meta = Join(item.GetString("ora") + " " + item.GetString("orario"), item.GetString("prof_nome"));
                meta = Join(meta, item.GetString("aula_nome"));
                row.Meta = Join(meta, item.GetString("modalita_nome"));
                if (item.GetBool("firma", false))
                    row.Badge = "\u2713";
                row.DetailModule = "lezione";
                row.DetailId = item.GetString("lez_id");
                row.DetailTitle = row.Title;
                data.Rows.Add(row);
            }

            if (data.Rows.Count == 0)
                data.Message = "Nessuna lezione registrata.";
        }

        private void LoadHomework(ModuleData data, string child, ClassInfo cls)
        {
            if (cls == null || String.IsNullOrEmpty(cls.Id))
            {
                data.Message = "Classe non disponibile per l'alunno selezionato.";
                return;
            }

            ApiResult result = client.GetHomework(child, cls.Id);
            if (!result.Ok)
            {
                Fail(data, result);
                return;
            }

            // Ordinare sull'istante di consegna, non sulla data formattata:
            // "31/12" verrebbe prima di "01/01" con un confronto testuale.
            List<JsonObject> homework = new List<JsonObject>();
            for (int i = 0; i < result.Items.Count; i++)
                homework.Add(Json.AsObject(result.Items[i]));
            homework.Sort(delegate(JsonObject a, JsonObject b)
            {
                return b.GetLong("data_scadenza", 0).CompareTo(a.GetLong("data_scadenza", 0));
            });

            for (int i = 0; i < homework.Count; i++)
            {
                JsonObject item = homework[i];
                RowItem row = new RowItem();
                string subject = AppState.SubjectLabel(item.GetString("materia_id"));
                row.Title = subject.Length == 0 ? "Compito" : subject;
                row.Subtitle = HtmlText.ToSingleLine(item.GetString("descrizione"));
                if (row.Subtitle.Length == 0)
                    row.Subtitle = HtmlText.ToSingleLine(item.GetString("annotazioni"));
                row.Meta = item.GetLong("data_scadenza", 0) > 0
                    ? "Consegna " + ScuolaOnLineClient.FormatShortDate(item.GetLong("data_scadenza", 0))
                    : String.Empty;
                if (item.GetBool("fatto", false))
                    row.Meta = Join(row.Meta, "fatto");
                row.DetailModule = "compito";
                row.DetailId = item.GetString("com_id");
                row.DetailTitle = row.Title;
                data.Rows.Add(row);
            }

            if (data.Rows.Count == 0)
                data.Message = "Nessun compito assegnato.";
        }

        private void LoadAbsences(ModuleData data, string child)
        {
            ApiResult result = client.GetAbsences(child);
            if (!result.Ok)
            {
                Fail(data, result);
                return;
            }

            ApiResult totals = client.GetAbsenceTotals(child);
            if (totals.Ok)
            {
                JsonObject t = totals.Object;
                long total = t.GetLong("tot_assenze", 0);
                long hours = t.GetLong("tot_ore", 0);
                if (hours > 0)
                    data.Message = total + " ore di assenza su " + hours + " ore totali (" + Math.Round(total * 100.0 / hours) + "%).";
            }

            JsonObject days = result.Object;
            List<long> dayKeys = new List<long>();
            foreach (KeyValuePair<string, object> pair in days)
            {
                long day;
                if (Int64.TryParse(pair.Key, out day))
                    dayKeys.Add(day);
            }
            dayKeys.Sort();
            dayKeys.Reverse();

            for (int d = 0; d < dayKeys.Count; d++)
            {
                JsonObject hours = Json.AsObject(days[dayKeys[d].ToString(CultureInfo.InvariantCulture)]);
                List<string> types = new List<string>();
                List<int> hoursList = new List<int>();
                foreach (KeyValuePair<string, object> pair in hours)
                {
                    JsonObject absence = Json.AsObject(pair.Value);
                    string type = absence.GetString("tipo");
                    if (type.Length > 0)
                        types.Add(type);
                    int hour;
                    if (Int32.TryParse(pair.Key, out hour))
                        hoursList.Add(hour);
                }
                if (types.Count == 0)
                    continue;

                hoursList.Sort();
                RowItem row = new RowItem();
                row.Title = ScuolaOnLineClient.FormatDate(dayKeys[d]);
                row.Subtitle = String.Join(" \u00B7 ", types.ToArray());
                row.Meta = hoursList.Count > 0 ? "ore " + String.Join(", ", ToStrings(hoursList).ToArray()) : String.Empty;
                data.Rows.Add(row);
            }

            if (data.Rows.Count == 0)
                data.Message = Join(data.Message, "Nessuna assenza registrata.");
        }

        private void LoadGrades(ModuleData data, string child, ClassInfo cls)
        {
            if (cls == null || String.IsNullOrEmpty(cls.Id))
            {
                data.Message = "Classe non disponibile per l'alunno selezionato.";
                return;
            }

            ApiResult result = client.GetGrades(child, cls.Id, AppState.PeriodStart);
            if (!result.Ok)
            {
                Fail(data, result);
                return;
            }

            for (int i = 0; i < result.Items.Count; i++)
            {
                JsonObject item = Json.AsObject(result.Items[i]);
                RowItem row = new RowItem();
                string subject = AppState.SubjectLabel(item.GetString("materia_id"));
                row.Title = subject.Length == 0 ? "Materia" : subject;
                row.Badge = item.GetString("voto");
                row.Subtitle = Join(item.GetString("tipo"), HtmlText.ToSingleLine(item.GetString("specifica")));
                if (row.Subtitle.Length == 0)
                    row.Subtitle = HtmlText.ToSingleLine(item.GetString("annotazioni"));
                row.Meta = ScuolaOnLineClient.FormatShortDate(item.GetLong("data", 0));
                data.Rows.Add(row);
            }

            data.Rows.Sort(delegate(RowItem a, RowItem b) { return String.Compare(a.Title, b.Title, StringComparison.CurrentCulture); });

            double sum = 0;
            int votes = 0;
            for (int i = 0; i < result.Items.Count; i++)
            {
                JsonObject item = Json.AsObject(result.Items[i]);
                if (!String.Equals(item.GetString("media"), "1", StringComparison.Ordinal))
                    continue;

                object pesoValue;
                double peso = item.TryGetValue("peso", out pesoValue) ? Json.AsDouble(pesoValue, 0) : 0;
                if (peso < 1)
                    continue;

                sum += peso;
                votes++;
            }
            if (votes > 0)
                data.Message = "Media generale " + (sum / votes).ToString("0.00", ScuolaOnLineClient.Italian) +
                               " su " + votes + (votes == 1 ? " voto." : " voti.");

            if (data.Rows.Count == 0)
                data.Message = Join(data.Message, "Nessun voto pubblicato.");
        }

        private void LoadReportCard(ModuleData data, string child)
        {
            PeriodInfo period = AppState.CurrentPeriod;
            if (period == null)
            {
                data.Message = "Nessun periodo di pagella disponibile.";
                return;
            }

            ApiResult result = client.GetReportCard(period.Id, child);
            if (!result.Ok)
            {
                Fail(data, result);
                return;
            }

            JsonObject obj = result.Object;
            List<object> grades = obj.GetArray("voti");
            for (int i = 0; i < grades.Count; i++)
            {
                JsonObject item = Json.AsObject(grades[i]);
                RowItem row = new RowItem();
                string subject = AppState.SubjectLabel(item.GetString("materia_id"));
                row.Title = subject.Length == 0 ? "Materia" : subject;
                row.Badge = Join(item.GetString("votoS"), Join(item.GetString("votoO"), item.GetString("votoP")), " / ");
                row.Subtitle = HtmlText.ToSingleLine(item.GetString("annotazioni"));
                row.Meta = period.Label;
                data.Rows.Add(row);
            }

            string overall = HtmlText.ToSingleLine(obj.GetString("giudizio"));
            if (overall.Length > 0)
            {
                RowItem row = new RowItem();
                row.Title = "Giudizio";
                row.Subtitle = overall;
                row.Meta = period.Label;
                data.Rows.Insert(0, row);
            }

            string finalNote = HtmlText.ToSingleLine(obj.GetString("nota_finale"));
            if (finalNote.Length > 0)
            {
                RowItem row = new RowItem();
                row.Title = "Nota finale";
                row.Subtitle = finalNote;
                row.Meta = period.Label;
                data.Rows.Add(row);
            }

            AddReportInfo(data, "Media", obj.GetString("media"), period.Label);
            AddReportInfo(data, "Esito", HtmlText.ToSingleLine(obj.GetString("esito_finale")), period.Label);
            AddReportInfo(data, "Voto di ammissione", HtmlText.ToSingleLine(obj.GetString("giudizio_idoneita")), period.Label);
            AddReportInfo(data, "Valutazione", HtmlText.ToSingleLine(obj.GetString("valutazione")), period.Label);
            AddReportInfo(data, "Giudizio orientativo", HtmlText.ToSingleLine(obj.GetString("consiglio_orientativo")), period.Label);
            AddAttachments(data, obj.GetList("allegati"), period.Label);
            AddAttachments(data, obj.GetList("file_pagelle"), period.Label);

            if (data.Rows.Count == 0)
                data.Message = "Pagella non ancora pubblicata.";
        }

        private void LoadNotes(ModuleData data, string child)
        {
            ApiResult result = client.GetNotes(child);
            if (!result.Ok)
            {
                Fail(data, result);
                return;
            }

            for (int i = 0; i < result.Items.Count; i++)
            {
                JsonObject item = Json.AsObject(result.Items[i]);
                RowItem row = new RowItem();
                row.Title = item.GetString("titolo");
                row.Subtitle = Join(item.GetString("tipologia"), item.GetString("autore"));
                row.Meta = ScuolaOnLineClient.FormatDate(item.GetLong("data", 0));
                if (!item.GetBool("letto", false))
                    row.Badge = "nuova";
                row.DetailModule = "nota";
                row.DetailId = item.GetString("id");
                row.DetailTitle = row.Title;
                data.Rows.Add(row);
            }

            if (data.Rows.Count == 0)
                data.Message = "Nessuna nota o comunicazione.";
        }

        private void LoadNotices(ModuleData data)
        {
            ApiResult result = client.GetNotices();
            if (!result.Ok)
            {
                Fail(data, result);
                return;
            }

            for (int i = 0; i < result.Items.Count; i++)
            {
                JsonObject item = Json.AsObject(result.Items[i]);
                RowItem row = new RowItem();
                row.Title = item.GetString("titolo");
                row.Subtitle = item.GetString("autore");
                row.Meta = ScuolaOnLineClient.FormatDate(item.GetLong("data", 0));
                if (!item.GetBool("letto", false))
                    row.Badge = "nuovo";
                row.DetailModule = "avviso";
                row.DetailId = item.GetString("id");
                row.DetailTitle = row.Title;
                data.Rows.Add(row);
            }

            if (data.Rows.Count == 0)
                data.Message = "Nessun avviso.";
        }

        private void LoadMessages(ModuleData data)
        {
            ApiResult result = client.GetMessagesRecipients();
            if (!result.Ok)
            {
                Fail(data, result);
                return;
            }

            for (int i = 0; i < result.Items.Count; i++)
            {
                JsonObject item = Json.AsObject(result.Items[i]);
                RowItem row = new RowItem();
                row.Title = item.GetString("no");
                row.Subtitle = Join(TrimList(item.GetString("cl")), TrimList(item.GetString("ma")));
                row.Meta = item.GetString("td");
                int unread = item.GetInt("nl", 0);
                int total = item.GetInt("ri", 0);
                if (unread > 0)
                    row.Badge = unread + "/" + total;
                row.DetailModule = "messaggi";
                row.DetailId = item.GetString("cd");
                row.DetailTitle = row.Title;
                data.Rows.Add(row);
            }

            if (data.Rows.Count == 0)
                data.Message = "Nessun destinatario disponibile.";
        }

        private void LoadDocuments(ModuleData data, string child)
        {
            ApiResult result = client.GetDocuments(child);
            if (!result.Ok)
            {
                Fail(data, result);
                return;
            }

            for (int i = 0; i < result.Items.Count; i++)
            {
                JsonObject item = Json.AsObject(result.Items[i]);
                RowItem row = new RowItem();
                row.Title = HtmlText.ToSingleLine(item.GetString("descrizione"));
                row.Subtitle = item.GetString("nome");
                row.Meta = ScuolaOnLineClient.FormatDate(item.GetLong("data", 0));
                row.LinkUrl = AbsoluteUrl(item.GetString("url"));
                row.DocumentId = item.GetString("id");
                if (!item.GetBool("letto", false))
                    row.Badge = "nuovo";
                data.Rows.Add(row);
            }

            if (data.Rows.Count == 0)
                data.Message = "Nessun documento.";
        }

        private void LoadMovements(ModuleData data, string child)
        {
            ApiResult result = client.GetMovements(child);
            if (!result.Ok)
            {
                Fail(data, result);
                return;
            }

            for (int i = 0; i < result.Items.Count; i++)
            {
                JsonObject item = Json.AsObject(result.Items[i]);
                RowItem row = new RowItem();
                row.Title = HtmlText.ToSingleLine(item.GetString("descrizione"));
                if (row.Title.Length == 0)
                    row.Title = HtmlText.ToSingleLine(item.GetString("causale"));
                row.Subtitle = HtmlText.ToSingleLine(item.GetString("causale"));
                long due = item.GetLong("scadenza", 0);
                long paid = item.GetLong("pagamento", 0);
                row.Meta = paid > 0
                    ? "Pagato il " + ScuolaOnLineClient.FormatShortDate(paid)
                    : (due > 0 ? "Scadenza " + ScuolaOnLineClient.FormatShortDate(due) : String.Empty);
                string method = item.GetString("modalita");
                if (method.Length > 0)
                    row.Meta = Join(row.Meta, method);
                row.Badge = FormatMoney(item.GetString("importo"));
                data.Rows.Add(row);
            }

            if (data.Rows.Count == 0)
                data.Message = "Nessun movimento.";
            else
                data.Message = "Totale " + FormatMoney(Total(result.Items, "importo").ToString("0.00", CultureInfo.InvariantCulture));
        }

        private void LoadWallet(ModuleData data, string child)
        {
            ApiResult result = client.GetWallet(child);
            if (!result.Ok)
            {
                Fail(data, result);
                return;
            }

            for (int i = 0; i < result.Items.Count; i++)
            {
                JsonObject item = Json.AsObject(result.Items[i]);
                RowItem row = new RowItem();
                row.Title = HtmlText.ToSingleLine(item.GetString("descrizione"));
                row.Meta = ScuolaOnLineClient.FormatShortDate(item.GetLong("data", 0));
                row.Badge = FormatMoney(item.GetString("importo"));
                data.Rows.Add(row);
            }

            if (data.Rows.Count == 0)
                data.Message = "Nessun movimento del borsellino.";
            else
                data.Message = "Saldo " + FormatMoney(Total(result.Items, "importo").ToString("0.00", CultureInfo.InvariantCulture));
        }

        // ------------------------------------------------------------------
        // Azioni
        // ------------------------------------------------------------------

        private void RowSelected(object sender, SelectionChangedEventArgs e)
        {
            RowItem row = RowsList.SelectedItem as RowItem;
            RowsList.SelectedItem = null;
            if (row == null)
                return;

            if (row.HasLink)
            {
                OpenLink(row);
                return;
            }

            if (!row.HasDetail)
                return;

            string title = row.DetailTitle ?? row.Title ?? String.Empty;
            NavigationService.Navigate(new Uri(
                "/DetailPage.xaml?m=" + Uri.EscapeDataString(row.DetailModule) +
                "&id=" + Uri.EscapeDataString(row.DetailId) +
                "&title=" + Uri.EscapeDataString(title), UriKind.Relative));
        }

        private void OpenLink(RowItem row)
        {
            try
            {
                WebBrowserTask task = new WebBrowserTask();
                task.Uri = new Uri(row.LinkUrl, UriKind.Absolute);
                task.Show();
            }
            catch (Exception ex)
            {
                AppLog.Error("ui", "Apertura documento fallita", ex);
                MessageBox.Show(ErrorReport.Compose("Impossibile aprire il documento", ex.Message), "Documento", MessageBoxButton.OK);
            }

            if (!String.IsNullOrEmpty(row.DocumentId))
            {
                string documentId = row.DocumentId;
                ThreadPool.QueueUserWorkItem(delegate
                {
                    ApiResult result = client.MarkDocumentRead(documentId);
                    if (!result.Ok)
                        AppLog.Warn("api", "update_documento " + documentId + ": " + result.Error);
                });
            }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            LoadData();
        }

        private void Portal_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                WebBrowserTask task = new WebBrowserTask();
                task.Uri = PortalLink.CreateUri(client.SchoolCode);
                task.Show();
            }
            catch (Exception ex)
            {
                AppLog.Error("ui", "Apertura portale fallita", ex);
                MessageBox.Show(ErrorReport.Compose("Impossibile aprire il browser", ex.Message), "Portale", MessageBoxButton.OK);
            }
        }

        // ------------------------------------------------------------------
        // Helper
        // ------------------------------------------------------------------

        private void Fail(ModuleData data, ApiResult result)
        {
            AppLog.Error("api", "Modulo " + module.Key + " non caricato: " + (result.Error ?? "operazione non riuscita"));
            data.Message = (result.SessionExpired
                ? "Sessione scaduta: torna indietro ed effettua di nuovo il login."
                : (result.Error ?? "Operazione non riuscita.")) + "\n\n" + ErrorReport.LogHintShort;
            data.ShowPortal = result.SessionExpired;
        }

        private static string Join(string first, string second)
        {
            return Join(first, second, " \u00B7 ");
        }

        private static string Join(string first, string second, string separator)
        {
            first = first == null ? String.Empty : first.Trim();
            second = second == null ? String.Empty : second.Trim();
            if (first.Length == 0)
                return second;
            if (second.Length == 0)
                return first;
            return first + separator + second;
        }

        private static string TrimList(string value)
        {
            if (String.IsNullOrEmpty(value))
                return String.Empty;
            return value.TrimEnd(' ').TrimEnd('|').TrimEnd(',').Trim();
        }

        private static List<string> ToStrings(List<int> values)
        {
            List<string> result = new List<string>();
            for (int i = 0; i < values.Count; i++)
                result.Add(values[i].ToString(CultureInfo.InvariantCulture));
            return result;
        }

        private static void AddReportInfo(ModuleData data, string title, string value, string period)
        {
            value = (value ?? String.Empty).Trim();
            if (value.Length == 0)
                return;

            RowItem row = new RowItem();
            row.Title = title;
            row.Subtitle = value;
            row.Meta = period;
            data.Rows.Add(row);
        }

        private static void AddAttachments(ModuleData data, List<object> attachments, string period)
        {
            for (int i = 0; i < attachments.Count; i++)
            {
                object raw = attachments[i];
                JsonObject attachment = Json.AsObject(raw);
                string name = attachment.GetString("nome");
                string url = attachment.GetString("url");
                if (name.Length == 0 && url.Length == 0)
                    continue;

                RowItem row = new RowItem();
                row.Title = name.Length == 0 ? "Allegato" : name;
                row.Subtitle = url;
                row.Meta = period;
                data.Rows.Add(row);
            }
        }

        private static double Total(List<object> items, string field)
        {
            double total = 0;
            for (int i = 0; i < items.Count; i++)
            {
                object value;
                if (Json.AsObject(items[i]).TryGetValue(field, out value))
                    total += Json.AsDouble(value, 0);
            }
            return total;
        }

        private static string FormatMoney(string value)
        {
            double amount;
            if (Double.TryParse((value ?? String.Empty).Replace(',', '.'),
                NumberStyles.Float, CultureInfo.InvariantCulture, out amount))
                return amount.ToString("C2", ScuolaOnLineClient.Italian);
            return value ?? String.Empty;
        }

        private static string AbsoluteUrl(string url)
        {
            if (String.IsNullOrEmpty(url))
                return null;
            if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                return url;
            if (url.StartsWith("/", StringComparison.Ordinal))
                return "https://scuolaonline.soluzione-web.it" + url;
            return "https://scuolaonline.soluzione-web.it/" + url;
        }
    }
}
