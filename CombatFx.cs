using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using GlobalConquest.Units;
using GlobalConquest.UI;
using Vector2 = Microsoft.Xna.Framework.Vector2;
using Color = Microsoft.Xna.Framework.Color;
using Rectangle = Microsoft.Xna.Framework.Rectangle;

namespace GlobalConquest;

/// <summary>
/// Visual only: shows combat on the map. For every attack or kill the client is told about
/// (the same game events that already play sounds and open pop-ups), a burst flashes on the hex
/// and the strength lost floats up from it: red when it is your unit, yellow when it is your
/// attack landing. A destroyed unit gets a bigger burst and "DESTROYED".
/// It reads events and game state only; it never sends anything or changes any state.
/// </summary>
public class CombatFx
{
    private class Hit
    {
        public int Row, Col;
        public DateTime Start;
        public bool Destroyed;
        public bool Mine;          // the unit hit belongs to this player
        public string Text = "";
    }

    private const double HIT_SECONDS = 1.5;
    private const double KILL_SECONDS = 2.0;

    private static readonly Color MINE_HIT = new Color(240, 80, 60);
    private static readonly Color THEIRS_HIT = new Color(250, 214, 70);

    private readonly List<Hit> hits = new List<Hit>();
    private readonly object lockObject = new object();

    public void OnGameEvent(GameEvent gameEvent, GameState? gameState)
    {
        if (gameEvent == null || gameEvent.EventType == null || gameEvent.MapHex == null)
            return;
        string type = gameEvent.EventType;
        bool attacked = type == GameEvent.GAME_EVENT_UNIT_ATTACKED || type == GameEvent.GAME_EVENT_ENEMY_UNIT_ATTACKED;
        bool destroyed = type == GameEvent.GAME_EVENT_UNIT_DESTROYED || type == GameEvent.GAME_EVENT_ENEMY_UNIT_DESTROYED;
        if (!attacked && !destroyed)
            return;
        bool mine = type == GameEvent.GAME_EVENT_UNIT_ATTACKED || type == GameEvent.GAME_EVENT_UNIT_DESTROYED;

        string text = destroyed ? "DESTROYED" : "HIT";
        if (attacked)
        {
            // Strength lost = what this client last saw minus what the event reports.
            try
            {
                Unit? reported = gameEvent.Unit;
                Map? map = gameState?.Map;
                if (reported != null && reported.Id != null && map != null && map.UnitIdToUnit.ContainsKey(reported.Id))
                {
                    int lost = map.UnitIdToUnit[reported.Id].StrengthPoints - Math.Max(reported.StrengthPoints, 0);
                    if (lost > 0)
                        text = "-" + lost;
                }
            }
            catch (Exception) { }
        }
        lock (lockObject)
        {
            hits.Add(new Hit
            {
                Row = gameEvent.MapHex.Y, Col = gameEvent.MapHex.X, Start = DateTime.Now,
                Destroyed = destroyed, Mine = mine, Text = text
            });
        }
    }

    public void Draw(SpriteBatch spriteBatch, Func<int, int, Vector2> hexCenter, Rectangle clip,
                     Dictionary<string, Texture2D> textures)
    {
        List<Hit> snapshot;
        lock (lockObject)
        {
            hits.RemoveAll(h => (DateTime.Now - h.Start).TotalSeconds > (h.Destroyed ? KILL_SECONDS : HIT_SECONDS));
            if (hits.Count == 0)
                return;
            snapshot = new List<Hit>(hits);
        }
        Texture2D? burst = textures.ContainsKey("fx-burst") ? textures["fx-burst"] : null;
        SpriteFontBase? font = Theme.Heading(22);
        DateTime now = DateTime.Now;
        // Several hits on one hex in a row stack their numbers instead of overprinting.
        Dictionary<long, int> perHex = new Dictionary<long, int>();
        foreach (Hit h in snapshot)
        {
            double t = (now - h.Start).TotalSeconds;
            double life = h.Destroyed ? KILL_SECONDS : HIT_SECONDS;
            Vector2 c = hexCenter(h.Row, h.Col);
            if (!clip.Contains((int)c.X, (int)c.Y))
                continue;
            long key = ((long)h.Row << 32) | (uint)h.Col;
            perHex.TryGetValue(key, out int stack);
            perHex[key] = stack + 1;

            // Burst: grows quickly, then fades. A kill also leaves a slower, wider ring.
            if (burst != null)
            {
                double grow = Math.Min(t / 0.22, 1.0);
                float fade = (float)Math.Clamp(1.0 - (t - 0.15) / (h.Destroyed ? 0.9 : 0.55), 0.0, 1.0);
                float scale = (float)((h.Destroyed ? 1.25 : 0.85) * (0.35 + 0.65 * grow));
                Color tint = h.Destroyed ? new Color(255, 120, 40) : new Color(255, 180, 70);
                if (fade > 0)
                    spriteBatch.Draw(burst, c, null, tint * fade, (float)(t * 1.5), new Vector2(32, 32), scale,
                                     SpriteEffects.None, 0.22f);
                if (h.Destroyed)
                {
                    float ringFade = (float)Math.Clamp(1.0 - t / 1.3, 0.0, 1.0);
                    float ringScale = (float)(0.8 + t * 1.4);
                    if (ringFade > 0)
                        spriteBatch.Draw(burst, c, null, new Color(60, 56, 52) * (0.55f * ringFade), 0f, new Vector2(32, 32),
                                         ringScale, SpriteEffects.None, 0.23f);
                }
            }

            // Floating text: rises and fades over its life.
            if (font != null)
            {
                float alpha = (float)Math.Clamp((life - t) / 0.5, 0.0, 1.0);
                Vector2 size = font.MeasureString(h.Text);
                float rise = (float)(Math.Min(t, 1.0) * 26.0);
                Vector2 pos = new Vector2(c.X - size.X / 2f, c.Y - 30 - rise - stack * 20);
                Color color = h.Mine ? MINE_HIT : THEIRS_HIT;
                if (clip.Contains(new Rectangle((int)pos.X, (int)pos.Y, (int)size.X, (int)size.Y)))
                {
                    // dark edge so the number reads on any terrain
                    foreach (Vector2 o in new[] { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(0, -1), new Vector2(0, 1), new Vector2(1, 1) })
                        font.DrawText(spriteBatch, h.Text, pos + o, new Color(10, 12, 16) * alpha, 0f, Vector2.Zero, null, 0.21f);
                    font.DrawText(spriteBatch, h.Text, pos, color * alpha, 0f, Vector2.Zero, null, 0.20f);
                }
            }
        }
    }
}
