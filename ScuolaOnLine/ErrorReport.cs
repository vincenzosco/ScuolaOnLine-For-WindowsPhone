using System;
using System.Text;

namespace ScuolaOnLine
{
    /// <summary>
    /// Compone i messaggi di errore mostrati nell'app, aggiungendo sempre il
    /// rimando ai file di log da leggere.
    /// </summary>
    internal static class ErrorReport
    {
        public static string Compose(string context, string detail)
        {
            StringBuilder builder = new StringBuilder();
            if (!String.IsNullOrEmpty(context))
                builder.Append(context.Trim().TrimEnd('.')).Append(": ");
            builder.Append(String.IsNullOrEmpty(detail) ? "operazione non riuscita." : detail.Trim());
            builder.Append("\n\n").Append(Api.AppLog.LogHintShort);
            return builder.ToString();
        }

        public static string Compose(string context, Api.ApiResult result)
        {
            if (result == null)
                return Compose(context, (string)null);
            return Compose(context, result.Error);
        }

        public static string LogHint
        {
            get { return Api.AppLog.LogHint; }
        }

        public static string LogHintShort
        {
            get { return Api.AppLog.LogHintShort; }
        }
    }
}
