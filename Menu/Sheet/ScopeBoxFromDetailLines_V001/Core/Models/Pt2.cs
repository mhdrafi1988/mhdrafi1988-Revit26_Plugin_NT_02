using System;

namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models
{
    /// <summary>
    /// A point or vector on the plan plane, in internal feet. Kept free of Revit types so the
    /// whole Core can be unit-tested without Revit (see Tests/ScopeBoxFromDetailLines.Tests).
    /// </summary>
    public readonly struct Pt2 : IEquatable<Pt2>
    {
        /// <summary>Model X, in internal feet.</summary>
        public double X { get; }

        /// <summary>Model Y, in internal feet.</summary>
        public double Y { get; }

        /// <summary>Creates a point from its model X and Y, in internal feet.</summary>
        public Pt2(double x, double y)
        {
            X = x;
            Y = y;
        }

        /// <summary>The origin.</summary>
        public static Pt2 Zero => new Pt2(0, 0);

        /// <summary>Vector from <paramref name="b"/> to <paramref name="a"/>.</summary>
        public static Pt2 operator -(Pt2 a, Pt2 b) => new Pt2(a.X - b.X, a.Y - b.Y);

        /// <summary>Sum of two vectors.</summary>
        public static Pt2 operator +(Pt2 a, Pt2 b) => new Pt2(a.X + b.X, a.Y + b.Y);

        /// <summary>Scales a vector.</summary>
        public static Pt2 operator *(Pt2 a, double f) => new Pt2(a.X * f, a.Y * f);

        /// <summary>Euclidean length.</summary>
        public double Length => Math.Sqrt(X * X + Y * Y);

        /// <summary>Unit vector in the same direction; the zero vector is returned unchanged.</summary>
        public Pt2 Normalized()
        {
            double len = Length;
            return len <= double.Epsilon ? this : new Pt2(X / len, Y / len);
        }

        /// <summary>Dot product with <paramref name="other"/>.</summary>
        public double Dot(Pt2 other) => X * other.X + Y * other.Y;

        /// <summary>Z component of the cross product with <paramref name="other"/>.</summary>
        public double Cross(Pt2 other) => X * other.Y - Y * other.X;

        /// <summary>Distance to <paramref name="other"/>.</summary>
        public double DistanceTo(Pt2 other) => (this - other).Length;

        /// <summary>This point rotated about the origin by <paramref name="radians"/> counter-clockwise.</summary>
        public Pt2 Rotate(double radians)
        {
            double c = Math.Cos(radians);
            double s = Math.Sin(radians);
            return new Pt2(X * c - Y * s, X * s + Y * c);
        }

        /// <summary>Midpoint between this point and <paramref name="other"/>.</summary>
        public Pt2 MidpointTo(Pt2 other) => new Pt2((X + other.X) / 2.0, (Y + other.Y) / 2.0);

        /// <summary>True when the two points are within <paramref name="toleranceFeet"/> of each other.</summary>
        public bool IsAlmost(Pt2 other, double toleranceFeet) => DistanceTo(other) <= toleranceFeet;

        /// <inheritdoc/>
        public bool Equals(Pt2 other) => X.Equals(other.X) && Y.Equals(other.Y);

        /// <inheritdoc/>
        public override bool Equals(object obj) => obj is Pt2 other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => (X, Y).GetHashCode();

        /// <inheritdoc/>
        public override string ToString() => $"({X:F4}, {Y:F4})";
    }
}
