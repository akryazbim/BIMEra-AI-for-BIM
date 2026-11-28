using System;
using BIMEra.ModelQA.Core.Model;

namespace BIMEra.ModelQA.UI
{
    /// <summary>
    /// What the window asks Revit to do. The real one (RevitBackend) uses Revit;
    /// a fake one lets us test and preview the window without Revit.
    /// Each method returns null if the request was accepted, or a message to show if not.
    /// </summary>
    public interface IQaBackend
    {
        /// <summary>Run the checks again on the active model; onDone gets the new results.</summary>
        string RequestRefresh(Action<QaResults> onDone, Action<string> onStatus);

        /// <summary>Select and zoom to the row's element(s), or open its view.</summary>
        string RequestShow(QaRow row, string modelKey, Action<string> onStatus);
    }
}
