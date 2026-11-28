using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Navigation;
using Microsoft.Phone.Controls;
using ScuolaOnLine.Api;

namespace ScuolaOnLine
{
    public partial class DetailPage : PhoneApplicationPage
    {
        private sealed class DetailData
        {
            public string Title;
            public string Meta;
            public string Body;
            public string Attachments;
            public string Error;
        }

        private readonly ScuolaOnLineClient client = ScuolaOnLineClient.Shared;
        private string module;
        private string id;
        private string initialTitle;

        public DetailPage()
        {
            InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);

            if (client.Session == null)
            {
                NavigationService.GoBack();
                return;
            }

            NavigationContext.QueryString.TryGetValue("m", out module);
            NavigationContext.QueryString.TryGetValue("id", out id);
            NavigationContext.QueryString.TryGetValue("title", out initialTitle);
            TitleText.Text = initialTitle ?? "Dettaglio";

            Load();
        }

        private void Load()
        {
            LoadingBar.Visibility = Visibility.Visible;
            ErrorText.Visibility = Visibility.Collapsed;
            AppLog.Info("ui", "Dettaglio " + module + " id=" + id);

            ThreadPool.QueueUserWorkItem(delegate
            {
                DetailData data;
                try
                {
                    data = BuildDetail();
                }
                catch (Exception ex)
                {
                    AppLog.Error("ui", "Dettaglio " + module + " non caricato", ex);
                    data = new DetailData();
                    data.Error = "Errore durante il caricamento: " + ex.Message;
                }

                Deployment.Current.Dispatcher.BeginInvoke(delegate
                {
                    LoadingBar.Visibility = Visibility.Collapsed;
                    if (!String.IsNullOrEmpty(data.Title))
                        TitleText.Text = data.Title;
                    MetaText.Text = data.Meta ?? String.Empty;
                    BodyText.Text = data.Body ?? String.Empty;
                    AttachmentsText.Text = data.Attachments ?? String.Empty;
                    if (!String.IsNullOrEmpty(data.Error))
                    {
                        ErrorText.Text = data.Error + "\n\n" + ErrorReport.LogHintShort;
                        ErrorText.Visibility = Visibility.Visible;
                    }
                });
            });
        }

        private DetailData BuildDetail()
        {
            switch (module)
            {
                case "nota":
                    return LoadNote();
                case "avviso":
                    return LoadNotice();
                case "compito":
                    return LoadHomework();
                case "lezione":
                    return LoadLesson();
                case "messaggi":
                    return LoadConversation();
                default:
                    DetailData empty = new DetailData();
                    empty.Error = "Dettaglio non disponibile.";
                    return empty;
            }
        }

        private DetailData LoadNote()
        {
            DetailData data = new DetailData();
            ApiResult result = client.GetNoteDetail(AppState.SelectedChildId, id);
            if (!result.Ok)
            {
                data.Error = result.Error;
                return data;
            }

            JsonObject obj = result.Object;
            data.Title = obj.GetString("titolo");
            data.Meta = JoinParts(ScuolaOnLineClient.FormatDate(obj.GetLong("data", 0)), obj.GetString("autore"), obj.GetString("tipologia"));
            data.Body = HtmlText.ToPlainText(obj.GetString("descrizione"));
            data.Attachments = Attachments(obj);
            return data;
        }

        private DetailData LoadNotice()
        {
            DetailData data = new DetailData();
            ApiResult result = client.GetNoticeDetail(id);
            if (!result.Ok)
            {
                data.Error = result.Error;
                return data;
            }

            JsonObject obj = result.Object;
            data.Title = obj.GetString("titolo");
            data.Meta = JoinParts(ScuolaOnLineClient.FormatDate(obj.GetLong("data", 0)), obj.GetString("autore"));
            data.Body = HtmlText.ToPlainText(obj.GetString("descrizione"));
            data.Attachments = Attachments(obj);
            return data;
        }

        private DetailData LoadHomework()
        {
            DetailData data = new DetailData();
            ApiResult result = client.GetHomeworkDetail(AppState.SelectedChildId, id);
            if (!result.Ok)
            {
                data.Error = result.Error;
                return data;
            }

            JsonObject obj = result.Object;
            string subject = AppState.SubjectLabel(obj.GetString("materia_id"));
            if (subject.Length > 0)
                data.Title = subject;
            data.Meta = JoinParts(obj.GetString("prof"),
                obj.GetLong("data_scadenza", 0) > 0 ? "Consegna " + ScuolaOnLineClient.FormatShortDate(obj.GetLong("data_scadenza", 0)) : String.Empty);
            data.Body = HtmlText.ToPlainText(obj.GetString("descrizione"));
            string notes = HtmlText.ToPlainText(obj.GetString("annotazioni"));
            if (notes.Length > 0)
                data.Body = JoinParts(data.Body, notes, "\n\n");
            data.Attachments = Attachments(obj);
            return data;
        }

        private DetailData LoadLesson()
        {
            DetailData data = new DetailData();
            ApiResult result = client.GetLesson(id);
            if (!result.Ok)
            {
                data.Error = result.Error;
                return data;
            }

            JsonObject obj = result.Object;
            string subject = AppState.SubjectLabel(obj.GetString("materia_id"));
            if (subject.Length > 0)
                data.Title = subject;
            data.Meta = JoinParts(obj.GetString("prof_nome"), obj.GetString("ora"), obj.GetString("orario"));
            data.Body = HtmlText.ToPlainText(obj.GetString("arg"));
            string notes = HtmlText.ToPlainText(obj.GetString("ann"));
            if (notes.Length > 0)
                data.Body = JoinParts(data.Body, notes, "\n\n");
            if (String.IsNullOrEmpty(data.Body))
                data.Body = "Nessun contenuto registrato per questa lezione.";
            data.Attachments = Attachments(obj);
            return data;
        }

        private DetailData LoadConversation()
        {
            DetailData data = new DetailData();
            ApiResult result = client.GetMessages(id);
            if (!result.Ok)
            {
                data.Error = result.Error;
                return data;
            }

            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < result.Items.Count; i++)
            {
                JsonObject item = Json.AsObject(result.Items[i]);
                long when = item.GetLong("dt", 0);
                string text = HtmlText.ToPlainText(item.GetString("tx"));
                if (text.Length == 0)
                    continue;

                bool sent = String.Equals(item.GetString("tp"), "I", StringComparison.Ordinal);
                string author = sent ? "Tu" : item.GetString("p");
                if (author.Length == 0)
                    author = sent ? "Tu" : "Loro";

                if (when > 0)
                {
                    builder.Append(author).Append(" \u00B7 ");
                    builder.Append(ScuolaOnLineClient.FromUnix(when).ToString("dd/MM/yyyy HH:mm", ScuolaOnLineClient.Italian));
                    builder.Append('\n');
                }
                builder.Append(text);

                List<object> attachments = item.GetList("al");
                for (int a = 0; a < attachments.Count; a++)
                {
                    JsonObject attachment = Json.AsObject(attachments[a]);
                    string name = attachment.GetString("nome");
                    string url = attachment.GetString("url");
                    builder.Append("\nAllegato: ").Append(name.Length == 0 ? "file" : name);
                    if (url.Length > 0)
                        builder.Append(" ").Append(url);
                }
                builder.Append("\n\n");
            }

            data.Body = builder.ToString().Trim();
            if (data.Body.Length == 0)
                data.Body = "Nessun messaggio nella conversazione.";
            data.Meta = "Conversazione con " + (initialTitle ?? String.Empty);
            return data;
        }

        private static string Attachments(JsonObject obj)
        {
            List<object> attachments = obj.GetList("allegati");
            if (attachments.Count == 0)
                return String.Empty;

            StringBuilder builder = new StringBuilder();
            builder.Append("Allegati:");
            for (int i = 0; i < attachments.Count; i++)
            {
                JsonObject item = Json.AsObject(attachments[i]);
                string name = item.GetString("nome");
                string url = item.GetString("url");
                builder.Append('\n');
                builder.Append(name.Length == 0 ? "file" : name);
                if (url.Length > 0)
                {
                    builder.Append('\n');
                    builder.Append(url);
                }
            }
            return builder.ToString();
        }

        private static string JoinParts(params string[] parts)
        {
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i] == null ? String.Empty : parts[i].Trim();
                if (part.Length == 0)
                    continue;
                if (builder.Length > 0)
                    builder.Append(" \u00B7 ");
                builder.Append(part);
            }
            return builder.ToString();
        }
    }
}
