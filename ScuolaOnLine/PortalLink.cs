using System;
using System.Text.RegularExpressions;

namespace ScuolaOnLine
{
    public static class PortalLink
    {
        private static readonly Regex SchoolCodePattern = new Regex("^(?:SOL_)?([0-9]{1,8})$", RegexOptions.IgnoreCase);

        public static Uri CreateUri(string schoolCode)
        {
            string value = (schoolCode ?? String.Empty).Trim();
            Match match = SchoolCodePattern.Match(value);
            if (!match.Success)
                throw new ArgumentException("Inserisci il codice numerico della scuola.", "schoolCode");

            return new Uri("https://scuolaonline.soluzione-web.it/SOL_" + match.Groups[1].Value + "/", UriKind.Absolute);
        }
    }
}
