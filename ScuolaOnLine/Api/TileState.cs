using System;
using System.IO;
using System.IO.IsolatedStorage;
using System.Text;

namespace ScuolaOnLine.Api
{
    /// <summary>
    /// Ultimo riepilogo scritto nella tile. Vive in Isolated Storage perché deve
    /// essere letto anche dall'agente in background, che è un altro processo.
    /// </summary>
    internal static class TileState
    {
        private const string FileName = "tile-state.json";

        public static TileSnapshot Load()
        {
            try
            {
                using (IsolatedStorageFile store = IsolatedStorageFile.GetUserStoreForApplication())
                {
                    if (!store.FileExists(FileName))
                        return null;

                    using (IsolatedStorageFileStream stream = store.OpenFile(FileName, FileMode.Open, FileAccess.Read))
                    using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                    {
                        string text = reader.ReadToEnd();
                        if (String.IsNullOrEmpty(text))
                            return null;
                        return TileSnapshot.FromJson(Json.ParseObject(text));
                    }
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("tile", "Lettura dello stato della tile non riuscita", ex);
                return null;
            }
        }

        public static void Save(TileSnapshot snapshot)
        {
            if (snapshot == null)
                return;

            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(Json.Serialize(snapshot.ToJson()));
                using (IsolatedStorageFile store = IsolatedStorageFile.GetUserStoreForApplication())
                using (IsolatedStorageFileStream stream = store.OpenFile(FileName, FileMode.Create, FileAccess.Write))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush();
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("tile", "Salvataggio dello stato della tile non riuscito", ex);
            }
        }
    }
}
