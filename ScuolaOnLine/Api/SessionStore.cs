using System;
using System.IO.IsolatedStorage;

namespace ScuolaOnLine.Api
{
    /// <summary>
    /// Ricorda codice scuola e nome utente per precompilare il login. La password
    /// non passa da qui: quando serve all'agente in background viene salvata a
    /// parte, cifrata con DPAPI, in <see cref="CredentialStore"/>.
    /// </summary>
    public static class SessionStore
    {
        private const string SchoolCodeKey = "scuolaonline.schoolcode";
        private const string UsernameKey = "scuolaonline.username";

        private static IsolatedStorageSettings Settings
        {
            get { return IsolatedStorageSettings.ApplicationSettings; }
        }

        public static void SaveLogin(string schoolCode, string username)
        {
            try
            {
                Settings[SchoolCodeKey] = schoolCode ?? String.Empty;
                Settings[UsernameKey] = username ?? String.Empty;
                Settings.Save();
                AppLog.Info("store", "Ricordati codice scuola e nome utente (password non salvata)");
            }
            catch (Exception ex)
            {
                AppLog.Error("store", "Salvataggio preferenze non riuscito", ex);
            }
        }

        public static string LoadSchoolCode()
        {
            return Read(SchoolCodeKey);
        }

        public static string LoadUsername()
        {
            return Read(UsernameKey);
        }

        private static string Read(string key)
        {
            try
            {
                object value;
                return Settings.TryGetValue(key, out value) ? Convert.ToString(value) : String.Empty;
            }
            catch (Exception ex)
            {
                AppLog.Error("store", "Lettura preferenze non riuscita", ex);
                return String.Empty;
            }
        }

        public static void Clear()
        {
            try
            {
                Settings.Remove(SchoolCodeKey);
                Settings.Remove(UsernameKey);
                Settings.Save();
                AppLog.Info("store", "Preferenze di accesso cancellate");
            }
            catch (Exception ex)
            {
                AppLog.Error("store", "Cancellazione preferenze non riuscita", ex);
            }
        }
    }
}
