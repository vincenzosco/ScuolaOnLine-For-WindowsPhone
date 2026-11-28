using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace ScuolaOnLine
{
    public sealed class ModuleDefinition
    {
        public string Key { get; set; }
        public string Title { get; set; }
        public string Glyph { get; set; }
        public string Section { get; set; }
        public string[] MenuNames { get; set; }
    }

    /// <summary>
    /// Moduli mostrati nella shell. La chiave viene passata a ModulePage.xaml?m=...,
    /// MenuName corrisponde a "nome_menu" restituito da get_menu: se compare
    /// nell'elenco il modulo è disattivato dalla scuola.
    /// </summary>
    public static class ModuleCatalog
    {
        private static readonly ModuleDefinition[] modules =
        {
            Module("registro", "Registro di classe", "\u2630", "didattica", "Registro di classe"),
            Module("lezioni", "Lezioni", "\u270E", "didattica", "Registro di classe"),
            Module("compiti", "Compiti", "\u2713", "didattica", "Compiti"),
            Module("virtualclassroom", "Aula virtuale", "\u25B6", "didattica", "Virtual Classroom"),
            Module("documenti", "Documenti", "\u25A4", "didattica", "Documenti"),
            Module("planner", "Planner", "\u25A6", "didattica", "Planner classe"),

            Module("assenze", "Assenze", "\u2717", "diario", "Assenze", "Assenze Giustificazioni"),
            Module("mensa", "Mensa", "\u2615", "diario", "Presenze mensa"),
            Module("extra1", "Attività extra-scolastica 1", "\u2605", "diario", "Presenze extra 1"),
            Module("extra2", "Attività extra-scolastica 2", "\u2605", "diario", "Presenze extra 2"),
            Module("colloqui", "Colloqui", "\u260E", "diario", "Colloqui docenti"),

            Module("voti", "Voti", "\u2605", "valutazioni", "Voti", "Voti quotidiani", "Voti media", "Voti firma"),
            Module("pagelle", "Pagelle", "\u25A4", "valutazioni", "Pagelle", "Voti periodo"),

            Module("note", "Note e comunicazioni", "\u2709", "servizi", "Comunicazioni e note", "Note disciplinari"),
            Module("avvisi", "Avvisi", "\u26A0", "servizi", "Avvisi", "Avviso"),
            Module("messaggi", "Messaggi", "\u2709", "servizi", "Messaggi"),
            Module("questionari", "Questionari", "\u2753", "servizi", "Questionari"),
            Module("movimenti", "Movimenti", "\u20AC", "servizi", "Movimenti"),
            Module("borsellino", "Borsellino", "\u20AC", "servizi", "Borsellino ed estratto conto mensa")
        };

        private static ModuleDefinition Module(string key, string title, string glyph, string section, params string[] menuNames)
        {
            ModuleDefinition module = new ModuleDefinition();
            module.Key = key;
            module.Title = title;
            module.Glyph = glyph;
            module.Section = section;
            module.MenuNames = menuNames ?? new string[0];
            return module;
        }

        public static IList<ModuleDefinition> All
        {
            get { return modules; }
        }

        public static ModuleDefinition Find(string key)
        {
            for (int i = 0; i < modules.Length; i++)
            {
                if (String.Equals(modules[i].Key, key, StringComparison.Ordinal))
                    return modules[i];
            }
            return null;
        }

        public static void Populate(Panel panel, string section, RoutedEventHandler click)
        {
            panel.Children.Clear();
            for (int i = 0; i < modules.Length; i++)
            {
                ModuleDefinition module = modules[i];
                if (!String.Equals(module.Section, section, StringComparison.Ordinal))
                    continue;

                bool hidden = false;
                for (int h = 0; h < module.MenuNames.Length; h++)
                {
                    if (Api.AppState.IsModuleHidden(module.MenuNames[h]))
                    {
                        hidden = true;
                        break;
                    }
                }
                if (hidden)
                    continue;

                Button button = new Button();
                button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                button.Margin = new Thickness(0, 3, 0, 3);
                button.Padding = new Thickness(12, 8, 12, 8);
                button.Tag = module.Key;
                System.Windows.Automation.AutomationProperties.SetName(button, module.Title);

                StackPanel row = new StackPanel();
                row.Orientation = Orientation.Horizontal;

                TextBlock icon = new TextBlock();
                icon.Text = module.Glyph;
                icon.FontFamily = new System.Windows.Media.FontFamily("Segoe UI Symbol");
                icon.FontSize = 26;
                icon.Width = 46;
                icon.VerticalAlignment = VerticalAlignment.Center;
                icon.Foreground = (System.Windows.Media.Brush)Application.Current.Resources["PhoneAccentBrush"];

                TextBlock label = new TextBlock();
                label.Text = module.Title;
                label.FontSize = 22;
                label.VerticalAlignment = VerticalAlignment.Center;
                label.TextWrapping = TextWrapping.Wrap;

                row.Children.Add(icon);
                row.Children.Add(label);
                button.Content = row;
                if (click != null)
                    button.Click += click;
                panel.Children.Add(button);
            }
        }
    }
}
