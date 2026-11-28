using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ScuolaOnLine.Api
{
    /// <summary>
    /// Dati mostrati nella tile: compiti per oggi e per domani e media generale.
    /// Viene serializzato per essere riletto dall'agente in background, che non
    /// condivide la memoria con l'app.
    /// </summary>
    internal sealed class TileSnapshot
    {
        private static readonly CultureInfo Italian = new CultureInfo("it-IT");
        private static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public long UpdatedUnix { get; set; }
        public string ChildName { get; set; }
        public string ChildId { get; set; }
        public string ClassId { get; set; }
        public string SchoolCode { get; set; }
        public string Username { get; set; }
        public long PeriodStart { get; set; }
        public int TodayCount { get; set; }
        public int TomorrowCount { get; set; }
        public List<string> TodayLines { get; set; }
        public List<string> TomorrowLines { get; set; }
        public string MediaText { get; set; }
        public int MediaVotes { get; set; }
        public string Error { get; set; }
        public bool NeedsLogin { get; set; }
        public Dictionary<string, string> Subjects { get; set; }

        public TileSnapshot()
        {
            TodayLines = new List<string>();
            TomorrowLines = new List<string>();
            Subjects = new Dictionary<string, string>(StringComparer.Ordinal);
            MediaText = String.Empty;
        }

        public bool IsError
        {
            get { return !String.IsNullOrEmpty(Error) && !NeedsLogin; }
        }

        /// <summary>Numero sul badge della tile (compiti ancora da fare).</summary>
        public int Count
        {
            get
            {
                int count = TodayCount + TomorrowCount;
                return count > 99 ? 99 : count;
            }
        }

        public string Title
        {
            get { return String.IsNullOrEmpty(ChildName) ? "ScuolaOnLine" : ChildName; }
        }

        public string TodaySummary
        {
            get { return CountLabel(TodayCount); }
        }

        public string TomorrowSummary
        {
            get { return CountLabel(TomorrowCount); }
        }

        public string MediaLine
        {
            get { return "Media " + (String.IsNullOrEmpty(MediaText) ? "n.d." : MediaText); }
        }

        public static string CountLabel(int count)
        {
            if (count <= 0)
                return "nessun compito";
            return count + (count == 1 ? " compito" : " compiti");
        }

        /// <summary>
        /// Costruisce il riepilogo dai dati grezzi dell'API. Sono compresi solo i
        /// compiti non ancora fatti con consegna oggi o domani; la media è quella
        /// dell'app ufficiale (voti con media = 1 e peso >= 1).
        /// </summary>
        public static TileSnapshot Build(
            string childName,
            string childId,
            string classId,
            List<object> homework,
            List<object> grades,
            Dictionary<string, string> subjects,
            long nowUnix,
            string schoolCode,
            string username,
            long periodStart,
            string error)
        {
            TileSnapshot snapshot = new TileSnapshot();
            snapshot.UpdatedUnix = nowUnix;
            snapshot.ChildName = childName;
            snapshot.ChildId = childId;
            snapshot.ClassId = classId;
            snapshot.SchoolCode = schoolCode;
            snapshot.Username = username;
            snapshot.PeriodStart = periodStart;
            snapshot.Error = error;
            snapshot.Subjects = CopySubjects(subjects);

            DateTime today = LocalDate(nowUnix);
            DateTime tomorrow = today.AddDays(1);

            if (homework != null)
            {
                for (int i = 0; i < homework.Count; i++)
                {
                    JsonObject item = Json.AsObject(homework[i]);
                    if (item.GetBool("fatto", false))
                        continue;

                    long due = item.GetLong("data_scadenza", 0);
                    if (due <= 0)
                        continue;

                    DateTime date = LocalDate(due);
                    bool isToday = date == today;
                    if (!isToday && date != tomorrow)
                        continue;

                    string subject = SubjectLabel(item.GetString("materia_id"), subjects);
                    string text = HtmlText.ToSingleLine(item.GetString("descrizione"));
                    if (text.Length == 0)
                        text = HtmlText.ToSingleLine(item.GetString("annotazioni"));

                    string line = subject.Length == 0 ? text : subject + ": " + text;
                    if (line.Length == 0)
                        line = subject.Length == 0 ? "Compito" : subject;

                    if (isToday)
                    {
                        snapshot.TodayCount++;
                        if (snapshot.TodayLines.Count < 2)
                            snapshot.TodayLines.Add(Shorten(line, 44));
                    }
                    else
                    {
                        snapshot.TomorrowCount++;
                        if (snapshot.TomorrowLines.Count < 2)
                            snapshot.TomorrowLines.Add(Shorten(line, 44));
                    }
                }
            }

            double sum = 0;
            int votes = 0;
            if (grades != null)
            {
                for (int i = 0; i < grades.Count; i++)
                {
                    JsonObject item = Json.AsObject(grades[i]);
                    if (!String.Equals(item.GetString("media"), "1", StringComparison.Ordinal))
                        continue;

                    object pesoValue;
                    double peso = item.TryGetValue("peso", out pesoValue) ? Json.AsDouble(pesoValue, 0) : 0;
                    if (peso < 1)
                        continue;

                    sum += peso;
                    votes++;
                }
            }

            snapshot.MediaVotes = votes;
            snapshot.MediaText = votes > 0 ? (sum / votes).ToString("0.00", Italian) : String.Empty;
            return snapshot;
        }

        public static TileSnapshot SignedOut()
        {
            TileSnapshot snapshot = new TileSnapshot();
            snapshot.UpdatedUnix = NowUnix();
            snapshot.NeedsLogin = true;
            return snapshot;
        }

        public static TileSnapshot ErrorSnapshot(string detail)
        {
            return ErrorSnapshot(null, detail);
        }

        private static TileSnapshot ErrorSnapshot(TileSnapshot source, string detail)
        {
            TileSnapshot snapshot = source == null ? new TileSnapshot() : source;
            snapshot.UpdatedUnix = NowUnix();
            snapshot.Error = String.IsNullOrEmpty(detail) ? "Aggiornamento non riuscito." : detail;
            return snapshot;
        }

        public string MediumBackText()
        {
            if (NeedsLogin)
                return "Accedi per vedere compiti e media.\nApri l'app ScuolaOnLine e fai il login.";
            if (IsError)
                return "Aggiornamento non riuscito.\n" + Shorten(Error, 60) + "\nApri l'app per riprovare.";
            return "Oggi: " + TodaySummary + "\nDomani: " + TomorrowSummary + "\n" + MediaLine;
        }

        public string WideBackText()
        {
            if (NeedsLogin)
                return "ACCEDI PER VEDERE COMPITI E MEDIA\nApri l'app ScuolaOnLine e fai il login.";
            if (IsError)
                return "AGGIORNAMENTO NON RIUSCITO\n" + Shorten(Error, 90) + "\nApri l'app per riprovare.";

            StringBuilder builder = new StringBuilder();
            builder.Append("OGGI \u00B7 ").Append(TodaySummary.ToUpperInvariant());
            for (int i = 0; i < TodayLines.Count; i++)
                builder.Append('\n').Append(TodayLines[i]);

            builder.Append("\nDOMANI \u00B7 ").Append(TomorrowSummary.ToUpperInvariant());
            for (int i = 0; i < TomorrowLines.Count; i++)
                builder.Append('\n').Append(TomorrowLines[i]);

            builder.Append('\n').Append(MediaLine);
            if (MediaVotes > 0)
                builder.Append(" \u00B7 ").Append(MediaVotes).Append(MediaVotes == 1 ? " voto" : " voti");
            return builder.ToString();
        }

        public string IconicContent1
        {
            get { return "Oggi: " + TodaySummary; }
        }

        public string IconicContent2
        {
            get { return "Domani: " + TomorrowSummary; }
        }

        public string IconicContent3
        {
            get { return MediaLine; }
        }

        public JsonObject ToJson()
        {
            JsonObject obj = new JsonObject();
            obj["updated"] = UpdatedUnix;
            obj["child"] = ChildName ?? String.Empty;
            obj["childId"] = ChildId ?? String.Empty;
            obj["classId"] = ClassId ?? String.Empty;
            obj["school"] = SchoolCode ?? String.Empty;
            obj["username"] = Username ?? String.Empty;
            obj["period"] = PeriodStart;
            obj["oggi"] = TodayCount;
            obj["domani"] = TomorrowCount;
            obj["oggiLinee"] = ToJsonList(TodayLines);
            obj["domaniLinee"] = ToJsonList(TomorrowLines);
            obj["media"] = MediaText ?? String.Empty;
            obj["mediaVoti"] = MediaVotes;
            obj["error"] = Error ?? String.Empty;
            obj["login"] = NeedsLogin;

            JsonObject subjects = new JsonObject();
            foreach (KeyValuePair<string, string> pair in Subjects)
                subjects[pair.Key] = pair.Value;
            obj["materie"] = subjects;
            return obj;
        }

        public static TileSnapshot FromJson(JsonObject obj)
        {
            TileSnapshot snapshot = new TileSnapshot();
            if (obj == null)
                return snapshot;

            snapshot.UpdatedUnix = obj.GetLong("updated", 0);
            snapshot.ChildName = obj.GetString("child");
            snapshot.ChildId = obj.GetString("childId");
            snapshot.ClassId = obj.GetString("classId");
            snapshot.SchoolCode = obj.GetString("school");
            snapshot.Username = obj.GetString("username");
            snapshot.PeriodStart = obj.GetLong("period", 0);
            snapshot.TodayCount = obj.GetInt("oggi", 0);
            snapshot.TomorrowCount = obj.GetInt("domani", 0);
            snapshot.TodayLines = ToStringList(obj.GetArray("oggiLinee"));
            snapshot.TomorrowLines = ToStringList(obj.GetArray("domaniLinee"));
            snapshot.MediaText = obj.GetString("media");
            snapshot.MediaVotes = obj.GetInt("mediaVoti", 0);
            snapshot.Error = obj.GetString("error");
            snapshot.NeedsLogin = obj.GetBool("login", false);

            JsonObject subjects = obj.GetObject("materie");
            foreach (KeyValuePair<string, object> pair in subjects)
                snapshot.Subjects[pair.Key] = Json.AsString(pair.Value);
            return snapshot;
        }

        public static DateTime FromUnix(long seconds)
        {
            return Epoch.AddSeconds(seconds).ToLocalTime();
        }

        public static long NowUnix()
        {
            return (long)(DateTime.UtcNow - Epoch).TotalSeconds;
        }

        public static DateTime LocalDate(long unix)
        {
            return FromUnix(unix).Date;
        }

        public static string Shorten(string value, int max)
        {
            if (String.IsNullOrEmpty(value))
                return String.Empty;
            value = value.Trim();
            return value.Length <= max ? value : value.Substring(0, max - 1) + "\u2026";
        }

        private static string SubjectLabel(string subjectId, Dictionary<string, string> subjects)
        {
            if (String.IsNullOrEmpty(subjectId))
                return String.Empty;
            string label;
            return subjects != null && subjects.TryGetValue(subjectId, out label) ? label : String.Empty;
        }

        private static Dictionary<string, string> CopySubjects(Dictionary<string, string> subjects)
        {
            Dictionary<string, string> copy = new Dictionary<string, string>(StringComparer.Ordinal);
            if (subjects != null)
            {
                foreach (KeyValuePair<string, string> pair in subjects)
                    copy[pair.Key] = pair.Value;
            }
            return copy;
        }

        private static List<object> ToJsonList(List<string> values)
        {
            List<object> list = new List<object>();
            for (int i = 0; i < values.Count; i++)
                list.Add(values[i]);
            return list;
        }

        private static List<string> ToStringList(List<object> values)
        {
            List<string> list = new List<string>();
            for (int i = 0; i < values.Count; i++)
            {
                string text = Json.AsString(values[i]);
                if (!String.IsNullOrEmpty(text))
                    list.Add(text);
            }
            return list;
        }
    }
}
