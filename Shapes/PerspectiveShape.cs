using System;
using System.Collections.Generic;
using System.Drawing;

namespace ScreenRuler.Shapes
{
    public class PerspectiveShape : IShape
    {
        public Point P1 { get; set; }
        public Point P2 { get; set; }
        public Point P3 { get; set; }
        public Point P4 { get; set; }
        public double TrueBaseWidth { get; set; }
        public double TrueHeight { get; set; }
        public Color Color { get; set; }

        public void Draw(Graphics g, Font font)
        {
            using (var pen = new Pen(this.Color, 2))
            using (var brush = new SolidBrush(Color.FromArgb(40, this.Color)))
            {
                var points = new Point[] { P1, P2, P4, P3 };
                g.FillPolygon(brush, points);
                g.DrawPolygon(pen, points);
            }
        }

        public IEnumerable<Point> GetSnapPoints()
        {
            yield return P1;
            yield return P2;
            yield return P3;
            yield return P4;
        }

        public bool IsPointInside(Point p)
        {
            Point[] polygon = { P1, P2, P4, P3 };
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                if (((polygon[i].Y > p.Y) != (polygon[j].Y > p.Y)) &&
                    (p.X < (polygon[j].X - polygon[i].X) * (p.Y - polygon[i].Y) / (double)(polygon[j].Y - polygon[i].Y) + polygon[i].X))
                {
                    inside = !inside;
                }
            }
            return inside;
        }

        // Maps a screen point to plane coordinates (u, v):
        // P1 -> (0, 0), P2 -> (1, 0), P4 -> (1, 1), P3 -> (0, 1).
        // The mapping is projective (a homography), so it accounts for the
        // far part of the plane looking smaller on the screen.
        private bool TryGetUV(Point p, out double u, out double v)
        {
            u = v = 0;

            double dx1 = P2.X - P4.X, dx2 = P3.X - P4.X, dx3 = P1.X - P2.X + P4.X - P3.X;
            double dy1 = P2.Y - P4.Y, dy2 = P3.Y - P4.Y, dy3 = P1.Y - P2.Y + P4.Y - P3.Y;

            double den = dx1 * dy2 - dx2 * dy1;
            if (Math.Abs(den) < 1e-9) return false;

            double g = (dx3 * dy2 - dx2 * dy3) / den;
            double h = (dx1 * dy3 - dx3 * dy1) / den;

            double a = P2.X - P1.X + g * P2.X, b = P3.X - P1.X + h * P3.X;
            double d = P2.Y - P1.Y + g * P2.Y, e = P3.Y - P1.Y + h * P3.Y;

            // Inverse mapping: a 2x2 linear system in u and v
            double m11 = a - g * p.X, m12 = b - h * p.X, r1 = p.X - P1.X;
            double m21 = d - g * p.Y, m22 = e - h * p.Y, r2 = p.Y - P1.Y;

            double det = m11 * m22 - m12 * m21;
            if (Math.Abs(det) < 1e-9) return false;

            u = (r1 * m22 - m12 * r2) / det;
            v = (m11 * r2 - r1 * m21) / det;
            return true;
        }

        public double GetPerspectiveCorrectedLength(Point start, Point end)
        {
            if (!TryGetUV(start, out double u1, out double v1) ||
                !TryGetUV(end, out double u2, out double v2)) return -1;

            double dx = (u2 - u1) * TrueBaseWidth;
            double dy = (v2 - v1) * TrueHeight;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        // With a tolerance: points right on the boundary also count as inside
        public bool Contains(Point p)
        {
            if (IsPointInside(p)) return true;
            Point c = GetClosestPointOnBoundary(p);
            return Math.Abs(c.X - p.X) <= 2 && Math.Abs(c.Y - p.Y) <= 2;
        }

        public Point GetClosestPointOnBoundary(Point p)
        {
            Point[] polygon = { P1, P2, P4, P3 };
            double minDistanceSq = double.MaxValue;
            Point closestPoint = Point.Empty;

            for (int i = 0; i < polygon.Length; i++)
            {
                Point a = polygon[i];
                Point b = polygon[(i + 1) % polygon.Length];

                double dx = b.X - a.X;
                double dy = b.Y - a.Y;

                if (dx == 0 && dy == 0)
                {
                    closestPoint = a;
                    minDistanceSq = Math.Pow(p.X - a.X, 2) + Math.Pow(p.Y - a.Y, 2);
                    continue;
                }

                double t = ((p.X - a.X) * dx + (p.Y - a.Y) * dy) / (dx * dx + dy * dy);
                t = Math.Max(0, Math.Min(1, t));

                Point currentClosest = new Point((int)(a.X + t * dx), (int)(a.Y + t * dy));
                double distanceSq = Math.Pow(p.X - currentClosest.X, 2) + Math.Pow(p.Y - currentClosest.Y, 2);

                if (distanceSq < minDistanceSq)
                {
                    minDistanceSq = distanceSq;
                    closestPoint = currentClosest;
                }
            }
            return closestPoint;
        }
    }
}
