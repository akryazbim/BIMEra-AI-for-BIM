using System;
using System.Collections.Generic;
using Autodesk.Revit.UI;

namespace BIMEra.ModelQA.UI
{
    /// <summary>
    /// The window stays open while you work, so its buttons can't use Revit directly.
    /// They put a job in this queue; Revit runs it at a safe moment (an "ExternalEvent").
    /// </summary>
    public class RevitRequestHandler : IExternalEventHandler
    {
        private readonly Queue<KeyValuePair<Action<UIApplication>, Action<string>>> _jobs =
            new Queue<KeyValuePair<Action<UIApplication>, Action<string>>>();
        private readonly object _lock = new object();

        public void Enqueue(Action<UIApplication> job, Action<string> onError)
        {
            lock (_lock) _jobs.Enqueue(new KeyValuePair<Action<UIApplication>, Action<string>>(job, onError));
        }

        public void Clear()
        {
            lock (_lock) _jobs.Clear();
        }

        public void Execute(UIApplication app)
        {
            while (true)
            {
                KeyValuePair<Action<UIApplication>, Action<string>> job;
                lock (_lock)
                {
                    if (_jobs.Count == 0) return;
                    job = _jobs.Dequeue();
                }
                // Never let an error escape into Revit: show it in the window's status line.
                try { job.Key(app); }
                catch (Exception ex)
                {
                    try { if (job.Value != null) job.Value("Something went wrong: " + ex.Message); } catch { }
                }
            }
        }

        public string GetName() { return "BIMEra Model QA window request"; }
    }
}
