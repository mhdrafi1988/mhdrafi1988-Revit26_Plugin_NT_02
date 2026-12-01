namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Infrastructure.ExternalEvents
{
    /// <summary>Identifies which Revit-side action the external event handler should perform.</summary>
    public enum ScopeBoxRequest
    {
        /// <summary>Nothing pending.</summary>
        None,

        /// <summary>Re-read the scope boxes in the model into the template list.</summary>
        RefreshTemplates,

        /// <summary>Let the user pick detail lines, then plan from them.</summary>
        PickLines,

        /// <summary>Create the ticked rows (or apply the crop, in crop mode).</summary>
        Create,

        /// <summary>Hand over to Revit's own Scope Box command so the user can draw a template.</summary>
        LaunchRevitScopeBox
    }
}
