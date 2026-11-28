using System;
using System.Collections.Generic;
using System.Text;
using ScuolaOnLine;
using ScuolaOnLine.Api;

class ApiProtocolHarness
{
    static int checks;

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
        // Payload identico a quello dell'app Android per l'informativa privacy.
        JsonObject payload = new JsonObject();
        payload["m"] = "informativa_privacy";
        payload["s"] = "SOL_0080";
        payload["dan"] = "solApp16";

        string encoded = ApiProtocol.Encode(payload);
        Check(encoded == "eyJtIjoiaW5mb3JtYXRpdmFfcHJpdmFjeSIsInMiOiJTT0xfMDA4MCIsImRhbiI6InNvbEFwcDE2In0=", "base64 del payload");
        Check(encoded == Convert.ToBase64String(Encoding.UTF8.GetBytes(Json.Serialize(payload))), "base64 UTF-8");

        string uri = ApiProtocol.BuildRequestUri(payload);
        Check(uri.StartsWith(ApiProtocol.Endpoint + "?d=", StringComparison.Ordinal), "endpoint richiesta");
        Check(uri.EndsWith("&callback=response", StringComparison.Ordinal), "callback jsonp");
        Check(uri.Contains("%3D"), "base64 codificato in query");

        // Risposta reale incapsulata, con BOM doppio e ';' finale.
        string inner = "{\"success\":1,\"title\":\"Informativa Privacy\"}";
        string inner64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(inner));
        string body = "\uFEFF\uFEFFresponse({\"d\":\"" + inner64 + "\"});";
        Check(ApiProtocol.UnwrapJsonp(body) == "{\"d\":\"" + inner64 + "\"}", "unwrap jsonp");
        Check(ApiProtocol.DecodePayload(body) == inner, "decode payload");
        JsonObject decoded = ApiProtocol.DecodeResponse(body);
        Check(decoded.GetString("title") == "Informativa Privacy", "titolo risposta");
        Check(decoded.GetInt("success", 0) == 1, "success risposta");

        Check(ApiProtocol.IsSessionExpired(Parse("{'success':999}")), "sessione scaduta");
        Check(!ApiProtocol.IsSessionExpired(Parse("{'success':1}")), "sessione valida");

        Check(!ApiProtocol.RequiresUserId("login"), "login senza uid");
        Check(!ApiProtocol.RequiresUserId("message_in"), "message_in senza uid");
        Check(ApiProtocol.RequiresUserId("get_voti"), "get_voti con uid");

        Check(ApiProtocol.BuildRequestUri(payload).Contains("callback=response"), "callback presente");

        // Parser JSON: tipi, escape, array e annidamenti.
        JsonObject parsed = Parse(
            "{\"a\":1,\"b\":-2.5,\"c\":true,\"d\":null,\"e\":\"x\\n\\u00e0\",\"f\":[1,2,{\"g\":\"h\"}],\"h\":{}}");
        Check(parsed.GetInt("a", 0) == 1, "intero");
        Check(Math.Abs(Json.AsDouble(parsed["b"], 0) + 2.5) < 0.0001, "decimale");
        Check(parsed.GetBool("c", false), "booleano");
        Check(parsed["d"] == null, "null");
        Check(parsed.GetString("e") == "x\n\u00e0", "escape stringa");
        Check(parsed.GetArray("f").Count == 3, "array");
        Check(Json.AsObject(parsed.GetArray("f")[2]).GetString("g") == "h", "oggetto in array");

        // Serializzazione: caratteri speciali e unicode.
        JsonObject toWrite = new JsonObject();
        toWrite["q"] = "virgolette \" e \\ barra";
        toWrite["n"] = 42L;
        toWrite["l"] = new List<object> { true, null, "x" };
        string serialized = Json.Serialize(toWrite);
        Check(serialized.Contains("\\\"") && serialized.Contains("\\\\"), "escape in serializzazione");
        JsonObject roundTrip = Json.ParseObject(serialized);
        Check(roundTrip.GetString("q") == "virgolette \" e \\ barra", "roundtrip stringa");
        Check(roundTrip.GetLong("n", 0) == 42, "roundtrip numero");

        // Descrizioni HTML -> testo.
        Check(HtmlText.ToPlainText("<p>Ciao&agrave;<br>mondo</p>") == "Ciao\u00E0\nmondo", "html semplice");
        Check(HtmlText.ToSingleLine("<div>uno</div><div>due</div>").Contains("uno due"), "html su una riga");
        Check(HtmlText.ToPlainText("a &amp; b &quot;c&quot;") == "a & b \"c\"", "entita html");

        Console.WriteLine("ApiProtocol: " + checks + " controlli superati.");
        return 0;
    }

    // Piccolo aiuto per scrivere i casi di test in modo leggibile.
    static JsonObject Parse(string text)
    {
        return Json.ParseObject(text.Replace('\'', '"'));
    }
}
