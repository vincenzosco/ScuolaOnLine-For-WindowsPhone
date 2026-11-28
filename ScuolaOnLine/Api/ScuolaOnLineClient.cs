using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;

namespace ScuolaOnLine.Api
{
    /// <summary>Dati restituiti dal metodo "login" e riusati in ogni chiamata.</summary>
    internal sealed class UserSession
    {
        public string Code { get; set; }
        public string Username { get; set; }
        public string Nome { get; set; }
        public string Cognome { get; set; }
        public string Ruolo { get; set; }
        public string Email { get; set; }
        public string Cellulare { get; set; }
        public string Token { get; set; }
        public string Session { get; set; }
        public string CodeSession { get; set; }
        public string CodiceSgr { get; set; }
        public string UserKey { get; set; }
        public bool PrimoLogin { get; set; }
        public long DataNascita { get; set; }

        public bool IsStaff
        {
            get { return !String.Equals(Ruolo, "Alunni", StringComparison.OrdinalIgnoreCase); }
        }

        public static UserSession FromJson(JsonObject obj)
        {
            UserSession session = new UserSession();
            session.Code = obj.GetString("Code");
            session.Username = obj.GetString("Username");
            session.Nome = obj.GetString("Nome");
            session.Cognome = obj.GetString("Cognome");
            session.Ruolo = obj.GetString("Ruolo");
            session.Email = obj.GetString("Email");
            session.Cellulare = obj.GetString("Cellulare");
            session.Token = obj.GetString("Token");
            session.Session = obj.GetString("Session");
            session.CodeSession = obj.GetString("CodeSession");
            session.CodiceSgr = obj.GetString("CodiceSgr");
            session.UserKey = obj.GetString("UserKey");
            session.PrimoLogin = obj.GetBool("PrimoLogin", false);
            session.DataNascita = obj.GetLong("DataNascita", 0);
            return session;
        }
    }

    internal sealed class ApiResult
    {
        public bool Ok { get; set; }
        public bool SessionExpired { get; set; }
        public string Error { get; set; }
        public object Root { get; set; }

        public JsonObject Object
        {
            get { return Json.AsObject(Root); }
        }

        public List<object> Items
        {
            get { return Json.AsArray(Root); }
        }

        public static ApiResult Failure(string message)
        {
            ApiResult result = new ApiResult();
            result.Ok = false;
            result.Error = message;
            return result;
        }
    }

    /// <summary>
    /// Client del protocollo ScuolaOnLine. Le chiamate sono sincrone: le pagine
    /// le eseguono su un thread di background con <see cref="CallAsync"/>.
    /// </summary>
    internal sealed class ScuolaOnLineClient
    {
        private static readonly ScuolaOnLineClient shared = new ScuolaOnLineClient();
        private readonly CookieContainer cookies = new CookieContainer();

        /// <summary>
        /// Tempo massimo per una chiamata. L'agente in background ne ha solo 25
        /// secondi in tutto, quindi lo abbassa prima di iniziare.
        /// </summary>
        public int TimeoutMilliseconds = 35000;

        /// <summary>Istanza condivisa da tutte le pagine dell'app.</summary>
        public static ScuolaOnLineClient Shared
        {
            get { return shared; }
        }

        /// <summary>Codice scuola normalizzato a 4 cifre, es. "0080".</summary>
        public string SchoolCode { get; set; }

        public UserSession Session { get; set; }

        /// <summary>Database del tenant inviato nel campo "s", es. "SOL_0080".</summary>
        public string Database
        {
            get
            {
                string code = NormalizeSchoolCode(SchoolCode);
                return String.IsNullOrEmpty(code) ? null : "SOL_" + code;
            }
        }

        public static string NormalizeSchoolCode(string value)
        {
            if (value == null)
                return null;
            string text = value.Trim();
            if (text.StartsWith("SOL_", StringComparison.OrdinalIgnoreCase))
                text = text.Substring(4);
            if (text.Length == 0)
                return null;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] < '0' || text[i] > '9')
                    return null;
            }
            if (text.Length > 4)
                return null;
            return text.PadLeft(4, '0');
        }

        public void ClearSession()
        {
            Session = null;
        }

        // ------------------------------------------------------------------
        // Login
        // ------------------------------------------------------------------

        public ApiResult Login(string schoolCode, string username, string password)
        {
            string code = NormalizeSchoolCode(schoolCode);
            if (code == null)
                return ApiResult.Failure("Inserisci un codice scuola numerico (max 4 cifre).");
            if (String.IsNullOrEmpty(username) || String.IsNullOrEmpty(password))
                return ApiResult.Failure("Inserisci nome utente e password.");

            SchoolCode = code;
            JsonObject payload = Create("login");
            payload["username"] = username.Trim();
            payload["password"] = password;

            ApiResult result = Call(payload);
            if (!result.Ok)
                return result;

            JsonObject data = result.Object;
            if (data.GetInt("success", 0) != 1)
            {
                string description = data.GetString("description");
                AppLog.Warn("auth", "Login non riuscito per " + username + ": " + description);
                return ApiResult.Failure(String.IsNullOrEmpty(description) ? "Login non riuscito." : description);
            }

            UserSession session = UserSession.FromJson(data);
            if (String.IsNullOrEmpty(session.Ruolo))
                return ApiResult.Failure("Il profilo restituito non contiene il ruolo.");
            if (!String.Equals(session.Ruolo, "Alunni", StringComparison.OrdinalIgnoreCase) &&
                !String.Equals(session.Ruolo, "Responsabili", StringComparison.OrdinalIgnoreCase))
            {
                AppLog.Warn("auth", "Profilo non autorizzato: ruolo=" + session.Ruolo);
                return ApiResult.Failure("Profilo non autorizzato: l'app è riservata ad alunni e genitori.");
            }

            Session = session;
            AppLog.Info("auth", "Login riuscito: " + code + " utente=" + session.Username + " ruolo=" + session.Ruolo +
                        " code=" + session.Code);
            return result;
        }

        public void LoginAsync(string schoolCode, string username, string password, Action<ApiResult> done)
        {
            RunAsync(delegate { return Login(schoolCode, username, password); }, done);
        }

        // ------------------------------------------------------------------
        // Contesto utente
        // ------------------------------------------------------------------

        public ApiResult GetChildren()
        {
            JsonObject payload = Create("get_figli_id");
            payload["uid"] = Session == null ? null : Session.Code;
            return Call(payload);
        }

        public ApiResult GetClasses(string childIds)
        {
            JsonObject payload = Create("get_classi");
            payload["uids"] = childIds;
            return Call(payload);
        }

        public ApiResult GetBadge()
        {
            JsonObject payload = Create("get_badge");
            payload["rol"] = Session == null ? null : Session.Ruolo;
            return Call(payload);
        }

        public ApiResult GetMenu(string deviceToken)
        {
            JsonObject payload = Create("get_menu");
            payload["uid"] = Session == null ? null : Session.Code;
            payload["tok"] = deviceToken ?? ">";
            return Call(payload);
        }

        public ApiResult GetSchoolCode()
        {
            JsonObject payload = Create("get_school_code");
            payload["uid"] = Session == null ? null : Session.Code;
            payload["rol"] = Session == null ? null : Session.Ruolo;
            return Call(payload);
        }

        // ------------------------------------------------------------------
        // Home
        // ------------------------------------------------------------------

        public ApiResult GetTodayTomorrow(string childId)
        {
            JsonObject payload = Create("get_oggi_domani");
            payload["rol"] = Session == null ? null : Session.Ruolo;
            payload["aid"] = childId;
            return Call(payload);
        }

        public ApiResult GetRegister(string childId, string classId, DateTime day)
        {
            JsonObject payload = Create("get_giornata");
            payload["fid"] = childId;
            payload["cid"] = classId;
            payload["t"] = day.Day + "-" + day.Month + "-" + day.Year;
            return Call(payload);
        }

        public ApiResult GetClassLessons(string childId, string classId)
        {
            JsonObject payload = Create("get_class_lex");
            payload["fid"] = childId;
            payload["cid"] = classId;
            payload["uid"] = Session == null ? null : Session.Code;
            return Call(payload);
        }

        public ApiResult GetLesson(string lessonId)
        {
            JsonObject payload = Create("get_lezione");
            payload["lid"] = lessonId;
            return Call(payload);
        }

        public ApiResult GetHomework(string childId, string classId)
        {
            JsonObject payload = Create("get_compiti");
            payload["fid"] = childId;
            payload["cid"] = classId;
            return Call(payload);
        }

        public ApiResult GetHomeworkDetail(string childId, string homeworkId)
        {
            JsonObject payload = Create("get_compito");
            payload["fid"] = childId;
            payload["coid"] = homeworkId;
            return Call(payload);
        }

        public ApiResult SetHomeworkDone(string childId, string homeworkId, bool done)
        {
            JsonObject payload = Create("update_compiti");
            payload["fid"] = childId;
            payload["coid"] = homeworkId;
            payload["v"] = done ? 1 : 0;
            return Call(payload);
        }

        // ------------------------------------------------------------------
        // Valutazioni
        // ------------------------------------------------------------------

        public ApiResult GetGrades(string childId, string classId, long fromUnix)
        {
            JsonObject payload = Create("get_voti");
            payload["fid"] = childId;
            // L'app ufficiale parte due giorni prima dell'inizio del periodo.
            payload["ti"] = fromUnix > 172800 ? fromUnix - 172800 : fromUnix;
            payload["tf"] = NowUnix();
            payload["cid"] = classId;
            return Call(payload);
        }

        public ApiResult GetReportCard(string periodId, string childId)
        {
            JsonObject payload = Create("get_quad");
            payload["qua"] = periodId;
            payload["cid"] = childId;
            return Call(payload);
        }

        // ------------------------------------------------------------------
        // Diario e servizi
        // ------------------------------------------------------------------

        public ApiResult GetAbsences(string childId)
        {
            JsonObject payload = Create("get_assenze");
            payload["fid"] = childId;
            payload["t"] = "1-2019"; // valore invariato nell'app ufficiale 2.25.00
            payload["g"] = null;
            return Call(payload);
        }

        public ApiResult GetAbsenceTotals(string childId)
        {
            JsonObject payload = Create("get_tot_assenze");
            payload["fid"] = childId;
            return Call(payload);
        }

        public ApiResult GetNotes(string childId)
        {
            JsonObject payload = Create("get_note");
            payload["fid"] = childId;
            payload["tu"] = (Session != null && String.Equals(Session.Ruolo, "Alunni", StringComparison.OrdinalIgnoreCase)) ? "A" : "R";
            return Call(payload);
        }

        public ApiResult GetNoteDetail(string childId, string noteId)
        {
            JsonObject payload = Create("get_nota");
            payload["noid"] = noteId;
            payload["aid"] = childId;
            payload["tu"] = (Session != null && String.Equals(Session.Ruolo, "Alunni", StringComparison.OrdinalIgnoreCase)) ? "A" : "R";
            return Call(payload);
        }

        public ApiResult GetNotices()
        {
            return Call(Create("get_avvisi"));
        }

        public ApiResult GetNoticeDetail(string noticeId)
        {
            JsonObject payload = Create("get_avviso");
            payload["aid"] = noticeId;
            return Call(payload);
        }

        public ApiResult GetMessagesRecipients()
        {
            JsonObject payload = Create("get_messaggi_destinatari");
            payload["rol"] = (Session != null && String.Equals(Session.Ruolo, "Alunni", StringComparison.OrdinalIgnoreCase)) ? "A" : "R";
            if (Session != null && String.Equals(Session.Ruolo, "Alunni", StringComparison.OrdinalIgnoreCase) && Session.Code != null)
                payload["uid"] = Session.Code.Replace("A", String.Empty);
            return Call(payload);
        }

        public ApiResult GetMessages(string recipientId)
        {
            JsonObject payload = Create("get_messaggi_destinatario");
            payload["did"] = recipientId;
            return Call(payload);
        }

        public ApiResult ReplyMessage(string recipientId, string text)
        {
            JsonObject payload = Create("reply_messaggio");
            payload["did"] = recipientId;
            payload["t"] = text;
            return Call(payload);
        }

        public ApiResult GetDocuments(string childId)
        {
            JsonObject payload = Create("get_documenti");
            payload["aid"] = childId;
            return Call(payload);
        }

        public ApiResult MarkDocumentRead(string documentId)
        {
            JsonObject payload = Create("update_documento");
            payload["usr"] = Session == null ? null : Session.Username;
            payload["nom"] = Session == null ? null : Session.Nome;
            payload["did"] = documentId;
            return Call(payload);
        }

        public ApiResult GetMovements(string childId)
        {
            JsonObject payload = Create("get_movimenti");
            payload["fid"] = childId;
            return Call(payload);
        }

        public ApiResult GetWallet(string childId)
        {
            JsonObject payload = Create("get_borsellino");
            payload["fid"] = childId;
            return Call(payload);
        }

        public ApiResult GetNews()
        {
            return Call(Create("get_news"));
        }

        public ApiResult GetPrivacy()
        {
            JsonObject payload = Create("informativa_privacy");
            if (String.IsNullOrEmpty(Database))
            {
                SchoolCode = "0080";
                payload["s"] = "SOL_0080";
            }
            return Call(payload);
        }

        // ------------------------------------------------------------------
        // Trasporto
        // ------------------------------------------------------------------

        /// <summary>Payload con i campi comuni (m, s, dan, token, session, codeSession).</summary>
        public JsonObject Create(string method)
        {
            JsonObject payload = new JsonObject();
            payload["m"] = method;

            string database = Database;
            if (!String.IsNullOrEmpty(database))
                payload["s"] = database;

            if (Session != null)
            {
                if (!String.IsNullOrEmpty(Session.Token))
                    payload["token"] = Session.Token;
                if (!String.IsNullOrEmpty(Session.Session))
                    payload["session"] = Session.Session;
                if (!String.IsNullOrEmpty(Session.CodeSession))
                    payload["codeSession"] = Session.CodeSession;

                if (ApiProtocol.RequiresUserId(method) && !payload.ContainsKey("uid"))
                    payload["uid"] = Session.Code;
            }

            payload["dan"] = ApiProtocol.AppId;
            return payload;
        }

        public ApiResult Call(JsonObject payload)
        {
            if (payload == null)
                throw new ArgumentNullException("payload");
            if (String.IsNullOrEmpty(Database))
            {
                AppLog.Error("api", "Chiamata senza codice scuola: " + payload.GetString("m"));
                return ApiResult.Failure("Codice scuola mancante.");
            }

            string method = payload.GetString("m");
            AppLog.ApiRequest(method, payload);
            Stopwatch watch = Stopwatch.StartNew();

            string body = null;
            ApiResult result = null;
            try
            {
                body = Download(ApiProtocol.BuildRequestUri(payload));
            }
            catch (WebException ex)
            {
                AppLog.Error("http", method + ": " + AppLog.Describe(ex));
                result = ApiResult.Failure(DescribeNetworkError(ex));
            }
            catch (Exception ex)
            {
                AppLog.Error("http", method + ": " + AppLog.Describe(ex));
                result = ApiResult.Failure("Errore di rete: " + ex.Message);
            }

            if (body != null)
            {
                try
                {
                    object root = Json.Parse(ApiProtocol.DecodePayload(body));
                    result = new ApiResult();
                    result.Root = root;
                    result.Ok = true;

                    JsonObject obj = root as JsonObject;
                    if (obj != null)
                    {
                        int success = obj.GetInt("success", 1);
                        if (success == 999)
                        {
                            result.Ok = false;
                            result.SessionExpired = true;
                            result.Error = "Sessione scaduta: effettua di nuovo il login.";
                        }
                        else if (success == -1)
                        {
                            result.Ok = false;
                            string description = obj.GetString("description");
                            result.Error = String.IsNullOrEmpty(description) ? "Operazione non riuscita." : description;
                        }
                    }
                }
                catch (FormatException ex)
                {
                    AppLog.Error("api", method + ": risposta non decodificabile. " + AppLog.Describe(ex) +
                                  " Corpo: " + Shorten(body, 240));
                    result = ApiResult.Failure("Risposta non valida dal server: " + ex.Message);
                }
            }

            watch.Stop();
            AppLog.ApiResponse(method, result, watch.ElapsedMilliseconds);
            return result ?? ApiResult.Failure("Risposta vuota dal server.");
        }

        private static string Shorten(string value, int max)
        {
            if (String.IsNullOrEmpty(value))
                return "(vuoto)";
            value = value.Replace("\n", " ").Replace("\r", " ");
            return value.Length <= max ? value : value.Substring(0, max) + "\u2026";
        }

        public void CallAsync(JsonObject payload, Action<ApiResult> done)
        {
            RunAsync(delegate { return Call(payload); }, done);
        }

        private static void RunAsync(Func<ApiResult> work, Action<ApiResult> done)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                ApiResult result;
                try
                {
                    result = work();
                }
                catch (Exception ex)
                {
                    result = ApiResult.Failure("Errore imprevisto: " + ex.Message);
                }

                if (done != null)
                    done(result);
            });
        }

        /// <summary>
        /// Download sincrono usato dai worker: su Windows Phone solo il pattern
        /// BeginGetResponse/EndGetResponse è disponibile, quindi la chiamata
        /// asincrona viene attesa su un evento (mai sul thread di interfaccia).
        /// </summary>
        private string Download(string uri)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(uri);
            request.Method = "GET";
            request.CookieContainer = cookies;
            request.UserAgent = "ScuolaOnLine-WP/2.25";
            request.Accept = "*/*";

            string body = null;
            Exception failure = null;
            using (ManualResetEvent completed = new ManualResetEvent(false))
            {
                try
                {
                    request.BeginGetResponse(delegate(IAsyncResult asyncResult)
                    {
                        try
                        {
                            using (HttpWebResponse response = (HttpWebResponse)request.EndGetResponse(asyncResult))
                            using (Stream stream = response.GetResponseStream())
                            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                            {
                                body = reader.ReadToEnd();
                            }
                        }
                        catch (WebException ex)
                        {
                            HttpWebResponse errorResponse = ex.Response as HttpWebResponse;
                            if (errorResponse != null)
                            {
                                try
                                {
                                    using (errorResponse)
                                    using (Stream stream = errorResponse.GetResponseStream())
                                    using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                                    {
                                        string errorBody = reader.ReadToEnd();
                                        if (!String.IsNullOrEmpty(errorBody))
                                        {
                                            if (errorBody.Length > 200)
                                                errorBody = errorBody.Substring(0, 200);
                                            failure = new WebException("HTTP " + (int)errorResponse.StatusCode + ": " + errorBody, ex, ex.Status, ex.Response);
                                            return;
                                        }
                                    }
                                }
                                catch (Exception inner)
                                {
                                    failure = inner;
                                    return;
                                }
                            }
                            failure = ex;
                        }
                        catch (Exception ex)
                        {
                            failure = ex;
                        }
                        finally
                        {
                            completed.Set();
                        }
                    }, null);
                }
                catch (Exception ex)
                {
                    failure = ex;
                    completed.Set();
                }

                if (!completed.WaitOne(TimeoutMilliseconds))
                    throw new WebException("Tempo di risposta scaduto.", WebExceptionStatus.Timeout);
            }

            if (failure != null)
                throw failure;
            if (body == null)
                throw new WebException("Risposta vuota dal server.", WebExceptionStatus.ReceiveFailure);
            return body;
        }

        private static string DescribeNetworkError(WebException ex)
        {
            if (ex.Status == WebExceptionStatus.NameResolutionFailure ||
                ex.Status == WebExceptionStatus.ConnectFailure ||
                ex.Status == WebExceptionStatus.Timeout)
                return "Impossibile raggiungere il server ScuolaOnLine. Controlla la connessione.";

            if (ex.Status == WebExceptionStatus.ProtocolError)
                return "Il server ha risposto con un errore: " + ex.Message;

            return "Errore di rete: " + ex.Message;
        }

        public static long NowUnix()
        {
            DateTime epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            return (long)(DateTime.UtcNow - epoch).TotalSeconds;
        }

        public static DateTime FromUnix(long seconds)
        {
            DateTime epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            return epoch.AddSeconds(seconds).ToLocalTime();
        }

        private static readonly CultureInfo ItalianCulture = new CultureInfo("it-IT");

        public static CultureInfo Italian
        {
            get { return ItalianCulture; }
        }

        public static string FormatDate(long unixSeconds)
        {
            if (unixSeconds <= 0)
                return String.Empty;
            return FromUnix(unixSeconds).ToString("dddd d MMMM yyyy", ItalianCulture);
        }

        public static string FormatShortDate(long unixSeconds)
        {
            if (unixSeconds <= 0)
                return String.Empty;
            return FromUnix(unixSeconds).ToString("dd/MM/yyyy", ItalianCulture);
        }
    }
}
