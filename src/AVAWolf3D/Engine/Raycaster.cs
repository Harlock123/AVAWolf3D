namespace AVAWolf3D.Engine;

/// <summary>Where a ray stopped: how far along it (in units of the ray's own length), what it hit, and where across the face.</summary>
public readonly record struct RayHit(double Distance, Cell Cell, int MapX, int MapY, bool SideY, double WallX, bool Hit);

/// <summary>
/// Grid ray casting (the DDA walk from square to square). The map is a grid of unit squares with <c>x</c> across and
/// <c>y</c> down. Doors sit across the middle of their square and slide open sideways, so a ray entering a door's
/// square goes on through the part that's open. A push wall on the move is a whole block part way between two
/// squares, so a ray entering either square is tested against the block where it stands.
/// </summary>
public static class Raycaster
{
    public const double MaxDistance = 64;

    /// <summary>
    /// Casts from (<paramref name="ox"/>, <paramref name="oy"/>) along (<paramref name="dx"/>, <paramref name="dy"/>).
    /// The distance is measured in lengths of that vector: with a unit vector it's the true distance; with the
    /// camera's ray for a screen column it's the distance straight ahead, which keeps walls from bowing.
    /// </summary>
    public static RayHit Cast(Map map, double ox, double oy, double dx, double dy)
    {
        int mx = (int)Math.Floor(ox), my = (int)Math.Floor(oy);
        double ddx = dx == 0 ? 1e30 : Math.Abs(1 / dx), ddy = dy == 0 ? 1e30 : Math.Abs(1 / dy);
        int sx = dx < 0 ? -1 : 1, sy = dy < 0 ? -1 : 1;
        double sdx = dx < 0 ? (ox - mx) * ddx : (mx + 1 - ox) * ddx;
        double sdy = dy < 0 ? (oy - my) * ddy : (my + 1 - oy) * ddy;

        // Standing in a square a push wall is sliding out of: test it before stepping on.
        if (map[mx, my] == Cell.Push && map.PushAt(mx, my) is { } here && BlockHit(here, ox, oy, dx, dy) is { } first) return first;

        for (int guard = 0; guard < 256; guard++)
        {
            bool sideY;
            double entered;
            if (sdx < sdy) { entered = sdx; sdx += ddx; mx += sx; sideY = false; }
            else { entered = sdy; sdy += ddy; my += sy; sideY = true; }
            if (entered > MaxDistance) break;
            if (!map.Inside(mx, my)) return new RayHit(entered, Cell.Wall, mx, my, sideY, 0, true);
            var cell = map[mx, my];
            if (cell == Cell.Floor) continue;
            if (Map.IsDoor(cell))
            {
                var door = map.DoorAt(mx, my)!;
                if (DoorHit(door, ox, oy, dx, dy) is { } hit) return hit;
                continue;
            }
            if (cell == Cell.Push && map.PushAt(mx, my) is { } push)
            {
                if (BlockHit(push, ox, oy, dx, dy) is { } hit) return hit;
                continue;
            }

            double wallX = sideY ? ox + entered * dx : oy + entered * dy;
            wallX -= Math.Floor(wallX);
            // Faces seen from the far side are mirrored so textures read the same way round.
            if (!sideY && dx < 0 || sideY && dy > 0) wallX = 1 - wallX;
            return new RayHit(entered, cell, mx, my, sideY, wallX, true);
        }
        return new RayHit(MaxDistance, Cell.Floor, mx, my, false, 0, false);
    }

    /// <summary>The ray against a door's panel, across the middle of its square; null if it passes through the open part.</summary>
    private static RayHit? DoorHit(Door door, double ox, double oy, double dx, double dy)
    {
        if (door.AcrossX)
        {
            // The panel runs along x at the square's middle y.
            if (dy == 0) return null;
            double t = (door.Y + 0.5 - oy) / dy;
            if (t < 0) return null;
            double hx = ox + t * dx;
            if ((int)Math.Floor(hx) != door.X) return null;
            double u = hx - door.X;
            if (u < door.Open) return null;
            return new RayHit(t, door.Kind, door.X, door.Y, true, u - door.Open, true);
        }
        else
        {
            if (dx == 0) return null;
            double t = (door.X + 0.5 - ox) / dx;
            if (t < 0) return null;
            double hy = oy + t * dy;
            if ((int)Math.Floor(hy) != door.Y) return null;
            double u = hy - door.Y;
            if (u < door.Open) return null;
            return new RayHit(t, door.Kind, door.X, door.Y, false, u - door.Open, true);
        }
    }

    /// <summary>The ray against a push wall's block, wherever it has slid to (the slab test).</summary>
    private static RayHit? BlockHit(PushWall p, double ox, double oy, double dx, double dy)
    {
        double bx0 = p.X + p.Offset * p.Dx, by0 = p.Y + p.Offset * p.Dy;
        double tx0, tx1, ty0, ty1;
        if (dx == 0)
        {
            if (ox < bx0 || ox > bx0 + 1) return null;
            tx0 = double.NegativeInfinity;
            tx1 = double.PositiveInfinity;
        }
        else
        {
            double a = (bx0 - ox) / dx, b = (bx0 + 1 - ox) / dx;
            (tx0, tx1) = a < b ? (a, b) : (b, a);
        }
        if (dy == 0)
        {
            if (oy < by0 || oy > by0 + 1) return null;
            ty0 = double.NegativeInfinity;
            ty1 = double.PositiveInfinity;
        }
        else
        {
            double a = (by0 - oy) / dy, b = (by0 + 1 - oy) / dy;
            (ty0, ty1) = a < b ? (a, b) : (b, a);
        }
        double tin = Math.Max(tx0, ty0), tout = Math.Min(tx1, ty1);
        if (tout < tin || tout < 0) return null;
        bool sideY = ty0 > tx0;
        double t = Math.Max(0, tin);
        double wallX = sideY ? ox + t * dx - bx0 : oy + t * dy - by0;
        wallX = Math.Clamp(wallX, 0, 0.9999);
        if (!sideY && dx < 0 || sideY && dy > 0) wallX = 1 - wallX;
        return new RayHit(t, p.Looks, p.X, p.Y, sideY, wallX, true);
    }

    /// <summary>Whether nothing solid stands between two points (an open door doesn't count).</summary>
    public static bool LineOfSight(Map map, double ax, double ay, double bx, double by)
    {
        double dx = bx - ax, dy = by - ay, d = Math.Sqrt(dx * dx + dy * dy);
        if (d < 1e-6) return true;
        var hit = Cast(map, ax, ay, dx / d, dy / d);
        return !hit.Hit || hit.Distance >= d;
    }
}
