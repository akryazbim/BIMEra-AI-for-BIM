using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace BIMEra.ModelQA.UI
{
    /// <summary>
    /// The Model QA window. This file only wires up the window: double-click, Esc, fitting on screen.
    /// What the window shows and does is in QaViewModel.
    /// </summary>
    public partial class QaWindow : Window
    {
        public QaWindow(QaViewModel vm)
        {
            InitializeComponent();
            DataContext = vm;
            vm.RequestClose += Close;
            Loaded += (s, e) => FitOnScreen();
            PreviewKeyDown += OnKey;
        }

        // Esc closes the window.
        private void OnKey(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape) { e.Handled = true; Close(); }
        }

        // Double-click a row = Select & zoom (ignore double-clicks on the column headers).
        private void Grid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            try
            {
                var dep = e.OriginalSource as DependencyObject;
                while (dep != null && !(dep is DataGridRow) && !(dep is DataGridColumnHeader))
                    dep = dep is Visual || dep is System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(dep) : LogicalTreeHelper.GetParent(dep);
                if (!(dep is DataGridRow)) return;

                var vm = DataContext as QaViewModel;
                if (vm != null && vm.SelectZoomCommand.CanExecute(null)) vm.SelectZoomCommand.Execute(null);
            }
            catch (Exception ex)
            {
                var vm = DataContext as QaViewModel;
                if (vm != null) vm.Status = "Double-click failed: " + ex.Message;
            }
        }

        // Make sure the window fits the screen it opens on (e.g. a 1366x768 laptop), and stays fully visible.
        private void FitOnScreen()
        {
            try
            {
                Rect wa = SystemParameters.WorkArea;
                if (MinWidth > wa.Width) MinWidth = wa.Width;
                if (MinHeight > wa.Height) MinHeight = wa.Height;
                if (Width > wa.Width) Width = wa.Width;
                if (Height > wa.Height) Height = wa.Height;
                // Only nudge it if it is partly on this screen (leave it alone on other monitors).
                if (Top >= wa.Top && Top < wa.Bottom && Top + Height > wa.Bottom) Top = Math.Max(wa.Top, wa.Bottom - Height);
                if (Left >= wa.Left && Left < wa.Right && Left + Width > wa.Right) Left = Math.Max(wa.Left, wa.Right - Width);
            }
            catch
            {
                // Fitting is a nicety; never fail the window over it.
            }
        }
    }
}
