using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.IsolatedStorage;
using System.Text;

namespace ScuolaOnLine.Api
{
    /// <summary>Archivio dei file di log. Su telefono è lo spazio isolato dell'app.</summary>
    internal interface IAppLogStore
    {
        string[] ListFiles();
        bool Exists(string name);
        long Length(string name);
        void Append(string name, byte[] bytes);
        string Read(string name);
        void Delete(string name);
    }

    /// <summary>
    /// Implementazione reale: Isolated Storage, l'unica cartella scrivibile da
    /// Windows Phone 8. Lo script tools\esporta-log.ps1 copia questi file in
    /// %USERPROFILE%\Downloads\ScuolaOnLine-log sul PC.
    /// </summary>
    internal sealed class IsolatedStorageLogStore : IAppLogStore
    {
        private const string Folder = AppLog.FolderName;

        public string[] ListFiles()
        {
            using (IsolatedStorageFile store = IsolatedStorageFile.GetUserStoreForApplication())
            {
                if (!store.DirectoryExists(Folder))
                    return new string[0];
                return store.GetFileNames(Folder + "\\*.log");
            }
        }

        public bool Exists(string name)
        {
            using (IsolatedStorageFile store = IsolatedStorageFile.GetUserStoreForApplication())
                return store.FileExists(PathFor(name));
        }

        public long Length(string name)
        {
            using (IsolatedStorageFile store = IsolatedStorageFile.GetUserStoreForApplication())
            {
                if (!store.FileExists(PathFor(name)))
                    return 0;
                using (IsolatedStorageFileStream stream = store.OpenFile(PathFor(name), FileMode.Open, FileAccess.Read))
                    return stream.Length;
            }
        }

        public void Append(string name, byte[] bytes)
        {
            using (IsolatedStorageFile store = IsolatedStorageFile.GetUserStoreForApplication())
            {
                if (!store.DirectoryExists(Folder))
                    store.CreateDirectory(Folder);
                using (IsolatedStorageFileStream stream = store.OpenFile(PathFor(name), FileMode.Append, FileAccess.Write))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush();
                }
            }
        }

        public string Read(string name)
        {
            using (IsolatedStorageFile store = IsolatedStorageFile.GetUserStoreForApplication())
            {
                if (!store.FileExists(PathFor(name)))
                    return String.Empty;
                using (IsolatedStorageFileStream stream = store.OpenFile(PathFor(name), FileMode.Open, FileAccess.Read))
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                    return reader.ReadToEnd();
            }
        }

        public void Delete(string name)
        {
            using (IsolatedStorageFile store = IsolatedStorageFile.GetUserStoreForApplication())
            {
                if (store.FileExists(PathFor(name)))
                    store.DeleteFile(PathFor(name));
            }
        }

        private static string PathFor(string name)
        {
            return Folder + "\\" + name;
        }
    }

    /// <summary>
    /// Log dettagliato su file con rotazione e mascheramento dei dati sensibili.
    /// Non solleva mai eccezioni: un problema di logging non deve rompere l'app.
    /// </summary>
    internal static class AppLog
    {
        public const string FolderName = "log";
        private const int MaxValueLength = 160;

        /// <summary>
        /// Limite complessivo dei log (15 MB) valido in Debug e in Release.
        /// Superato il limite i file vengono cancellati e riscritti da capo.
        /// </summary>
        public static long TotalLimit = 15L * 1024 * 1024;

        private static readonly object gate = new object();
        private static IAppLogStore store = new IsolatedStorageLogStore();

        private static readonly string[] SecretKeys =
        {
            "password", "pwd", "pass", "opw", "npw", "token", "session", "codesession"
        };

        /// <summary>Cartella dei log, relativa allo spazio isolato dell'app.</summary>
        public static string FolderPath
        {
            get { return "\\" + FolderName; }
        }

        public static string CurrentFileName
        {
            get { return "scuolaonline-" + DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".log"; }
        }

        public static string CurrentFilePath
        {
            get { return FolderPath + "\\" + CurrentFileName; }
        }

        public static string LogHintShort
        {
            get { return "Dettagli nel log: " + CurrentFilePath + " (menu Log nell'app)."; }
        }

        public static string LogHint
        {
            get { return LogHintShort + " Sul PC copia i file nella cartella Download con tools\\esporta-log.ps1."; }
        }

        public static double LimitMegabytes
        {
            get { return TotalLimit / 1048576.0; }
        }

        /// <summary>Dimensione complessiva dei file di log, in byte.</summary>
        public static long TotalSize()
        {
            try
            {
                lock (gate)
                {
                    return TotalSizeLocked();
                }
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>Sostituisce l'archivio (usato dai test); null ripristina Isolated Storage.</summary>
        public static void UseStore(IAppLogStore custom)
        {
            lock (gate)
            {
                store = custom ?? new IsolatedStorageLogStore();
            }
        }

        public static void Info(string category, string message)
        {
            Write("INFO ", category, message);
        }

        public static void Warn(string category, string message)
        {
            Write("WARN ", category, message);
        }

        public static void Error(string category, string message)
        {
            Write("ERROR", category, message);
        }

        public static void Error(string category, string message, Exception exception)
        {
            string detail = message;
            if (exception != null)
                detail += "\n" + Describe(exception);
            Write("ERROR", category, detail);
        }

        /// <summary>Registra una richiesta API con i campi sensibili mascherati.</summary>
        public static void ApiRequest(string method, JsonObject payload)
        {
            Info("api", "\u2192 " + method + " " + DescribePayload(payload));
        }

        public static void ApiResponse(string method, ApiResult result, long elapsedMs)
        {
            if (result == null)
            {
                Warn("api", "\u2190 " + method + " nessun risultato");
                return;
            }

            if (!result.Ok)
            {
                Error("api", "\u2190 " + method + " FALLITA in " + elapsedMs + " ms: " + result.Error);
                return;
            }

            JsonObject obj = result.Root as JsonObject;
            string outcome = obj == null
                ? result.Items.Count + " elementi"
                : "success=" + obj.GetInt("success", 1);
            Info("api", "\u2190 " + method + " " + outcome + " in " + elapsedMs + " ms");
        }

        public static string DescribePayload(JsonObject payload)
        {
            if (payload == null)
                return "";

            StringBuilder builder = new StringBuilder();
            foreach (KeyValuePair<string, object> pair in payload)
            {
                if (builder.Length > 0)
                    builder.Append(' ');
                builder.Append(pair.Key).Append('=');

                if (IsSecret(pair.Key))
                {
                    builder.Append("***");
                    continue;
                }

                string value = Json.AsString(pair.Value);
                value = value.Replace("\n", " ").Replace("\r", " ");
                if (value.Length > MaxValueLength)
                    value = value.Substring(0, MaxValueLength) + "\u2026";
                builder.Append(value);
            }
            return builder.ToString();
        }

        private static bool IsSecret(string key)
        {
            if (String.IsNullOrEmpty(key))
                return false;
            for (int i = 0; i < SecretKeys.Length; i++)
            {
                if (String.Equals(SecretKeys[i], key, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public static List<string> GetFileNames()
        {
            List<string> names = new List<string>();
            try
            {
                lock (gate)
                {
                    names.AddRange(store.ListFiles());
                }
            }
            catch (Exception ex)
            {
                Write("ERROR", "log", "Lettura elenco log fallita: " + Describe(ex));
            }

            names.Sort();
            names.Reverse();
            return names;
        }

        public static string ReadCurrent()
        {
            return ReadFile(CurrentFileName);
        }

        public static string ReadFile(string name)
        {
            if (String.IsNullOrEmpty(name))
                return "";

            try
            {
                lock (gate)
                {
                    return store.Read(name);
                }
            }
            catch (Exception ex)
            {
                Write("ERROR", "log", "Lettura log fallita: " + Describe(ex));
                return "";
            }
        }

        public static long FileSize(string name)
        {
            try
            {
                lock (gate)
                {
                    return store.Length(name);
                }
            }
            catch
            {
                return 0;
            }
        }

        public static void Clear()
        {
            try
            {
                lock (gate)
                {
                    string[] files = store.ListFiles();
                    for (int i = 0; i < files.Length; i++)
                        store.Delete(files[i]);
                }
            }
            catch (Exception ex)
            {
                Write("ERROR", "log", "Cancellazione log fallita: " + Describe(ex));
            }
        }

        public static string Describe(Exception exception)
        {
            if (exception == null)
                return "";

            StringBuilder builder = new StringBuilder();
            Exception current = exception;
            int depth = 0;
            while (current != null && depth < 4)
            {
                if (depth > 0)
                    builder.Append("\n  causato da: ");
                builder.Append(current.GetType().Name).Append(": ").Append(current.Message);
                if (!String.IsNullOrEmpty(current.StackTrace))
                    builder.Append("\n").Append(current.StackTrace);
                current = current.InnerException;
                depth++;
            }
            return builder.ToString();
        }

        private static void Write(string level, string category, string message)
        {
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(FormatLine(level, category, message, DateTime.Now));

                lock (gate)
                {
                    string name = CurrentFileName;
                    long total = TotalSizeLocked();
                    if (total + bytes.Length > TotalLimit)
                    {
                        // Limite raggiunto: si riparte da zero e si annota il reset.
                        DeleteAllLocked();
                        string notice = "Limite di " + LimitMegabytes.ToString("0", CultureInfo.InvariantCulture) +
                                        " MB raggiunto: log precedenti cancellati.";
                        store.Append(name, Encoding.UTF8.GetBytes(FormatLine("WARN ", "log", notice, DateTime.Now)));
                    }

                    store.Append(name, bytes);
                }
            }
            catch
            {
                // Il log non deve mai far fallire l'app.
            }
        }

        private static string FormatLine(string level, string category, string message, DateTime when)
        {
            return when.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture) +
                   " [" + level + "] " + Pad(category) + " " + (message ?? "") + "\r\n";
        }

        private static long TotalSizeLocked()
        {
            string[] files = store.ListFiles();
            long total = 0;
            for (int i = 0; i < files.Length; i++)
            {
                try
                {
                    total += store.Length(files[i]);
                }
                catch
                {
                }
            }
            return total;
        }

        private static void DeleteAllLocked()
        {
            string[] files = store.ListFiles();
            for (int i = 0; i < files.Length; i++)
            {
                try
                {
                    store.Delete(files[i]);
                }
                catch
                {
                }
            }
        }

        private static string Pad(string category)
        {
            string value = category ?? "app";
            if (value.Length >= 6)
                return value;
            return value + new string(' ', 6 - value.Length);
        }
    }
}
