using System;
using System.Collections.Generic;
using System.Globalization;
using ScuolaOnLine.Api;

internal static class TileHarness
{
    private static int failures;

    private static void Main()
    {
        DateTime today = DateTime.Today;
        long now = Unix(today.AddHours(9));

        List<object> homework = new List<object>();
        homework.Add(Homework("mat", "<b>Pagina 45</b>", today.AddHours(18), false));
        homework.Add(Homework("ita", "Tema", today.AddDays(1).AddHours(9), false));
        homework.Add(Homework("sto", "Compito vecchio", today.AddDays(-1), false));
        homework.Add(Homework("sci", "Compito fatto", today.AddDays(1), true));

        Dictionary<string, string> subjects = new Dictionary<string, string>();
        subjects["mat"] = "Matematica";
        subjects["ita"] = "Italiano";
        subjects["sto"] = "Storia";
        subjects["sci"] = "Scienze";

        List<object> grades = new List<object>();
        grades.Add(Grade("1", "6.5"));
        grades.Add(Grade("1", "8"));
        grades.Add(Grade("0", "10"));
        grades.Add(Grade("1", "0.5"));

        TileSnapshot snapshot = TileSnapshot.Build(
            "Luca", "A1", "C1", homework, grades, subjects, now, "0080", "luca", 0, null);

        Check(snapshot.TodayCount == 1, "compiti di oggi");
        Check(snapshot.TomorrowCount == 1, "compiti di domani (i fatti sono esclusi)");
        Check(snapshot.Count == 2, "badge con i compiti da fare");
        Check(snapshot.TodayLines.Count == 1 && snapshot.TodayLines[0].Contains("Matematica"), "materia nei compiti di oggi");
        Check(snapshot.MediaVotes == 2, "voti validi (media=1 e peso>=1)");
        Check(snapshot.MediaText == "7,25", "media generale 7,25, era " + snapshot.MediaText);
        Check(snapshot.MediumBackText().Contains("Oggi: 1 compito"), "testo medio: oggi");
        Check(snapshot.MediumBackText().Contains("Domani: 1 compito"), "testo medio: domani");
        Check(snapshot.MediumBackText().Contains("Media 7,25"), "testo medio: media");
        Check(snapshot.WideBackText().Contains("Matematica: Pagina 45"), "testo grande: compito");
        Check(snapshot.IconicContent3 == "Media 7,25", "testo iconic: media");

        string json = Json.Serialize(snapshot.ToJson());
        TileSnapshot copy = TileSnapshot.FromJson(Json.ParseObject(json));
        Check(copy.TodayCount == 1 && copy.TomorrowCount == 1, "serializzazione conteggi");
        Check(copy.MediaText == "7,25" && copy.MediaVotes == 2, "serializzazione media");
        Check(copy.Subjects.ContainsKey("mat") && copy.Subjects["mat"] == "Matematica", "serializzazione materie");
        Check(copy.WideBackText() == snapshot.WideBackText(), "serializzazione testo grande");

        TileSnapshot signedOut = TileSnapshot.SignedOut();
        Check(signedOut.NeedsLogin && signedOut.MediumBackText().Contains("Accedi per vedere compiti e media"), "stato senza login");

        TileSnapshot empty = TileSnapshot.Build("Luca", "A1", "C1", new List<object>(), new List<object>(), subjects, now, "0080", "luca", 0, null);
        Check(empty.TodayCount == 0 && empty.TomorrowCount == 0, "nessun compito");
        Check(empty.MediaText == String.Empty && empty.MediumBackText().Contains("Media n.d."), "media non disponibile");
        Check(empty.MediumBackText().Contains("nessun compito"), "testo senza compiti");

        if (failures > 0)
        {
            Console.WriteLine("TileHarness: " + failures + " verifiche fallite");
            Environment.Exit(1);
        }

        Console.WriteLine("TileHarness: tutte le verifiche superate");
    }

    private static JsonObject Homework(string subject, string description, DateTime due, bool done)
    {
        JsonObject item = new JsonObject();
        item["materia_id"] = subject;
        item["descrizione"] = description;
        item["data_scadenza"] = Unix(due);
        item["fatto"] = done ? 1 : 0;
        return item;
    }

    private static JsonObject Grade(string media, string peso)
    {
        JsonObject item = new JsonObject();
        item["media"] = media;
        item["peso"] = peso;
        return item;
    }

    private static long Unix(DateTime local)
    {
        DateTime epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        return (long)(local.ToUniversalTime() - epoch).TotalSeconds;
    }

    private static void Check(bool condition, string what)
    {
        if (condition)
        {
            Console.WriteLine("TileHarness: OK " + what);
            return;
        }

        failures++;
        Console.WriteLine("TileHarness: FALLITO " + what);
    }
}
