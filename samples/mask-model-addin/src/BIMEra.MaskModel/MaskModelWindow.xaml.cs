using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace BIMEra.MaskModel
{
    /// <summary>Asks what to mask and where to save the copy. The work itself is in ModelMasker.</summary>
    public partial class MaskModelWindow : Window
    {
        public sealed class ParameterItem { public string Name { get; set; } public bool IsChecked { get; set; } }

        private readonly string _source;
        private readonly List<ParameterItem> _items;
        internal MaskOptions Options { get; }
        public string Target { get; private set; }

        internal MaskModelWindow(string title, string source, IEnumerable<string> parameters, MaskOptions o)
        {
            InitializeComponent();
            Title = "BIMEra: Mask Model";
            ModelText.Text = title;
            _source = source; Options = o;
            ProjectInfoBox.IsChecked = o.ProjectInfo; PeopleBox.IsChecked = o.People; EmailsBox.IsChecked = o.Emails; LocationBox.IsChecked = o.Location;
            NamesBox.IsChecked = o.Names; TextBox.IsChecked = o.Text; ImagesBox.IsChecked = o.Images; TypesBox.IsChecked = o.Types; LinksBox.IsChecked = o.RemoveLinks;
            WordsBox.Text = string.Join(Environment.NewLine, o.Words);
            // Ticked ones first, so an earlier choice is easy to see.
            _items = parameters.Select(p => new ParameterItem { Name = p, IsChecked = o.Parameters.Contains(p) }).OrderBy(i => !i.IsChecked).ThenBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            ParameterList.ItemsSource = _items;
            var folder = o.Folder != null && Directory.Exists(o.Folder) ? o.Folder : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            PathBox.Text = Free(folder);
        }

        private static string Free(string folder)
        {
            string file; int n = 0;
            do file = Path.Combine(folder, "Masked model" + (++n == 1 ? "" : " " + n) + ".rvt"); while (File.Exists(file));
            return file;
        }

        private void Search_TextChanged(object sender, TextChangedEventArgs e)
        {
            SearchHint.Visibility = SearchBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            ICollectionView view = CollectionViewSource.GetDefaultView(_items);
            var text = SearchBox.Text.Trim();
            view.Filter = i => text.Length == 0 || ((ParameterItem)i).Name.IndexOf(text, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        private void Browse_Click(object sender, RoutedEventArgs e)
        {
            var d = new Microsoft.Win32.SaveFileDialog { Filter = "Revit model (*.rvt)|*.rvt", OverwritePrompt = false };
            try { d.InitialDirectory = Path.GetDirectoryName(PathBox.Text); d.FileName = Path.GetFileName(PathBox.Text); } catch (ArgumentException) { }
            if (d.ShowDialog(this) == true) PathBox.Text = d.FileName;
        }

        private void Create_Click(object sender, RoutedEventArgs e)
        {
            StatusText.Text = "";
            string target;
            try
            {
                target = Path.GetFullPath(PathBox.Text.Trim().Trim('"'));
                if (!Path.IsPathRooted(PathBox.Text.Trim().Trim('"'))) { StatusText.Text = "Choose a full path to save to."; return; }
            }
            catch (Exception) { StatusText.Text = "That isn't a valid file path."; return; }
            if (!target.EndsWith(".rvt", StringComparison.OrdinalIgnoreCase)) target += ".rvt";
            if (MaskNames.Same(target, _source)) { StatusText.Text = "Choose another name: this is the real model."; return; }
            if (!Directory.Exists(Path.GetDirectoryName(target))) { StatusText.Text = "That folder doesn't exist."; return; }
            if (File.Exists(target) && MessageBox.Show(this, Path.GetFileName(target) + " already exists. Replace it?", Title, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;

            var o = Options;
            o.ProjectInfo = ProjectInfoBox.IsChecked == true; o.People = PeopleBox.IsChecked == true; o.Emails = EmailsBox.IsChecked == true; o.Location = LocationBox.IsChecked == true;
            o.Names = NamesBox.IsChecked == true; o.Text = TextBox.IsChecked == true; o.Images = ImagesBox.IsChecked == true; o.Types = TypesBox.IsChecked == true; o.RemoveLinks = LinksBox.IsChecked == true;
            o.Words = WordsBox.Text.Split('\r', '\n').Select(w => w.Trim()).Where(w => w.Length > 0).Distinct().ToList();
            o.Parameters = _items.Where(i => i.IsChecked).Select(i => i.Name).ToList();
            o.Folder = Path.GetDirectoryName(target);
            Target = target;
            DialogResult = true;
        }
    }
}
