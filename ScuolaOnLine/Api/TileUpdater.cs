using System;
using System.Collections.Generic;
using System.IO.IsolatedStorage;
using System.Windows.Media;
using Microsoft.Phone.Shell;

namespace ScuolaOnLine.Api
{
    internal enum TileKind
    {
        Primary,
        Flip,
        Iconic,
        Cycle
    }

    /// <summary>
    /// Aggiorna la tile principale e le tile aggiuntive nei tre template WP8
    /// (Flip, Iconic, Cycle). Funziona anche dentro l'agente in background.
    /// </summary>
    internal static class TileUpdater
    {
        public const string FlipNavigation = "/MainPage.xaml?tile=flip";
        public const string IconicNavigation = "/MainPage.xaml?tile=iconic";
        public const string CycleNavigation = "/MainPage.xaml?tile=cycle";

        private static readonly Uri FlipUri = new Uri(FlipNavigation, UriKind.Relative);
        private static readonly Uri IconicUri = new Uri(IconicNavigation, UriKind.Relative);
        private static readonly Uri CycleUri = new Uri(CycleNavigation, UriKind.Relative);

        private static readonly Color BrandColor = Color.FromArgb(255, 11, 83, 148);

        public static TileKind KindOf(Uri navigationUri)
        {
            if (navigationUri == null)
                return TileKind.Primary;

            string text = navigationUri.OriginalString;
            if (text.IndexOf("tile=iconic", StringComparison.OrdinalIgnoreCase) >= 0)
                return TileKind.Iconic;
            if (text.IndexOf("tile=cycle", StringComparison.OrdinalIgnoreCase) >= 0)
                return TileKind.Cycle;
            if (text.IndexOf("tile=flip", StringComparison.OrdinalIgnoreCase) >= 0)
                return TileKind.Flip;
            return TileKind.Primary;
        }

        public static void Apply(TileSnapshot snapshot)
        {
            if (snapshot == null)
                snapshot = TileSnapshot.SignedOut();

            foreach (ShellTile tile in ShellTile.ActiveTiles)
            {
                try
                {
                    switch (KindOf(tile.NavigationUri))
                    {
                        case TileKind.Iconic:
                            tile.Update(BuildIconic(snapshot));
                            break;
                        case TileKind.Cycle:
                            tile.Update(BuildCycle(snapshot));
                            break;
                        default:
                            tile.Update(BuildFlip(snapshot));
                            break;
                    }
                }
                catch (Exception ex)
                {
                    AppLog.Error("tile", "Aggiornamento della tile " + tile.NavigationUri + " non riuscito", ex);
                }
            }
        }

        public static bool Exists(TileKind kind)
        {
            foreach (ShellTile tile in ShellTile.ActiveTiles)
            {
                if (KindOf(tile.NavigationUri) == kind)
                    return true;
            }
            return false;
        }

        public static bool Pin(TileKind kind)
        {
            if (kind == TileKind.Primary || Exists(kind))
                return false;

            TileSnapshot snapshot = TileState.Load() ?? TileSnapshot.SignedOut();
            Uri uri = NavigationFor(kind);
            switch (kind)
            {
                case TileKind.Iconic:
                    ShellTile.Create(uri, BuildIconic(snapshot), true);
                    break;
                case TileKind.Cycle:
                    ShellTile.Create(uri, BuildCycle(snapshot), true);
                    break;
                default:
                    ShellTile.Create(uri, BuildFlip(snapshot), true);
                    break;
            }

            AppLog.Info("tile", "Tile aggiuntiva bloccata: " + kind);
            return true;
        }

        public static bool Unpin(TileKind kind)
        {
            if (kind == TileKind.Primary)
                return false;

            foreach (ShellTile tile in ShellTile.ActiveTiles)
            {
                if (KindOf(tile.NavigationUri) != kind)
                    continue;

                tile.Delete();
                AppLog.Info("tile", "Tile aggiuntiva rimossa: " + kind);
                return true;
            }
            return false;
        }

        public static Uri NavigationFor(TileKind kind)
        {
            switch (kind)
            {
                case TileKind.Iconic:
                    return IconicUri;
                case TileKind.Cycle:
                    return CycleUri;
                default:
                    return FlipUri;
            }
        }

        private static FlipTileData BuildFlip(TileSnapshot snapshot)
        {
            FlipTileData data = new FlipTileData();
            data.Title = snapshot.Title;
            data.Count = snapshot.Count;
            data.BackTitle = "Compiti e media";
            data.BackContent = snapshot.MediumBackText();
            data.WideBackContent = snapshot.WideBackText();
            data.SmallBackgroundImage = new Uri("/Assets/Tiles/FlipCycleTileSmall.png", UriKind.Relative);
            data.BackgroundImage = new Uri("/Assets/Tiles/FlipCycleTileMedium.png", UriKind.Relative);
            data.WideBackgroundImage = new Uri("/Assets/Tiles/FlipCycleTileLarge.png", UriKind.Relative);
            return data;
        }

        private static IconicTileData BuildIconic(TileSnapshot snapshot)
        {
            IconicTileData data = new IconicTileData();
            data.Title = snapshot.Title;
            data.Count = snapshot.Count;
            data.BackgroundColor = BrandColor;
            data.SmallIconImage = new Uri("/Assets/Tiles/IconicTileSmall.png", UriKind.Relative);
            data.IconImage = new Uri("/Assets/Tiles/IconicTileMediumLarge.png", UriKind.Relative);
            data.WideContent1 = snapshot.IconicContent1;
            data.WideContent2 = snapshot.IconicContent2;
            data.WideContent3 = snapshot.IconicContent3;
            return data;
        }

        private static CycleTileData BuildCycle(TileSnapshot snapshot)
        {
            CycleTileData data = new CycleTileData();
            data.Title = snapshot.Title;
            data.Count = snapshot.Count;
            data.SmallBackgroundImage = new Uri("/Assets/Tiles/FlipCycleTileSmall.png", UriKind.Relative);
            data.CycleImages = CycleImageUris();
            return data;
        }

        /// <summary>
        /// Le immagini generate dall'app stanno in /Shared/ShellContent, l'unica
        /// cartella leggibile dalla schermata Start. Se non ci sono (prima volta),
        /// si usa l'immagine grande inclusa nell'app.
        /// </summary>
        private static IList<Uri> CycleImageUris()
        {
            List<Uri> uris = new List<Uri>();
            try
            {
                using (IsolatedStorageFile store = IsolatedStorageFile.GetUserStoreForApplication())
                {
                    string[] names = { "tile-oggi.jpg", "tile-domani.jpg", "tile-media.jpg" };
                    for (int i = 0; i < names.Length; i++)
                    {
                        if (store.FileExists("/Shared/ShellContent/" + names[i]))
                            uris.Add(new Uri("isostore:/Shared/ShellContent/" + names[i], UriKind.Absolute));
                    }
                }
            }
            catch (Exception ex)
            {
                AppLog.Warn("tile", "Immagini della tile Cycle non disponibili: " + ex.Message);
            }

            if (uris.Count == 0)
                uris.Add(new Uri("/Assets/Tiles/FlipCycleTileLarge.png", UriKind.Relative));
            return uris;
        }
    }
}
