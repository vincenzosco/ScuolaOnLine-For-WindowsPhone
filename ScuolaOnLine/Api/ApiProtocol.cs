using System;
using System.Text;

namespace ScuolaOnLine.Api
{
    /// <summary>
    /// Protocollo dell'app ufficiale ScuolaOnLine 2.25.00 (APK apkcube), ricavato
    /// dal bundle Cordova in assets/www/js/essential.js.
    ///
    /// Trasporto
    ///   GET https://scuolaonline.soluzione-web.it/App2/controller.scuola25.php
    ///       ?d=&lt;Base64(UTF-8(JSON))&gt;&amp;callback=response
    ///   Risposta: response({"d":"&lt;Base64(UTF-8(JSON))&gt;"})  (sempre incapsulata,
    ///   con BOM iniziale, anche senza il parametro callback).
    ///
    /// Payload comune a tutte le chiamate
    ///   m      nome del metodo (vedi elenco in ScuolaOnLineClient)
    ///   s      database della scuola, "SOL_" + codice a 4 cifre (es. SOL_0080)
    ///   dan    identificativo applicazione, "solApp16"
    ///   uid    codice utente, aggiunto dopo il login
    ///   token / session / codeSession   credenziali di sessione restituite da login
    ///
    /// La password viaggia solo nella chiamata "login", in chiaro dentro il JSON
    /// base64 (il canale e' HTTPS): non viene mai memorizzata su disco.
    /// </summary>
    internal static class ApiProtocol
    {
        public const string Endpoint = "https://scuolaonline.soluzione-web.it/App2/controller.scuola25.php";
        public const string AppId = "solApp16";
        public const string Callback = "response";

        /// <summary>Metodi che non richiedono il codice utente nel payload.</summary>
        private static readonly string[] SessionFreeMethods =
        {
            "login", "login_valida", "login_recupero_password",
            "message_out", "message_in", "informativa_privacy"
        };

        public static bool RequiresUserId(string method)
        {
            if (String.IsNullOrEmpty(method))
                return true;
            for (int i = 0; i < SessionFreeMethods.Length; i++)
            {
                if (String.Equals(SessionFreeMethods[i], method, StringComparison.Ordinal))
                    return false;
            }
            return true;
        }

        /// <summary>Base64 del JSON UTF-8, come scuOnl.escu() dell'app Android.</summary>
        public static string Encode(JsonObject payload)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(Json.Serialize(payload)));
        }

        /// <summary>URL completo della richiesta, con Base64 codificato in query.</summary>
        public static string BuildRequestUri(JsonObject payload)
        {
            return Endpoint + "?d=" + Uri.EscapeDataString(Encode(payload)) + "&callback=" + Callback;
        }

        /// <summary>Estrae response(...) dal corpo JSONP, tollerando BOM e ';'.</summary>
        public static string UnwrapJsonp(string body)
        {
            if (body == null)
                throw new FormatException("Risposta vuota.");

            string text = body.Trim().TrimStart('\uFEFF').Trim();
            int open = text.IndexOf('(');
            int close = text.LastIndexOf(')');
            if (open < 0 || close <= open)
                throw new FormatException("Risposta JSONP non riconosciuta.");

            return text.Substring(open + 1, close - open - 1).Trim();
        }

        /// <summary>Decodifica il campo "d" della risposta JSONP.</summary>
        public static string DecodePayload(string body)
        {
            JsonObject wrapper = Json.ParseObject(UnwrapJsonp(body));
            string encoded = wrapper.GetString("d");
            if (String.IsNullOrEmpty(encoded))
                throw new FormatException("Risposta senza campo 'd'.");

            byte[] decoded = Convert.FromBase64String(encoded);
            return Encoding.UTF8.GetString(decoded, 0, decoded.Length);
        }

        /// <summary>Risposta completa dell'API come oggetto JSON.</summary>
        public static JsonObject DecodeResponse(string body)
        {
            return Json.ParseObject(DecodePayload(body));
        }

        public static bool IsSessionExpired(JsonObject response)
        {
            return response != null && response.GetInt("success", 0) == 999;
        }
    }
}
