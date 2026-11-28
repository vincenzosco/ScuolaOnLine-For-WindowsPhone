using System;
using ScuolaOnLine.Api;

class LiveApiHarness
{
    static int Main()
    {
        ScuolaOnLineClient client = new ScuolaOnLineClient();
        client.SchoolCode = "0080";

        // Payload di sessione: gli stessi campi aggiunti da API() nell'app Android.
        UserSession session = new UserSession();
        session.Code = "R123";
        session.Token = "tok";
        session.Session = "ses";
        session.CodeSession = "code";
        client.Session = session;

        JsonObject grades = client.Create("get_voti");
        if (!Equals(grades["s"], "SOL_0080") || !Equals(grades["dan"], "solApp16"))
        {
            Console.WriteLine("FALLITO: campi comuni");
            return 1;
        }
        if (!Equals(grades["uid"], "R123") || !Equals(grades["token"], "tok") ||
            !Equals(grades["session"], "ses") || !Equals(grades["codeSession"], "code"))
        {
            Console.WriteLine("FALLITO: campi di sessione");
            return 1;
        }

        JsonObject login = client.Create("login");
        if (login.ContainsKey("uid"))
        {
            Console.WriteLine("FALLITO: uid inviato al login");
            return 1;
        }

        client.Session = null;
        ApiResult result = client.GetPrivacy();
        if (!result.Ok)
        {
            if (result.Error != null && result.Error.IndexOf("Impossibile raggiungere", StringComparison.Ordinal) >= 0)
            {
                Console.WriteLine("offline");
                return 2;
            }
            Console.WriteLine("FALLITO: " + result.Error);
            return 1;
        }

        if (result.Object.GetInt("success", 0) != 1)
        {
            Console.WriteLine("FALLITO: success inatteso");
            return 1;
        }

        if (result.Object.GetString("title").Length == 0)
        {
            Console.WriteLine("FALLITO: titolo mancante");
            return 1;
        }

        Console.WriteLine("live ok: " + result.Object.GetString("title"));
        return 0;
    }
}
