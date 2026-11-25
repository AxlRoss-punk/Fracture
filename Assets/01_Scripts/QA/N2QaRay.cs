using System;

namespace Fracture.QA
{
    /// <summary>Intersección QA con una caja en su espacio local. No depende del registro PhysX del proxy.</summary>
    internal static class N2QaRay
    {
        // La dirección NO se normaliza después de invertir el transform: t conserva metros del rayo mundial.
        internal static bool Box(double ox, double oy, double oz, double dx, double dy, double dz,
            double hx, double hy, double hz, out double distance)
        {
            distance = 0;
            if (hx <= 0 || hy <= 0 || hz <= 0 || dx * dx + dy * dy + dz * dz < 1e-20
                || (Math.Abs(ox) <= hx && Math.Abs(oy) <= hy && Math.Abs(oz) <= hz)) return false;
            double near = 0, far = double.PositiveInfinity;
            if (!Slab(ox, dx, hx, ref near, ref far) || !Slab(oy, dy, hy, ref near, ref far)
                || !Slab(oz, dz, hz, ref near, ref far)) return false;
            distance = near;
            return !double.IsNaN(near) && !double.IsInfinity(near) && far >= near;
        }
        private static bool Slab(double origin, double direction, double half, ref double near, ref double far)
        {
            if (Math.Abs(direction) < 1e-10) return Math.Abs(origin) <= half;
            double a = (-half - origin) / direction, b = (half - origin) / direction;
            near = Math.Max(near, Math.Min(a, b)); far = Math.Min(far, Math.Max(a, b));
            return far >= near;
        }
    }
}
