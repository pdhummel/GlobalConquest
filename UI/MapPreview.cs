using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static GameConstants;
using static GlobalConquest.Burbs;

namespace GlobalConquest.UI;

/// <summary>
/// Map styles: draws a small picture of a map for the host screen. Each hex is a small block in
/// its terrain colour (odd columns half a block lower, as on the real map); towns are light dots,
/// home bases are blocks in their team colour, and the capital is marked in red.
/// </summary>
public static class MapPreview
{
    static readonly Color Sea = new Color(52, 112, 190);
    static readonly Color Swamp = new Color(104, 118, 70);
    static readonly Color Grass = new Color(112, 172, 66);
    static readonly Color Forest = new Color(44, 104, 52);
    static readonly Color Mountain = new Color(172, 164, 152);
    static readonly Color Unknown = new Color(40, 44, 52);

    public static Texture2D Render(GraphicsDevice graphicsDevice, Map map, int maxSize)
    {
        int w = map.X, h = map.Y;
        int cell = Math.Clamp(maxSize / Math.Max(w, h + 1), 2, 10);
        int texW = w * cell, texH = h * cell + cell / 2;
        Color[] pixels = new Color[texW * texH];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = new Color(14, 17, 22);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                MapHex? hex = map.Hexes[y, x];
                fill(pixels, texW, texH, x * cell, y * cell + (x % 2 == 1 ? cell / 2 : 0), cell, cell, terrainColor(hex?.Terrain));
            }
        }
        // towns, cities and the capital (not their suburbs)
        foreach (Burb burb in map.Burbs.NameToBurb.Values)
        {
            int px = burb.X * cell, py = burb.Y * cell + (burb.X % 2 == 1 ? cell / 2 : 0);
            if (BURB_METROPLEX.Equals(burb.Type))
            {
                int pad = Math.Max(1, cell / 2);
                fill(pixels, texW, texH, px - pad, py - pad, cell + 2 * pad, cell + 2 * pad, new Color(12, 14, 18));
                fill(pixels, texW, texH, px - pad + 1, py - pad + 1, cell + 2 * pad - 2, cell + 2 * pad - 2, teamColor(burb.Color));
            }
            else if (BURB_CAPITAL.Equals(burb.Type))
            {
                int pad = Math.Max(1, cell / 3);
                fill(pixels, texW, texH, px - pad, py - pad, cell + 2 * pad, cell + 2 * pad, Color.White);
                fill(pixels, texW, texH, px - pad + 1, py - pad + 1, cell + 2 * pad - 2, cell + 2 * pad - 2, new Color(200, 50, 40));
            }
            else if (BURB_CITY.Equals(burb.Type) || BURB_TOWN.Equals(burb.Type) || BURB_VILLAGE.Equals(burb.Type))
            {
                int dot = BURB_CITY.Equals(burb.Type) ? Math.Max(2, cell - 2) : Math.Max(1, cell / 2);
                Color c = BURB_VILLAGE.Equals(burb.Type) ? new Color(225, 220, 205) : Color.White;
                fill(pixels, texW, texH, px + (cell - dot) / 2, py + (cell - dot) / 2, dot, dot, c);
            }
        }
        Texture2D texture = new Texture2D(graphicsDevice, texW, texH);
        texture.SetData(pixels);
        return texture;
    }

    static Color terrainColor(string? terrain)
    {
        switch (terrain)
        {
            case TERRAIN_SEA: return Sea;
            case TERRAIN_SWAMP: return Swamp;
            case TERRAIN_GRASS: return Grass;
            case TERRAIN_FOREST: return Forest;
            case TERRAIN_MOUNTAIN: return Mountain;
            default: return Unknown;
        }
    }

    static Color teamColor(string? color)
    {
        switch (color)
        {
            case AMBER: return Theme.Amber;
            case OCHER: return Theme.Ocher;
            case MAGENTA: return Theme.Magenta;
            case CYAN: return Theme.Cyan;
            default: return Color.White;
        }
    }

    static void fill(Color[] pixels, int texW, int texH, int x0, int y0, int w, int h, Color c)
    {
        for (int y = Math.Max(0, y0); y < Math.Min(texH, y0 + h); y++)
            for (int x = Math.Max(0, x0); x < Math.Min(texW, x0 + w); x++)
                pixels[y * texW + x] = c;
    }
}
