namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models
{
    /// <summary>
    /// Unit conversion for this tool. Core works in Revit's internal feet throughout;
    /// millimetres appear only where a value is shown to the user.
    /// </summary>
    public static class Units
    {
        /// <summary>Millimetres in one internal foot.</summary>
        public const double FeetToMm = 304.8;

        /// <summary>Converts internal feet to millimetres.</summary>
        public static double ToMm(double feet) => feet * FeetToMm;

        /// <summary>Converts millimetres to internal feet.</summary>
        public static double ToFeet(double mm) => mm / FeetToMm;
    }
}
