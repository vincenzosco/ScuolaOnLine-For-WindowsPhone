using System;
using System.IO.IsolatedStorage;

namespace ScuolaOnLine.Api
{
    /// <summary>
    /// Ricorda solo codice scuola e nome utente. La password non viene mai
    /// salvata: la sessione vive in memoria e scade alla chiusura dell'app.
    /// </summary>
    public static class SessionStore
    {
        private const string SchoolCodeKey = "scuolaonline.schoolcode";
        private const string UsernameKey = "scuolaonline.username";

        public static void SaveLogin(string schoolCode, string username)
        {
            IsolatedStorageSettings settings = IsolatedStorageSettings.ApplicationSettings;
            settings[SchoolCodeKey] = schoolCode ?? String.Empty;
            settings[UsernameKey] = username ?? String.Empty;
            settings.Save();
        }

        public static string LoadSchoolCode()
        {
            IsolatedStorageSettings settings = IsolatedStorageSettings.ApplicationSettings;
            object value;
            return settings.TryGetValue(SchoolCodeKey, out value) ? Convert.ToString(value) : String.Empty;
        }

        public static string LoadUsername()
        {
            IsolatedStorageSettings settings = IsolatedStorageSettings.ApplicationSettings;
            object value;
            return settings.TryGetValue(UsernameKey, out value) ? Convert.ToString(value) : String.Empty;
        }

        public static void Clear()
        {
            IsolatedStorageSettings settings = IsolatedStorageSettings.ApplicationSettings;
            settings.Remove(SchoolCodeKey);
            settings.Remove(UsernameKey);
            settings.Save();
        }
    }
}
