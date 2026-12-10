using Revit26_Plugin_Revised.SectionRoofDetailLines.V002.Core.Models;
using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace Revit26_Plugin_Revised.SectionRoofDetailLines.V002.UI.Converters
{
    /// <summary>An element role to the chip text beside a category: what the tool does with it.</summary>
    public class ElementRoleChipConverter : IValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value is ElementRole role
                ? role switch
                {
                    ElementRole.Roof => "cut profile",
                    ElementRole.Wall => "wall line",
                    ElementRole.Structural => "structural",
                    _ => "listed"
                }
                : string.Empty;

        /// <inheritdoc/>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }

    /// <summary>
    /// An element role to the chip's background, or to its foreground with "Foreground" as the
    /// converter parameter.
    /// </summary>
    public class ElementRoleBrushConverter : IValueConverter
    {
        private static readonly Brush RoofBack = Frozen(0xE6, 0xF4, 0xEC);
        private static readonly Brush RoofText = Frozen(0x2E, 0x7D, 0x4F);
        private static readonly Brush WallBack = Frozen(0xE6, 0xEE, 0xFB);
        private static readonly Brush WallText = Frozen(0x1F, 0x5F, 0xBF);
        private static readonly Brush StructuralBack = Frozen(0xFD, 0xEE, 0xDB);
        private static readonly Brush StructuralText = Frozen(0xBF, 0x6A, 0x1F);
        private static readonly Brush ListedBack = Frozen(0xEC, 0xEF, 0xF3);
        private static readonly Brush ListedText = Frozen(0x5B, 0x71, 0x85);

        /// <inheritdoc/>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool foreground = string.Equals(parameter as string, "Foreground", StringComparison.Ordinal);
            if (value is not ElementRole role) return foreground ? ListedText : ListedBack;
            return role switch
            {
                ElementRole.Roof => foreground ? RoofText : RoofBack,
                ElementRole.Wall => foreground ? WallText : WallBack,
                ElementRole.Structural => foreground ? StructuralText : StructuralBack,
                _ => foreground ? ListedText : ListedBack
            };
        }

        /// <inheritdoc/>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotSupportedException();

        private static Brush Frozen(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }
    }

    /// <summary>
    /// Two-way enum to radio button: checked when the value's name equals ConverterParameter, and
    /// checking the button sets the value. Unchecking does nothing, because another button in the
    /// group is being checked at the same moment.
    /// </summary>
    public sealed class EnumMatchConverter : IValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value != null && parameter != null
               && string.Equals(value.ToString(), parameter.ToString(), StringComparison.Ordinal);

        /// <inheritdoc/>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => value is true && parameter != null && targetType.IsEnum
                ? Enum.Parse(targetType, parameter.ToString())
                : Binding.DoNothing;
    }

    /// <summary>
    /// A <see cref="SectionSourceKind"/> to the words the source picker shows for it.
    /// </summary>
    public sealed class SectionSourceLabelConverter : IValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value is SectionSourceKind source
                ? source switch
                {
                    SectionSourceKind.ActiveSheet => "This sheet",
                    SectionSourceKind.AllInModel => "All sections in model",
                    SectionSourceKind.CurrentSelection => "Current selection",
                    _ => "The open section"
                }
                : string.Empty;

        /// <inheritdoc/>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}
