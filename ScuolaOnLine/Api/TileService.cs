using System;
using System.Collections.Generic;
using Microsoft.Phone.Scheduler;

namespace ScuolaOnLine.Api
{
    /// <summary>
    /// Aggiornamento della tile: subito quando l'app carica i dati e circa ogni
    /// 30 minuti con un PeriodicTask (Windows Phone 8 non supporta 15 minuti).
    /// </summary>
    internal static class TileService
    {
        public const string TaskName = "ScuolaOnLineTile";
        public const string TaskDescription = "Aggiorna compiti e media nella tile.";

        public static bool IsAgentEnabled
        {
            get
            {
                try
                {
                    return ScheduledActionService.Find(TaskName) is PeriodicTask;
                }
                catch
                {
                    return false;
                }
            }
        }

        public static bool EnsureAgent()
        {
            try
            {
                if (IsAgentEnabled)
                    return true;

                PeriodicTask task = new PeriodicTask(TaskName);
                task.Description = TaskDescription;
                ScheduledActionService.Add(task);
                AppLog.Info("tile", "Aggiornamento automatico attivato (circa ogni 30 minuti)");
                return true;
            }
            catch (Exception ex)
            {
                AppLog.Error("tile", "Attivazione dell'aggiornamento automatico non riuscita", ex);
                return false;
            }
        }

        public static void RemoveAgent()
        {
            try
            {
                if (IsAgentEnabled)
                {
                    ScheduledActionService.Remove(TaskName);
                    AppLog.Info("tile", "Aggiornamento automatico disattivato");
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("tile", "Disattivazione dell'aggiornamento automatico non riuscita", ex);
            }
        }

        /// <summary>
        /// Usa la sessione già aperta dall'app (nessun nuovo login) e salva il
        /// riepilogo. L'aggiornamento delle tile va fatto sul thread di interfaccia
        /// perché l'app può ridisegnare prima le immagini del template Cycle.
        /// </summary>
        public static TileSnapshot RefreshNow(ScuolaOnLineClient client, ChildInfo child, ClassInfo cls, long periodStart)
        {
            if (client == null || client.Session == null || child == null || cls == null || String.IsNullOrEmpty(cls.Id))
                return null;

            long from = periodStart > 0 ? periodStart : SchoolYearStart();
            ApiResult homework = client.GetHomework(child.Id, cls.Id);
            ApiResult grades = client.GetGrades(child.Id, cls.Id, from);

            if (!homework.Ok && !grades.Ok)
            {
                AppLog.Warn("tile", "Tile non aggiornata: compiti e voti non disponibili. " + homework.Error + " | " + grades.Error);
                return null;
            }

            TileSnapshot snapshot = TileSnapshot.Build(
                child.Name,
                child.Id,
                cls.Id,
                homework.Ok ? homework.Items : new List<object>(),
                grades.Ok ? grades.Items : new List<object>(),
                SubjectsOf(cls),
                TileSnapshot.NowUnix(),
                client.SchoolCode,
                client.Session.Username,
                from,
                null);

            TileState.Save(snapshot);
            AppLog.Info("tile", "Tile aggiornata: oggi=" + snapshot.TodayCount + " domani=" + snapshot.TomorrowCount +
                                " media=" + snapshot.MediaText);
            return snapshot;
        }

        /// <summary>
        /// Eseguito dall'agente periodico: rilegge le credenziali cifrate, fa un
        /// login nuovo (la sessione in memoria non esiste in un altro processo) e
        /// aggiorna la tile. Deve restare sotto i 25 secondi concessi dal sistema.
        /// </summary>
        public static void RefreshInBackground()
        {
            Credentials credentials;
            if (!CredentialStore.TryLoad(out credentials))
            {
                // Senza credenziali salvate la tile invita ad accedere; se il file
                // esiste ma non è decifrabile (DPAPI) si lascia l'ultimo dato buono.
                if (!CredentialStore.HasStoredCredentials)
                    TileUpdater.Apply(TileSnapshot.SignedOut());
                return;
            }

            ScuolaOnLineClient client = new ScuolaOnLineClient();
            // L'agente ha 25 secondi in tutto: con piu' chiamate il limite va
            // diviso, altrimenti il sistema lo interrompe prima di aggiornare.
            client.TimeoutMilliseconds = 4000;

            ApiResult login = client.Login(credentials.SchoolCode, credentials.Username, credentials.Password);
            if (!login.Ok)
            {
                AppLog.Warn("tile", "Aggiornamento in background: login non riuscito. " + login.Error);
                if (TileState.Load() == null)
                    TileUpdater.Apply(TileSnapshot.ErrorSnapshot(login.Error));
                return;
            }

            TileSnapshot cached = TileState.Load();
            string childId = cached == null ? null : cached.ChildId;
            string classId = cached == null ? null : cached.ClassId;
            string childName = cached == null ? null : cached.ChildName;
            long periodStart = cached == null ? 0 : cached.PeriodStart;
            Dictionary<string, string> subjects = cached == null
                ? new Dictionary<string, string>(StringComparer.Ordinal)
                : cached.Subjects;

            if (String.IsNullOrEmpty(childId) || String.IsNullOrEmpty(classId))
            {
                childId = null;
                ApiResult children = client.GetChildren();
                if (children.Ok)
                {
                    List<object> figli = children.Object.GetList("figli");
                    if (figli.Count > 0)
                    {
                        JsonObject first = Json.AsObject(figli[0]);
                        childId = first.GetString("id");
                        childName = first.GetString("nome");
                    }
                }

                if (String.IsNullOrEmpty(childId) && client.Session != null &&
                    String.Equals(client.Session.Ruolo, "Alunni", StringComparison.OrdinalIgnoreCase))
                {
                    childId = (client.Session.Code ?? String.Empty).Replace("A", String.Empty);
                    childName = client.Session.Nome;
                }

                if (!String.IsNullOrEmpty(childId))
                {
                    ApiResult classes = client.GetClasses(childId);
                    if (classes.Ok)
                    {
                        ClassInfo info = FirstClass(classes.Object);
                        if (info != null)
                        {
                            classId = info.Id;
                            subjects = SubjectsOf(info);
                            if (periodStart <= 0)
                                periodStart = PeriodStartOf(info);
                        }
                    }
                }
            }

            if (String.IsNullOrEmpty(childId) || String.IsNullOrEmpty(classId))
            {
                AppLog.Warn("tile", "Aggiornamento in background: alunno o classe non disponibili");
                return;
            }

            if (periodStart <= 0)
                periodStart = SchoolYearStart();

            ApiResult homework = client.GetHomework(childId, classId);
            ApiResult grades = client.GetGrades(childId, classId, periodStart);
            if (!homework.Ok || !grades.Ok)
            {
                AppLog.Warn("tile", "Aggiornamento in background non completato: compiti=" + homework.Ok +
                                    " voti=" + grades.Ok + ". " + homework.Error + " | " + grades.Error);
                return;
            }

            TileSnapshot snapshot = TileSnapshot.Build(
                childName,
                childId,
                classId,
                homework.Items,
                grades.Items,
                subjects,
                TileSnapshot.NowUnix(),
                credentials.SchoolCode,
                credentials.Username,
                periodStart,
                null);

            TileState.Save(snapshot);
            TileUpdater.Apply(snapshot);
            AppLog.Info("tile", "Agente: tile aggiornata (oggi=" + snapshot.TodayCount + ", domani=" +
                                snapshot.TomorrowCount + ", media=" + snapshot.MediaText + ")");
        }

        public static Dictionary<string, string> SubjectsOf(ClassInfo cls)
        {
            Dictionary<string, string> subjects = new Dictionary<string, string>(StringComparer.Ordinal);
            if (cls == null)
                return subjects;

            for (int i = 0; i < cls.Subjects.Count; i++)
            {
                SubjectInfo subject = cls.Subjects[i];
                if (!String.IsNullOrEmpty(subject.Id))
                    subjects[subject.Id] = subject.Label ?? String.Empty;
            }
            return subjects;
        }

        public static long SchoolYearStart()
        {
            DateTime now = DateTime.Now;
            int year = now.Month >= 9 ? now.Year : now.Year - 1;
            DateTime start = new DateTime(year, 9, 1, 0, 0, 0, DateTimeKind.Local);
            DateTime epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            return (long)(start.ToUniversalTime() - epoch).TotalSeconds;
        }

        private static long PeriodStartOf(ClassInfo info)
        {
            if (info != null && info.Periods.Count > 0 && info.Periods[0].Start > 0)
                return info.Periods[0].Start;
            return SchoolYearStart();
        }

        private static ClassInfo FirstClass(JsonObject root)
        {
            foreach (KeyValuePair<string, object> pair in root)
            {
                List<object> list = Json.AsArray(pair.Value);
                if (list.Count > 0)
                    return ClassInfo.FromJson(Json.AsObject(list[0]));
            }
            return null;
        }
    }
}
