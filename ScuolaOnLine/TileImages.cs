using System;
using System.Collections.Generic;
using System.IO;
using System.IO.IsolatedStorage;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ScuolaOnLine.Api;

namespace ScuolaOnLine
{
    /// <summary>
    /// Il template Cycle mostra solo immagini: qui vengono disegnate (sul thread
    /// di interfaccia) con i compiti di oggi, quelli di domani e la media.
    /// L'agente in background non può disegnare, ma può usare queste immagini
    /// già salvate in /Shared/ShellContent.
    /// </summary>
    internal static class TileImages
    {
        public const int Width = 691;
        public const int Height = 336;
        private const string Folder = "/Shared/ShellContent/";

        public static void Ensure(TileSnapshot snapshot)
        {
            if (snapshot == null || snapshot.IsError)
                return;

            Write("tile-oggi.jpg", "OGGI", snapshot.TodaySummary, snapshot.TodayLines, Color.FromArgb(255, 11, 83, 148));
            Write("tile-domani.jpg", "DOMANI", snapshot.TomorrowSummary, snapshot.TomorrowLines, Color.FromArgb(255, 0, 103, 92));
            Write("tile-media.jpg", "MEDIA", String.IsNullOrEmpty(snapshot.MediaText) ? "n.d." : snapshot.MediaText,
                new string[] { snapshot.MediaVotes == 1 ? "1 voto" : snapshot.MediaVotes + " voti" },
                Color.FromArgb(255, 64, 64, 64));
        }

        private static void Write(string name, string label, string value, IList<string> lines, Color color)
        {
            Grid root = new Grid();
            root.Width = Width;
            root.Height = Height;
            root.Background = new SolidColorBrush(color);

            StackPanel panel = new StackPanel();
            panel.Margin = new Thickness(36, 26, 36, 26);

            TextBlock labelBlock = new TextBlock();
            labelBlock.Text = label;
            labelBlock.FontSize = 38;
            labelBlock.Foreground = new SolidColorBrush(Colors.White);
            labelBlock.Opacity = 0.75;
            panel.Children.Add(labelBlock);

            TextBlock valueBlock = new TextBlock();
            valueBlock.Text = value;
            valueBlock.FontSize = 74;
            valueBlock.FontWeight = FontWeights.Bold;
            valueBlock.TextWrapping = TextWrapping.Wrap;
            valueBlock.Foreground = new SolidColorBrush(Colors.White);
            panel.Children.Add(valueBlock);

            for (int i = 0; i < lines.Count && i < 2; i++)
            {
                TextBlock line = new TextBlock();
                line.Text = lines[i];
                line.FontSize = 23;
                line.TextWrapping = TextWrapping.Wrap;
                line.Foreground = new SolidColorBrush(Colors.White);
                line.Opacity = 0.9;
                panel.Children.Add(line);
            }

            root.Children.Add(panel);
            root.Measure(new Size(Width, Height));
            root.Arrange(new Rect(0, 0, Width, Height));
            root.UpdateLayout();

            WriteableBitmap bitmap = new WriteableBitmap(Width, Height);
            bitmap.Render(root, null);
            bitmap.Invalidate();

            using (IsolatedStorageFile store = IsolatedStorageFile.GetUserStoreForApplication())
            using (IsolatedStorageFileStream stream = new IsolatedStorageFileStream(Folder + name, FileMode.Create, store))
            {
                bitmap.SaveJpeg(stream, Width, Height, 0, 88);
            }

            AppLog.Info("tile", "Immagine tile aggiornata: " + name);
        }
    }
}
