using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using GlobalConquest.Units;
using GlobalConquest.UI;
using static UnitConstants;
using Vector2 = Microsoft.Xna.Framework.Vector2;
using Color = Microsoft.Xna.Framework.Color;
using Rectangle = Microsoft.Xna.Framework.Rectangle;

namespace GlobalConquest;

/// <summary>
/// Visual only: client-side feedback for plane missions. When the player sends a plane order,
/// a ghost of the plane flies to the target (and back, except for transfers) while the target
/// hex pulses, and the result the server reports (success, failed, shot down...) appears as a
/// coloured label over the target. Orders the server would ignore without a word (plane
/// grounded, target out of range) get an immediate warning instead of a flight.
/// It reads game state and game events only; it never sends anything or changes any state.
/// </summary>
public class PlaneMissionFx
{
    private class Flight
    {
        public int FromRow, FromCol, ToRow, ToCol;
        public string Color = "";
        public bool ReturnsHome = true;
        public DateTime Start;
        public string? Result;
        public Color ResultColor;
        public DateTime ResultTime;
        public bool Blocked;
    }

    private const double OUT_SECONDS = 0.9;
    private const double HOVER_SECONDS = 0.4;
    private const double BACK_SECONDS = 0.8;
    private const double RESULT_SECONDS = 3.5;
    private const double REPORT_WINDOW_SECONDS = 6.0;

    private static readonly Color OK = new Color(80, 220, 110);
    private static readonly Color BAD = new Color(230, 70, 60);
    private static readonly Color WARN = new Color(240, 170, 40);

    private readonly List<Flight> flights = new List<Flight>();
    private readonly object lockObject = new object();
    private Texture2D? pixel;

    /// <summary>Called right after the client sends a plane order.</summary>
    public void Launch(GlobalConquestGame game, Unit plane, int targetX, int targetY, bool isTransfer)
    {
        try
        {
            GameState gameState = game.Client.GameState;
            Map map = gameState.Map;
            if (plane == null || map == null || targetY < 0 || targetX < 0 || targetY >= map.Y || targetX >= map.X)
                return;
            PlaneUnitType planeType = new PlaneUnitType();
            MapHex planeHex = planeType.getPlaneMapHex(map, plane);
            MapHex targetHex = map.Hexes[targetY, targetX];
            if (planeHex == null || targetHex == null)
                return;
            // The plane may sit on the hex or on the unit there (a carrier or command center); the
            // client's unit lookup by id is not always filled, so look in all three places.
            Unit? parent = planeType.getParentUnit(map, plane);
            Unit? current = planeHex.Airplane ?? planeHex.getUnit()?.Airplane ?? parent?.Airplane;

            Flight flight = new Flight
            {
                FromRow = planeHex.Y, FromCol = planeHex.X, ToRow = targetY, ToCol = targetX,
                Color = plane.Color ?? "", ReturnsHome = !isTransfer, Start = DateTime.Now
            };
            // The same checks the server makes before it silently drops an order.
            // Warn only when sure; if the plane can't be found here, just show the flight.
            string? problem = null;
            if (current == null)
                problem = null;
            else if (current.TurnsUnavailable > 0)
                problem = "GROUNDED " + Math.Ceiling(current.TurnsUnavailable) + (Math.Ceiling(current.TurnsUnavailable) == 1 ? " TURN" : " TURNS");
            else if (isTransfer ? map.calculateDistance(planeHex, targetHex) >= planeType.longRangeHexes
                                : !planeType.isMediumRangeMission(gameState, planeHex, targetHex))
                problem = "OUT OF RANGE (" + (isTransfer ? planeType.longRangeHexes - 1 : planeType.mediumRangeHexes) + " HEXES)";
            if (problem != null)
            {
                flight.Blocked = true;
                flight.Result = problem;
                flight.ResultColor = WARN;
                flight.ResultTime = DateTime.Now;
                game.playSoundEffect("airplaneMissionFailed");
            }
            lock (lockObject)
            {
                flights.Add(flight);
            }
        }
        catch (Exception ex)
        {
            Globals.Log("PlaneMissionFx.Launch(): " + ex.Message);
        }
    }

    /// <summary>Called for every game event the client receives; picks out plane results.</summary>
    public void OnGameEvent(GameEvent gameEvent, string? myColor)
    {
        if (gameEvent == null || gameEvent.EventType == null)
            return;
        string type = gameEvent.EventType;
        string? text = null;
        Color color = OK;
        if (type == GameEvent.GAME_EVENT_AIRPLANE_MISSION_SUCEEDED) text = "MISSION SUCCEEDED";
        else if (type == GameEvent.GAME_EVENT_AIRPLANE_STRIKE_SUCEEDED) text = "STRIKE HIT";
        else if (type == GameEvent.GAME_EVENT_AIRPLANE_BOMBING_SUCEEDED) text = "BOMBING HIT";
        else if (type == GameEvent.GAME_EVENT_ENEMY_UNIT_DESTROYED && gameEvent.Unit != null && AIRPLANE.Equals(gameEvent.Unit.UnitType))
            text = "ENEMY PLANE DOWN";
        else if (type == GameEvent.GAME_EVENT_AIRPLANE_MISSION_FAILED) { text = "MISSION FAILED"; color = BAD; }
        else if (type == GameEvent.GAME_EVENT_UNIT_DESTROYED && gameEvent.Unit != null && AIRPLANE.Equals(gameEvent.Unit.UnitType))
        { text = "PLANE SHOT DOWN"; color = BAD; }
        if (text == null)
            return;
        lock (lockObject)
        {
            // The newest flight still waiting for its report.
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                Flight f = flights[i];
                if (f.Blocked || f.Result != null)
                    continue;
                if ((DateTime.Now - f.Start).TotalSeconds > REPORT_WINDOW_SECONDS)
                    break;
                if (myColor != null && !myColor.Equals(f.Color))
                    continue;
                f.Result = text;
                f.ResultColor = color;
                f.ResultTime = DateTime.Now;
                break;
            }
        }
    }

    /// <summary>Draws in map coordinates; hexCenter turns (row, col) into a screen position.</summary>
    public void Draw(SpriteBatch spriteBatch, Func<int, int, Vector2> hexCenter, Rectangle clip,
                     Dictionary<string, Texture2D> units, Dictionary<string, Texture2D> textures)
    {
        List<Flight> snapshot;
        lock (lockObject)
        {
            flights.RemoveAll(f => (DateTime.Now - f.Start).TotalSeconds > totalSeconds(f));
            if (flights.Count == 0)
                return;
            snapshot = new List<Flight>(flights);
        }
        if (pixel == null)
        {
            pixel = new Texture2D(spriteBatch.GraphicsDevice, 1, 1);
            pixel.SetData(new[] { Color.White });
        }
        SpriteFontBase? font = Theme.HeadingSemi(16);
        DateTime now = DateTime.Now;
        foreach (Flight f in snapshot)
        {
            double t = (now - f.Start).TotalSeconds;
            Vector2 from = hexCenter(f.FromRow, f.FromCol);
            Vector2 to = hexCenter(f.ToRow, f.ToCol);

            // Target hex pulse while the mission is in the air.
            double flightEnd = f.Blocked ? 1.2 : OUT_SECONDS + HOVER_SECONDS + (f.ReturnsHome ? BACK_SECONDS : 0);
            if (t < flightEnd && textures.ContainsKey("mapHexHighlight"))
            {
                float pulse = 0.55f + 0.45f * (float)Math.Sin(t * 12.0);
                Color ring = f.Blocked ? WARN : Color.White;
                drawClipped(spriteBatch, textures["mapHexHighlight"], new Vector2(to.X - 36, to.Y - 36), ring * pulse, 0.12f, clip);
            }

            if (f.Blocked)
            {
                // A short dashed line from the plane to where it could not go.
                drawDashes(spriteBatch, from, to, 1.0f, WARN * 0.8f, clip);
            }
            else if (t < flightEnd)
            {
                float progress;
                if (t < OUT_SECONDS) progress = ease((float)(t / OUT_SECONDS));
                else if (t < OUT_SECONDS + HOVER_SECONDS) progress = 1f;
                else progress = 1f - ease((float)((t - OUT_SECONDS - HOVER_SECONDS) / BACK_SECONDS));
                Vector2 pos = Vector2.Lerp(from, to, progress);
                drawDashes(spriteBatch, from, pos, 1.0f, Color.White * 0.55f, clip);
                string planeKey = f.Color + "-" + AIRPLANE;
                if (units.ContainsKey(planeKey))
                {
                    Texture2D tex = units[planeKey];
                    // A little lift in the middle of the trip, so it reads as flying.
                    float lift = (float)Math.Sin(progress * Math.PI) * 10f;
                    drawClipped(spriteBatch, tex, new Vector2(pos.X - tex.Width / 2f, pos.Y - tex.Height / 2f - lift), Color.White, 0.10f, clip);
                }
            }

            // Result label over the target, once the plane has arrived.
            if (f.Result != null && font != null)
            {
                DateTime shownFrom = f.Blocked ? f.ResultTime : maxTime(f.ResultTime, f.Start.AddSeconds(OUT_SECONDS));
                double age = (now - shownFrom).TotalSeconds;
                if (age >= 0 && age < RESULT_SECONDS)
                {
                    float alpha = age > RESULT_SECONDS - 0.6 ? (float)((RESULT_SECONDS - age) / 0.6) : 1f;
                    Vector2 at = f.Blocked && f.Result.StartsWith("GROUNDED") || f.Blocked && f.Result.StartsWith("NO PLANE") ? from : to;
                    Vector2 size = font.MeasureString(f.Result);
                    float rise = (float)Math.Min(age, 0.3) * 20f;
                    Vector2 box = new Vector2(at.X - size.X / 2f - 6, at.Y - 50 - rise);
                    // Near the top edge the label goes below the hex instead; keep it inside the map.
                    if (box.Y < clip.Y + 4)
                        box.Y = at.Y + 30 + rise;
                    box.X = Math.Clamp(box.X, clip.X + 4, Math.Max(clip.X + 4, clip.Right - size.X - 16));
                    Rectangle bg = new Rectangle((int)box.X, (int)box.Y, (int)size.X + 12, (int)size.Y + 4);
                    if (clip.Intersects(bg))
                    {
                        spriteBatch.Draw(pixel, new Rectangle(bg.X - 1, bg.Y - 1, bg.Width + 2, bg.Height + 2), null, f.ResultColor * alpha, 0f, Vector2.Zero, SpriteEffects.None, 0.07f);
                        spriteBatch.Draw(pixel, bg, null, new Color(16, 19, 25) * (0.92f * alpha), 0f, Vector2.Zero, SpriteEffects.None, 0.06f);
                        font.DrawText(spriteBatch, f.Result, new Vector2(box.X + 6, box.Y + 1), f.ResultColor * alpha, 0f, Vector2.Zero, null, 0.05f);
                    }
                }
            }
        }
    }

    private static double totalSeconds(Flight f)
    {
        if (f.Blocked)
            return RESULT_SECONDS + 0.2;
        double flight = OUT_SECONDS + HOVER_SECONDS + (f.ReturnsHome ? BACK_SECONDS : 0);
        // Keep a flight around long enough for a late report and its label.
        return Math.Max(flight, f.Result != null ? (maxTime(f.ResultTime, f.Start.AddSeconds(OUT_SECONDS)) - f.Start).TotalSeconds + RESULT_SECONDS
                                                 : REPORT_WINDOW_SECONDS);
    }

    private static DateTime maxTime(DateTime a, DateTime b) => a > b ? a : b;

    private static float ease(float x)
    {
        x = Math.Clamp(x, 0f, 1f);
        return x * x * (3f - 2f * x);
    }

    private void drawDashes(SpriteBatch spriteBatch, Vector2 from, Vector2 to, float width, Color color, Rectangle clip)
    {
        Vector2 d = to - from;
        float length = d.Length();
        if (length < 1f || pixel == null)
            return;
        Vector2 step = d / length;
        for (float s = 0; s < length; s += 9f)
        {
            Vector2 p = from + step * s;
            if (clip.Contains((int)p.X, (int)p.Y))
                spriteBatch.Draw(pixel, new Rectangle((int)p.X - 1, (int)p.Y - 1, 3, 3), null, color, 0f, Vector2.Zero, SpriteEffects.None, 0.11f);
        }
    }

    private static void drawClipped(SpriteBatch spriteBatch, Texture2D tex, Vector2 pos, Color color, float layer, Rectangle clip)
    {
        if (!clip.Contains(new Rectangle((int)pos.X, (int)pos.Y, tex.Width, tex.Height)))
            return;
        spriteBatch.Draw(tex, pos, null, color, 0f, Vector2.Zero, Vector2.One, SpriteEffects.None, layer);
    }
}
