using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows.Data;
using System.Windows.Input;
using BIMEra.ModelQA.Core.Model;

namespace BIMEra.ModelQA.UI
{
    /// <summary>One count card at the top of the window.</summary>
    public class CheckCard : ObservableObject
    {
        public string Name { get; set; }
        public int Count { get; set; }
        public bool Failed { get; set; }

        private bool _isActive;
        /// <summary>True when the list shows only this check.</summary>
        public bool IsActive { get { return _isActive; } set { Set(ref _isActive, value); } }

        public string CountText { get { return Failed ? "!" : Count.ToString(); } }
        public bool IsRed { get { return Failed || Count > 0; } }
        public string Subtitle
        {
            get { return Failed ? "Check failed" : Count == 0 ? "OK, none found" : Count == 1 ? "problem" : "problems"; }
        }
        public string ToolTip { get { return "Click to show only " + Name + ". Click again to show everything."; } }
    }

    /// <summary>
    /// Everything the Model QA window shows and does. No Revit types here: Revit work goes
    /// through IQaBackend, so this can be tested outside Revit.
    /// </summary>
    public class QaViewModel : ObservableObject
    {
        private readonly IQaBackend _backend;
        private QaResults _results;

        public QaViewModel(IQaBackend backend)
        {
            _backend = backend;
            RowsView = CollectionViewSource.GetDefaultView(Rows);
            RowsView.Filter = o => RowFilter.Matches(o as QaRow, SelectedCheck, SearchText);

            CheckOptions = new List<string> { RowFilter.AllChecks };
            CheckOptions.AddRange(Checks.All);

            RefreshCommand = new RelayCommand(_ => Refresh(), _ => !IsBusy);
            SelectZoomCommand = new RelayCommand(_ => SelectAndZoom(), _ => SelectedRow != null && !IsBusy);
            ExportCommand = new RelayCommand(_ => Export(), _ => Rows.Count > 0);
            CardCommand = new RelayCommand(p => ToggleCard(p as CheckCard));
            CloseCommand = new RelayCommand(_ => { var h = RequestClose; if (h != null) h(); });
        }

        // ---------- What the window binds to ----------
        public ObservableCollection<QaRow> Rows { get; } = new ObservableCollection<QaRow>();
        public ICollectionView RowsView { get; }
        public ObservableCollection<CheckCard> Cards { get; } = new ObservableCollection<CheckCard>();
        public List<string> CheckOptions { get; }

        public ICommand RefreshCommand { get; }
        public ICommand SelectZoomCommand { get; }
        public ICommand ExportCommand { get; }
        public ICommand CardCommand { get; }
        public ICommand CloseCommand { get; }

        /// <summary>The window closes itself when this fires.</summary>
        public event Action RequestClose;

        /// <summary>Asks where to save the CSV; returns null if cancelled. Replaceable for tests.</summary>
        public Func<string, string> AskSavePath { get; set; } = DefaultAskSavePath;

        private string _modelName = "";
        public string ModelName { get { return _modelName; } private set { Set(ref _modelName, value); } }

        private string _checkedText = "";
        public string CheckedText { get { return _checkedText; } private set { Set(ref _checkedText, value); } }

        private string _dateText = "";
        public string DateText { get { return _dateText; } private set { Set(ref _dateText, value); } }

        private string _summary = "";
        public string Summary { get { return _summary; } private set { Set(ref _summary, value); } }

        private string _status = "";
        public string Status { get { return _status; } set { Set(ref _status, value); } }

        private string _showingText = "";
        public string ShowingText { get { return _showingText; } private set { Set(ref _showingText, value); } }

        private bool _isBusy;
        public bool IsBusy { get { return _isBusy; } private set { Set(ref _isBusy, value); CommandManager.InvalidateRequerySuggested(); } }

        private QaRow _selectedRow;
        public QaRow SelectedRow { get { return _selectedRow; } set { Set(ref _selectedRow, value); } }

        private string _selectedCheck = RowFilter.AllChecks;
        /// <summary>The check shown in the list ("All checks" or one check). Cards and drop-down share it.</summary>
        public string SelectedCheck
        {
            get { return _selectedCheck; }
            set
            {
                if (!Set(ref _selectedCheck, string.IsNullOrEmpty(value) ? RowFilter.AllChecks : value)) return;
                foreach (var c in Cards) c.IsActive = c.Name == _selectedCheck;
                ApplyFilter();
            }
        }

        private string _searchText = "";
        public string SearchText
        {
            get { return _searchText; }
            set { if (Set(ref _searchText, value ?? "")) ApplyFilter(); }
        }

        /// <summary>The rows the list shows right now (after the check filter and search).</summary>
        public List<QaRow> VisibleRows { get { return RowsView.Cast<QaRow>().ToList(); } }

        // ---------- Loading results ----------
        public void Load(QaResults results)
        {
            _results = results;
            ModelName = results.ModelName ?? "";
            CheckedText = "Results from " + results.CheckedAt.ToString("HH:mm") + ", " + results.CheckedAt.ToString("d MMM yyyy");
            DateText = results.CheckedAt.ToString("d MMM yyyy");
            Summary = QaRules.Summary(results);

            Cards.Clear();
            foreach (var check in Checks.All)
            {
                var s = results.Section(check);
                Cards.Add(new CheckCard
                {
                    Name = check,
                    Count = s != null ? s.Count : 0,
                    Failed = s != null && s.Failed,
                    IsActive = check == SelectedCheck
                });
            }

            SelectedRow = null;
            Rows.Clear();
            foreach (var r in QaRules.AllRows(results)) Rows.Add(r);
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            RowsView.Refresh();
            ShowingText = string.Format("Showing {0} of {1}", RowsView.Cast<object>().Count(), Rows.Count);
        }

        // ---------- Actions ----------
        public void ToggleCard(CheckCard card)
        {
            if (card == null) return;
            SelectedCheck = SelectedCheck == card.Name ? RowFilter.AllChecks : card.Name;
        }

        public void Refresh()
        {
            try
            {
                IsBusy = true;
                Status = "Checking the model...";
                string refused = _backend.RequestRefresh(
                    results => { Load(results); IsBusy = false; Status = "Checked again: " + QaRules.Summary(results) + "."; },
                    msg => { IsBusy = false; Status = msg; });
                if (refused != null) { IsBusy = false; Status = refused; }
            }
            catch (Exception ex)
            {
                IsBusy = false;
                Status = "Refresh failed: " + ex.Message;
            }
        }

        public void SelectAndZoom()
        {
            try
            {
                var row = SelectedRow;
                if (row == null) { Status = "Pick a row first."; return; }
                if (row.IsCheckFailure) { Status = "This row is a check that could not run; there is nothing to select."; return; }
                if (row.Target == RowTarget.None || row.ElementIds.Count == 0)
                {
                    Status = "This warning isn't attached to an element, so there is nothing to select.";
                    return;
                }
                Status = row.Target == RowTarget.View ? "Opening the view..." : "Selecting in Revit...";
                string refused = _backend.RequestShow(row, _results != null ? _results.ModelKey : null, msg => Status = msg);
                if (refused != null) Status = refused;
            }
            catch (Exception ex)
            {
                Status = "Select & zoom failed: " + ex.Message;
            }
        }

        public void Export()
        {
            try
            {
                var rows = VisibleRows;
                if (rows.Count == 0) { Status = "Nothing to export: no rows are shown."; return; }
                string path = AskSavePath(CsvWriter.SuggestedFileName(ModelName, _results != null ? _results.CheckedAt : DateTime.Now));
                if (string.IsNullOrEmpty(path)) { Status = "Export cancelled."; return; }
                File.WriteAllText(path, CsvWriter.ToCsv(rows), CsvWriter.FileEncoding);
                Status = string.Format("Exported {0} row{1} to {2}", rows.Count, rows.Count == 1 ? "" : "s", path);
            }
            catch (Exception ex)
            {
                Status = "Export failed: " + ex.Message;
            }
        }

        // The user picks where the CSV goes; we write nowhere else.
        private static string DefaultAskSavePath(string suggestedName)
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Title = "Export Model QA rows",
                FileName = suggestedName,
                DefaultExt = ".csv",
                Filter = "CSV file (*.csv)|*.csv",
                AddExtension = true,
                OverwritePrompt = true
            };
            return dlg.ShowDialog() == true ? dlg.FileName : null;
        }
    }
}
