using System;
using System.IO;
using System.IO.IsolatedStorage;
using System.Security.Cryptography;
using System.Text;

namespace ScuolaOnLine.Api
{
    internal sealed class Credentials
    {
        public string SchoolCode { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
    }

    /// <summary>
    /// Credenziali cifrate con DPAPI (ProtectedData). Servono all'agente in
    /// background per riaccedere al registro e aggiornare la tile; la chiave è
    /// legata all'app e al dispositivo. ESCI dall'app cancella questo file.
    /// </summary>
    internal static class CredentialStore
    {
        private const string FileName = "credentials.dat";
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("ScuolaOnLine.WP8.tile.credentials");

        public static bool HasStoredCredentials
        {
            get
            {
                try
                {
                    using (IsolatedStorageFile store = IsolatedStorageFile.GetUserStoreForApplication())
                        return store.FileExists(FileName);
                }
                catch
                {
                    return false;
                }
            }
        }

        public static bool Save(string schoolCode, string username, string password)
        {
            if (String.IsNullOrEmpty(username) || String.IsNullOrEmpty(password))
                return false;

            try
            {
                string text = (schoolCode ?? String.Empty) + "\n" + username + "\n" + password;
                byte[] encrypted = ProtectedData.Protect(Encoding.UTF8.GetBytes(text), Entropy);

                using (IsolatedStorageFile store = IsolatedStorageFile.GetUserStoreForApplication())
                using (IsolatedStorageFileStream stream = store.OpenFile(FileName, FileMode.Create, FileAccess.Write))
                {
                    stream.Write(encrypted, 0, encrypted.Length);
                    stream.Flush();
                }

                AppLog.Info("auth", "Credenziali salvate cifrate (DPAPI) per l'aggiornamento della tile");
                return true;
            }
            catch (Exception ex)
            {
                AppLog.Error("auth", "Salvataggio delle credenziali cifrate non riuscito", ex);
                return false;
            }
        }

        public static bool TryLoad(out Credentials credentials)
        {
            credentials = null;
            try
            {
                if (!HasStoredCredentials)
                    return false;

                byte[] encrypted;
                using (IsolatedStorageFile store = IsolatedStorageFile.GetUserStoreForApplication())
                using (IsolatedStorageFileStream stream = store.OpenFile(FileName, FileMode.Open, FileAccess.Read))
                {
                    encrypted = new byte[stream.Length];
                    int read = 0;
                    while (read < encrypted.Length)
                    {
                        int chunk = stream.Read(encrypted, read, encrypted.Length - read);
                        if (chunk <= 0)
                            break;
                        read += chunk;
                    }
                }

                byte[] plain = ProtectedData.Unprotect(encrypted, Entropy);
                string text = Encoding.UTF8.GetString(plain, 0, plain.Length);

                int first = text.IndexOf('\n');
                int second = first < 0 ? -1 : text.IndexOf('\n', first + 1);
                if (first < 0 || second < 0)
                    return false;

                Credentials result = new Credentials();
                result.SchoolCode = text.Substring(0, first).Trim();
                result.Username = text.Substring(first + 1, second - first - 1).Trim();
                result.Password = text.Substring(second + 1);
                if (String.IsNullOrEmpty(result.Username) || String.IsNullOrEmpty(result.Password))
                    return false;

                credentials = result;
                return true;
            }
            catch (Exception ex)
            {
                AppLog.Error("auth", "Lettura delle credenziali cifrate non riuscita", ex);
                return false;
            }
        }

        public static void Clear()
        {
            try
            {
                using (IsolatedStorageFile store = IsolatedStorageFile.GetUserStoreForApplication())
                {
                    if (store.FileExists(FileName))
                        store.DeleteFile(FileName);
                }
                AppLog.Info("auth", "Credenziali cifrate cancellate");
            }
            catch (Exception ex)
            {
                AppLog.Error("auth", "Cancellazione delle credenziali cifrate non riuscita", ex);
            }
        }
    }
}
