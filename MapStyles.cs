using static GameConstants;

namespace GlobalConquest;

/// <summary>
/// Map styles, in the spirit of Age of Empires map types. "Classic" is Paul's original generator
/// (Map.generateMap), unchanged. Every other style is a recipe that shapes the land with layered
/// noise, then classifies each hex into the game's existing five terrains (so no unit, AI or path
/// rules change).
///
/// What every style keeps, so starting units and the AI work as they do in Classic:
///   - the coastal border: the outer rows and columns are sea or swamp, like Paul's makeSeaBorder,
///     so each home base sits on the coast as before;
///   - some land near every home base, so infantry has somewhere to go;
///   - dry land at the centre, where the capital is placed.
///
/// Fairness: the noise is read mirrored into one quarter of the map, so the four corners (the four
/// home bases) get mirror-image land. A given style, size and seed always gives the same map.
/// </summary>
public static class MapStyles
{
    public const string CLASSIC = "Classic";
    public const string CONTINENT = "Continent";
    public const string ARCHIPELAGO = "Archipelago";
    public const string HIGHLANDS = "Highlands";
    public const string INLAND_SEA = "Inland Sea";

    public static readonly string[] ALL = { CLASSIC, CONTINENT, ARCHIPELAGO, HIGHLANDS, INLAND_SEA };

    /// <summary>One line for the host screen.</summary>
    public static string Describe(string style)
    {
        switch (style)
        {
            case CONTINENT: return "One big landmass with coasts; a land war.";
            case ARCHIPELAGO: return "Many small islands; ships and planes matter most.";
            case HIGHLANDS: return "Mountain ranges and passes; rich in minerals.";
            case INLAND_SEA: return "A ring of land round a central sea; the capital sits on an island.";
            default: return "The original generator; Islands sets how the land splits.";
        }
    }

    public static bool IsClassic(string? style) => string.IsNullOrEmpty(style) || style == CLASSIC;

    /// <summary>A new random seed for the host screen (never 0: 0 means "no seed" to the map).</summary>
    public static long NewSeed()
    {
        long seed = Random.Shared.NextInt64(1, 1_000_000_000);
        return seed;
    }

    /// <summary>
    /// Terrain for a non-Classic style, as [row, column] terrain names. Home bases are at the four
    /// corners (see Map.positionMetros); the capital at [height / 2, width / 2].
    /// </summary>
    public static string[,] GenerateTerrain(string style, int height, int width, long seed)
    {
        string[,] terrain = new string[height, width];
        int xBorder = width >= 50 ? 2 : 1;
        int yBorder = height >= 50 ? 2 : 1;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                // mirror into the top-left quarter so the four corners match
                int qx = Math.Min(x, width - 1 - x);
                int qy = Math.Min(y, height - 1 - y);
                // hex columns are 54 px apart and rows 72 px, so squash x to keep features round
                double px = qx * 0.75;
                double py = qy;

                double u = (x / (double)(width - 1)) * 2 - 1;     // -1 .. 1 across
                double v = (y / (double)(height - 1)) * 2 - 1;    // -1 .. 1 down
                double d = Math.Sqrt(u * u + v * v) / Math.Sqrt(2);   // 0 centre .. 1 corner

                // land near the home base of this quarter (the corner, a little inside the coast)
                double hx = (qx - 2) * 0.75, hy = qy - 2;
                double homeDistance = Math.Sqrt(hx * hx + hy * hy);
                double home = Math.Max(0, 1 - homeDistance / 5.0);

                double e = elevation(style, seed, px, py, d, home);
                double m = Fbm(seed + 101, px, py, 1 / 5.0, 3);
                bool ridge = style == HIGHLANDS && 1 - Math.Abs(Fbm(seed + 7, px, py, 1 / 6.0, 2)) > 0.84;
                terrain[y, x] = classify(style, e, m, ridge);

                // keep Paul's coastal border: sea or swamp all round, chosen evenly per mirrored hex
                if (x <= xBorder || y <= yBorder || x >= width - 1 - xBorder || y >= height - 1 - yBorder)
                {
                    if (terrain[y, x] != TERRAIN_SEA && terrain[y, x] != TERRAIN_SWAMP)
                        terrain[y, x] = Hash(seed, qx, qy) % 2 == 0 ? TERRAIN_SEA : TERRAIN_SWAMP;
                }
            }
        }
        // dry land for the capital at the centre
        int cy = height / 2, cx = width / 2;
        for (int y = cy - 1; y <= cy + 1; y++)
            for (int x = cx - 1; x <= cx + 1; x++)
                if (y >= 0 && x >= 0 && y < height && x < width && terrain[y, x] != TERRAIN_MOUNTAIN)
                    terrain[y, x] = TERRAIN_GRASS;
        terrain[cy, cx] = TERRAIN_GRASS;
        return terrain;
    }

    private static double elevation(string style, long seed, double px, double py, double d, double home)
    {
        switch (style)
        {
            case CONTINENT:
            {
                double n = Fbm(seed, px, py, 1 / 7.0, 4);
                return 0.45 * n + 0.42 - 0.85 * Math.Pow(d, 1.6) + 0.75 * home;
            }
            case ARCHIPELAGO:
            {
                double n = Fbm(seed, px, py, 1 / 3.5, 3);
                double centre = d < 0.10 ? 0.6 : 0;   // the capital's island
                return 0.75 * n - 0.12 + 0.6 * home + centre;
            }
            case HIGHLANDS:
            {
                double n = Fbm(seed, px, py, 1 / 6.0, 4);
                return 0.5 * n + 0.38 - 0.55 * d + 0.6 * home;
            }
            case INLAND_SEA:
            {
                double n = Fbm(seed, px, py, 1 / 6.0, 3);
                double ring = 1 - Math.Abs(d - 0.48) * 4.2;          // land peaks at mid-radius
                double centre = d < 0.08 ? 1.2 : 0;                  // the capital's island
                return 0.35 * n + 0.6 * ring - 0.28 + 0.6 * home + centre;
            }
            default:
                return Fbm(seed, px, py, 1 / 6.0, 3);
        }
    }

    private static string classify(string style, double e, double m, bool ridge)
    {
        if (e < 0)
            return TERRAIN_SEA;
        if (e < 0.06 && m > -0.25)
            return TERRAIN_SWAMP;
        double mountainLevel = style == HIGHLANDS ? 0.62 : 0.78;
        if (e > mountainLevel || (ridge && e > 0.12))
            return TERRAIN_MOUNTAIN;
        double forestLevel = style == HIGHLANDS ? 0.1 : 0.22;
        if (m > forestLevel)
            return TERRAIN_FOREST;
        return TERRAIN_GRASS;
    }

    /// <summary>Layered (fractal) noise in about -1 .. 1.</summary>
    public static double Fbm(long seed, double x, double y, double frequency, int octaves)
    {
        double sum = 0, amplitude = 1, total = 0, f = frequency;
        for (int i = 0; i < octaves; i++)
        {
            sum += amplitude * OpenSimplex2S.Noise2(seed + i * 1013, x * f, y * f);
            total += amplitude;
            amplitude *= 0.5;
            f *= 2;
        }
        return sum / total;
    }

    private static int Hash(long seed, int x, int y)
    {
        unchecked
        {
            long h = seed * 6364136223846793005L + x * 1442695040888963407L + y * 2862933555777941757L;
            h ^= h >> 29;
            return (int)(h & 0x7fffffff);
        }
    }
}
