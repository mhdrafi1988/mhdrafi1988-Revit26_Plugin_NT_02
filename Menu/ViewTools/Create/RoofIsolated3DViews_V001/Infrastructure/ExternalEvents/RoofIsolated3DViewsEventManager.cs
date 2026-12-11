using System;
using Autodesk.Revit.UI;
using Revit26_Plugin_Revised.RoofIsolated3DViews.V001.Core.Models;

namespace Revit26_Plugin_Revised.RoofIsolated3DViews.V001.Infrastructure.ExternalEvents
{
    /// <summary>
    /// Static holder for the tool's single Handler + ExternalEvent pair.
    /// Init() is idempotent — called from the ViewModel constructor
    /// (which runs inside Command.Execute, a valid Revit API context).
    /// </summary>
    public static class RoofIsolated3DViewsEventManager
    {
        public static RoofIsolated3DViewsHandler? Handler { get; private set; }
        public static ExternalEvent? Event { get; private set; }

        public static void Init()
        {
            if (Handler != null) return;
            Handler = new RoofIsolated3DViewsHandler();
            Event = ExternalEvent.Create(Handler);
        }

        /// <summary>
        /// Stores the payload on the handler and raises the event.
        /// Returns false (with the Revit status text) when Revit refuses the request.
        /// </summary>
        public static bool TryRaise(CreateViewRequest request, out string status)
        {
            if (Handler == null || Event == null)
                throw new InvalidOperationException("RoofIsolated3DViewsEventManager.Init() has not been called.");

            RoofIsolated3DViewsHandler.PendingRequest = request;
            ExternalEventRequest raised = Event.Raise();
            status = raised.ToString();

            bool ok = raised == ExternalEventRequest.Accepted || raised == ExternalEventRequest.Pending;
            if (!ok) RoofIsolated3DViewsHandler.PendingRequest = null;
            return ok;
        }
    }
}
