using System;
using System.Collections.Generic;

namespace ScuolaOnLine.Api
{
    internal sealed class ChildInfo
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string ClassName { get; set; }

        public string DisplayName
        {
            get
            {
                if (String.IsNullOrEmpty(ClassName))
                    return Name;
                return Name + " (" + ClassName + ")";
            }
        }
    }

    internal sealed class SubjectInfo
    {
        public string Id { get; set; }
        public string Label { get; set; }
    }

    internal sealed class PeriodInfo
    {
        public string Id { get; set; }
        public string Label { get; set; }
        public long Start { get; set; }
        public long End { get; set; }
        public long StartVisible { get; set; }
        public long EndVisible { get; set; }
        public string SingleGrade { get; set; }
    }

    internal sealed class ClassInfo
    {
        public string Id { get; set; }
        public string FullName { get; set; }
        public List<SubjectInfo> Subjects { get; set; }
        public List<PeriodInfo> Periods { get; set; }

        public ClassInfo()
        {
            Subjects = new List<SubjectInfo>();
            Periods = new List<PeriodInfo>();
        }

        public static ClassInfo FromJson(JsonObject obj)
        {
            ClassInfo info = new ClassInfo();
            info.Id = obj.GetString("classe_id");
            info.FullName = obj.GetString("classe_nome_completo");

            // "materie" contiene le materie della classe; "materieTutte" contiene
            // anche le etichette di tutte le materie usate da compiti e voti.
            AddSubjects(info, obj.GetList("materie"));
            AddSubjects(info, obj.GetList("materieTutte"));

            List<object> periods = obj.GetList("periodi");
            for (int i = 0; i < periods.Count; i++)
            {
                JsonObject item = Json.AsObject(periods[i]);
                PeriodInfo period = new PeriodInfo();
                period.Id = item.GetString("id");
                period.Label = item.GetString("label");
                period.Start = item.GetLong("start", 0);
                period.End = item.GetLong("end", 0);
                period.StartVisible = item.GetLong("startVistaPagelle", 0);
                period.EndVisible = item.GetLong("endVistaPagelle", 0);
                period.SingleGrade = item.GetString("votoUnico");
                if (!String.IsNullOrEmpty(period.Id))
                    info.Periods.Add(period);
            }

            return info;
        }

        private static void AddSubjects(ClassInfo info, List<object> items)
        {
            for (int i = 0; i < items.Count; i++)
            {
                JsonObject item = Json.AsObject(items[i]);
                string id = item.GetString("id");
                if (String.IsNullOrEmpty(id))
                    continue;

                string label = item.GetString("label");
                bool known = false;
                for (int s = 0; s < info.Subjects.Count; s++)
                {
                    if (info.Subjects[s].Id != id)
                        continue;

                    known = true;
                    if (String.IsNullOrEmpty(info.Subjects[s].Label) && !String.IsNullOrEmpty(label))
                        info.Subjects[s].Label = label;
                    break;
                }

                if (known)
                    continue;

                SubjectInfo subject = new SubjectInfo();
                subject.Id = id;
                subject.Label = label;
                info.Subjects.Add(subject);
            }
        }
    }

    /// <summary>Stato condiviso fra le pagine dopo il login.</summary>
    internal static class AppState
    {
        private static readonly List<ChildInfo> children = new List<ChildInfo>();
        private static readonly Dictionary<string, ClassInfo> classes = new Dictionary<string, ClassInfo>(StringComparer.Ordinal);
        private static readonly HashSet<string> hiddenModules = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public static IList<ChildInfo> Children
        {
            get { return children; }
        }

        public static string SelectedChildId { get; set; }

        public static ChildInfo SelectedChild
        {
            get
            {
                for (int i = 0; i < children.Count; i++)
                {
                    if (children[i].Id == SelectedChildId)
                        return children[i];
                }
                return children.Count > 0 ? children[0] : null;
            }
        }

        public static ClassInfo SelectedClass
        {
            get
            {
                ClassInfo info;
                if (SelectedChildId != null && classes.TryGetValue(SelectedChildId, out info))
                    return info;
                return null;
            }
        }

        public static void Reset()
        {
            children.Clear();
            classes.Clear();
            hiddenModules.Clear();
            SelectedChildId = null;
        }

        public static void SetChildren(List<ChildInfo> items)
        {
            children.Clear();
            children.AddRange(items);
            if (items.Count > 0 && (SelectedChildId == null || !ContainsChild(SelectedChildId)))
                SelectedChildId = items[0].Id;
        }

        public static void SetClassName(string childId, string className)
        {
            for (int i = 0; i < children.Count; i++)
            {
                if (children[i].Id == childId)
                    children[i].ClassName = className;
            }
        }

        private static bool ContainsChild(string id)
        {
            for (int i = 0; i < children.Count; i++)
            {
                if (children[i].Id == id)
                    return true;
            }
            return false;
        }

        public static void SetClasses(JsonObject root)
        {
            classes.Clear();
            foreach (KeyValuePair<string, object> pair in root)
            {
                List<object> list = Json.AsArray(pair.Value);
                if (list.Count == 0)
                    continue;
                ClassInfo info = ClassInfo.FromJson(Json.AsObject(list[0]));
                classes[pair.Key] = info;
                SetClassName(pair.Key, info.FullName);
            }
        }

        public static void SetHiddenModules(List<object> menu)
        {
            hiddenModules.Clear();
            for (int i = 0; i < menu.Count; i++)
            {
                string name = Json.AsObject(menu[i]).GetString("nome_menu");
                if (!String.IsNullOrEmpty(name))
                    hiddenModules.Add(name);
            }
        }

        public static bool IsModuleHidden(string menuName)
        {
            return !String.IsNullOrEmpty(menuName) && hiddenModules.Contains(menuName);
        }

        public static string SubjectLabel(string subjectId)
        {
            ClassInfo info = SelectedClass;
            if (info == null || String.IsNullOrEmpty(subjectId))
                return String.Empty;

            for (int i = 0; i < info.Subjects.Count; i++)
            {
                if (info.Subjects[i].Id == subjectId)
                    return info.Subjects[i].Label;
            }
            return String.Empty;
        }

        public static long PeriodStart
        {
            get
            {
                ClassInfo info = SelectedClass;
                if (info != null && info.Periods.Count > 0 && info.Periods[0].Start > 0)
                    return info.Periods[0].Start;

                // Inizio anno scolastico corrente come fallback.
                DateTime now = DateTime.Now;
                int year = now.Month >= 9 ? now.Year : now.Year - 1;
                return ScuolaOnLineClient.NowUnix() - (long)(now - new DateTime(year, 9, 1)).TotalSeconds;
            }
        }

        public static PeriodInfo CurrentPeriod
        {
            get
            {
                ClassInfo info = SelectedClass;
                if (info == null || info.Periods.Count == 0)
                    return null;

                long now = ScuolaOnLineClient.NowUnix();
                for (int i = 0; i < info.Periods.Count; i++)
                {
                    PeriodInfo period = info.Periods[i];
                    if (period.StartVisible > 0 && now >= period.StartVisible && (period.EndVisible == 0 || now <= period.EndVisible))
                        return period;
                }
                return info.Periods[0];
            }
        }
    }
}
