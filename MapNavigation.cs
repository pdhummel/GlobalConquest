using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Myra.Graphics2D.UI;
using static GameConstants;

namespace GlobalConquest;

/// <summary>
/// Easier ways to move around the map, added alongside the existing arrow keys, d-pad and
/// mini-map click (which are unchanged):
///   - hold the middle mouse button and drag to pan;
///   - mouse wheel scrolls up and down, Shift + wheel scrolls sideways;
///   - Shift + arrow keys scroll faster;
///   - Home centres the map on your home base.
/// Navigation only: it moves the view and never sends anything to the game.
/// </summary>
public class MapNavigation
{
    private const int WHEEL_STEP = 90;     // pixels per wheel notch
    private const int FAST_ARROW_STEP = 14; // extra pixels per frame with Shift held

    private readonly GlobalConquestGame gcGame;
    private bool dragging;
    private Point dragLast;
    private KeyboardState previousKeys;

    public MapNavigation(GlobalConquestGame gcGame)
    {
        this.gcGame = gcGame;
    }

    public void Update(MouseState previousMouse, MouseState mouse, KeyboardState keys)
    {
        KeyboardState previousKeys = this.previousKeys;
        this.previousKeys = keys;
        var screen = gcGame.MainGameScreen;
        if (screen == null || !screen.IsVisible || screen.MapPanel == null || screen.MapPanel.Width == null || screen.MapPanel.Height == null)
        {
            dragging = false;
            return;
        }
        if (!gcGame.IsActive)
        {
            dragging = false;
            return;
        }
        Rectangle map = new Rectangle(screen.MapPanel.Left, screen.MapPanel.Top, (int)screen.MapPanel.Width, (int)screen.MapPanel.Height);
        bool overMap = map.Contains(mouse.Position) && !windowUnderPointer(mouse.Position) &&
                       !(screen.ContextMenu != null && screen.ContextMenu.IsContextMenuVisible() && screen.ContextMenu.IsMouseInside(mouse));

        // Middle-button drag
        if (mouse.MiddleButton == ButtonState.Pressed)
        {
            if (!dragging && previousMouse.MiddleButton == ButtonState.Released && overMap)
            {
                dragging = true;
                dragLast = mouse.Position;
            }
            else if (dragging)
            {
                Point delta = mouse.Position - dragLast;
                if (delta != Point.Zero)
                {
                    gcGame.panMapBy(-delta.X, -delta.Y);
                    dragLast = mouse.Position;
                }
            }
        }
        else
        {
            dragging = false;
        }

        // Mouse wheel
        int wheel = mouse.ScrollWheelValue - previousMouse.ScrollWheelValue;
        if (wheel != 0 && overMap)
        {
            int notches = wheel / 120;
            if (notches == 0)
                notches = Math.Sign(wheel);
            bool sideways = keys.IsKeyDown(Keys.LeftShift) || keys.IsKeyDown(Keys.RightShift);
            if (sideways)
                gcGame.panMapBy(-notches * WHEEL_STEP, 0);
            else
                gcGame.panMapBy(0, -notches * WHEEL_STEP);
        }

        if (typingInTextBox())
            return;

        // Shift + arrows: faster scrolling on top of the normal arrow-key scroll.
        if (keys.IsKeyDown(Keys.LeftShift) || keys.IsKeyDown(Keys.RightShift))
        {
            int dx = 0, dy = 0;
            if (keys.IsKeyDown(Keys.Left)) dx -= FAST_ARROW_STEP;
            if (keys.IsKeyDown(Keys.Right)) dx += FAST_ARROW_STEP;
            if (keys.IsKeyDown(Keys.Up)) dy -= FAST_ARROW_STEP;
            if (keys.IsKeyDown(Keys.Down)) dy += FAST_ARROW_STEP;
            if (dx != 0 || dy != 0)
                gcGame.panMapBy(dx, dy);
        }

        // Home: centre on your home base.
        if (keys.IsKeyDown(Keys.Home) && !previousKeys.IsKeyDown(Keys.Home))
            centerOnHomeBase();
    }

    public void centerOnHomeBase()
    {
        try
        {
            Map map = gcGame.Client.GameState.Map;
            Player player = gcGame.identifySelf();
            if (player == null || player.FactionColor == null || NATIVE_COLOR.Equals(player.FactionColor))
                return;
            if (map?.MetroLocationPoints != null && map.MetroLocationPoints.ContainsKey(player.FactionColor))
            {
                Point metro = map.MetroLocationPoints[player.FactionColor];
                gcGame.centerMapOnHex(metro.Y, metro.X);
            }
        }
        catch (Exception ex)
        {
            Globals.Log("MapNavigation.centerOnHomeBase(): " + ex.Message);
        }
    }

    // A window (settings, build, notices...) under the pointer gets the wheel and drag, not the map.
    private bool windowUnderPointer(Point p)
    {
        Desktop? desktop = gcGame.MainGameScreen?.grid?.Desktop;
        if (desktop == null)
            return false;
        foreach (Widget w in desktop.Widgets)
        {
            if (w is Window window && window.Visible && window.Bounds.Contains(p))
                return true;
        }
        return false;
    }

    // True only while a text box that is actually on screen has the keyboard. (A hidden screen's
    // text box can keep the focus after that screen is closed.)
    private bool typingInTextBox()
    {
        Desktop? desktop = gcGame.MainGameScreen?.grid?.Desktop;
        if (desktop?.FocusedKeyboardWidget is not TextBox textBox)
            return false;
        Widget? w = textBox;
        while (w != null)
        {
            if (!w.Visible)
                return false;
            if (w.Parent == null)
                return desktop.Widgets.Contains(w);
            w = w.Parent;
        }
        return false;
    }
}
