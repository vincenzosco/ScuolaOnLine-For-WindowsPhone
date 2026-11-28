using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ScuolaOnLine.Api;

class AppLogHarness
{
    static int checks;

    /// <summary>Archivio su cartella temporanea: su desktop Isolated Storage non è disponibile.</summary>
    private sealed class FolderStore : IAppLogStore
    {
        private readonly string folder;

        public FolderStore(string folder)
        {
            this.folder = folder;
            Directory.CreateDirectory(folder);
        }

        private string PathFor(string name)
        {
            return Path.Combine(folder, name);
        }

        public string[] ListFiles()
        {
            string[] paths = Directory.GetFiles(folder, "*.log");
            string[] names = new string[paths.Length];
            for (int i = 0; i < paths.Length; i++)
                names[i] = Path.GetFileName(paths[i]);
            return names;
        }

        public bool Exists(string name)
        {
            return File.Exists(PathFor(name));
        }

        public long Length(string name)
        {
            FileInfo info = new FileInfo(PathFor(name));
            return info.Exists ? info.Length : 0;
        }

        public void Append(string name, byte[] bytes)
        {
            using (FileStream stream = new FileStream(PathFor(name), FileMode.Append, FileAccess.Write))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush();
            }
        }

        public string Read(string name)
        {
            return File.Exists(PathFor(name)) ? File.ReadAllText(PathFor(name), Encoding.UTF8) : String.Empty;
        }

        public void Delete(string name)
        {
            if (File.Exists(PathFor(name)))
                File.Delete(PathFor(name));
        }
    }

    static void Check(bool condition, string message)
    {
        checks++;
        if (!condition)
        {
            Console.WriteLine("FALLITO: " + message);
            Environment.Exit(1);
        }
    }

    static int Main()
    {
        string folder = Path.Combine(Path.GetTempPath(), "scuolaonline-log-test-" + Guid.NewGuid().ToString("N"));
        AppLog.UseStore(new FolderStore(folder));

        try
        {
            AppLog.Info("test", "prima riga");
            AppLog.Warn("test", "seconda riga");
            AppLog.Error("test", "errore di prova");

            string content = AppLog.ReadCurrent();
            Check(content.Contains("[INFO ]"), "livello INFO");
            Check(content.Contains("[WARN ]"), "livello WARN");
            Check(content.Contains("[ERROR]"), "livello ERROR");
            Check(content.Contains("prima riga"), "messaggio scritto");
            Check(AppLog.CurrentFilePath.StartsWith("\\log\\scuolaonline-"), "percorso del log");
            Check(AppLog.CurrentFilePath.EndsWith(".log"), "estensione del log");
            Check(AppLog.GetFileNames().Contains(AppLog.CurrentFileName), "file elencato");

            JsonObject payload = new JsonObject();
            payload["m"] = "login";
            payload["username"] = "mario.rossi";
            payload["password"] = "segretissima";
            payload["token"] = "token-abc";
            payload["session"] = "sessione-xyz";

            string described = AppLog.DescribePayload(payload);
            Check(!described.Contains("segretissima"), "password mascherata");
            Check(!described.Contains("token-abc"), "token mascherato");
            Check(!described.Contains("sessione-xyz"), "sessione mascherata");
            Check(described.Contains("password=***"), "segnaposto password");
            Check(described.Contains("username=mario.rossi"), "nome utente visibile");
            Check(described.Contains("m=login"), "metodo visibile");

            JsonObject longValue = new JsonObject();
            longValue["m"] = new string('x', 500);
            Check(AppLog.DescribePayload(longValue).Length < 300, "valori lunghi troncati");

            try
            {
                throw new InvalidOperationException("errore interno di prova");
            }
            catch (Exception ex)
            {
                AppLog.Error("test", "con eccezione", ex);
            }

            content = AppLog.ReadCurrent();
            Check(content.Contains("InvalidOperationException"), "tipo eccezione");
            Check(content.Contains("errore interno di prova"), "messaggio eccezione");

            long size = AppLog.FileSize(AppLog.CurrentFileName);
            Check(size > 0 && size >= content.Length, "dimensione del file");

            // Limite totale: superato il tetto i log vengono cancellati e riscritti.
            Check(AppLog.TotalSize() > 0, "dimensione complessiva");
            Check(Math.Abs(AppLog.LimitMegabytes - 15.0) < 0.001, "limite predefinito 15 MB");

            long originalLimit = AppLog.TotalLimit;
            AppLog.TotalLimit = 4000;
            try
            {
                string big = new string('y', 1500);
                for (int i = 0; i < 6; i++)
                    AppLog.Info("rotation", big);

                string afterReset = AppLog.ReadCurrent();
                Check(afterReset.Contains("Limite di") && afterReset.Contains("cancellati"), "annotazione del reset");
                Check(AppLog.TotalSize() < 4000, "log riparte da zero");
                Check(!afterReset.Contains("prima riga") && !afterReset.Contains("con eccezione"), "vecchi log cancellati");
            }
            finally
            {
                AppLog.TotalLimit = originalLimit;
            }

            AppLog.Clear();
            Check(AppLog.GetFileNames().Count == 0, "cancellazione log");

            AppLog.Info("test", "riparte dopo la pulizia");
            Check(AppLog.ReadCurrent().Contains("riparte dopo la pulizia"), "log ricreato");
        }
        finally
        {
            AppLog.UseStore(null);
            try
            {
                Directory.Delete(folder, true);
            }
            catch
            {
            }
        }

        Console.WriteLine("AppLog: " + checks + " controlli superati.");
        return 0;
    }
}
