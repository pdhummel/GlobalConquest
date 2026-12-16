using System.Windows;
using GlobalConquest.HexMapEngine.Structures;
using GlobalConquest.Actions;
using GlobalConquest.Units;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Myra;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.TextureAtlases;
using Myra.Graphics2D.UI;
using HorizontalAlignment = Myra.Graphics2D.UI.HorizontalAlignment;
using static UnitConstants;
using static GameConstants;
using Point = Microsoft.Xna.Framework.Point;
using Thickness = Myra.Graphics2D.Thickness;
using Microsoft.Xna.Framework.Input;
using Panel = Myra.Graphics2D.UI.Panel;
using SolidBrush = Myra.Graphics2D.Brushes.SolidBrush;

namespace GlobalConquest.UI;

public class MainGameScreen
{
    Game game;
    public GlobalConquestGame gcGame;
    public Grid grid;

    public Panel MapPanel { get; } = new Panel();
    public Panel FactionsPanel { get; } = new Panel();
    public Panel MiniMapPanel { get; } = new Panel();
    public Panel DetailsPanel { get; } = new Panel();
    FactionsPanelView factionsPanelView = null;
    DetailsPanelView detailsPanelView = null;

    public Panel MainGameMenuPanel { get; } = new Panel();
    public MainGameMenu MainGameMenu { get; set; }

    public bool IsVisible { get; set; } = true;
    public ContextMenu ContextMenu { get; set; }

    private Dictionary<string, Window> locationToPopupWindow = new Dictionary<string, Window>();
    private Dictionary<string, Window> unitIdToPopupWindow = new Dictionary<string, Window>();
    private Dictionary<int, int> popupStacks = new Dictionary<int, int>();



    public MainGameScreen(Game game, Grid grid)
    {
        this.game = game;
        this.grid = grid;
        gcGame = ((GlobalConquestGame)game);
        gcGame.MainGameScreen = this;
        ContextMenu = new ContextMenu(this);
    }


    public void LoadContent()
    {
        MainGameMenuPanel.Width = game.Window.ClientBounds.Width;
        MainGameMenuPanel.Height = 24;
        MainGameMenuPanel.Border = new SolidBrush(Theme.Line);
        MainGameMenuPanel.BorderThickness = new Thickness(0, 0, 0, 1);
        MainGameMenuPanel.Background = new SolidBrush(Theme.Bar);   // visual: theme

        MapPanel.Width = game.Window.ClientBounds.Width - 250;
        MapPanel.Height = game.Window.ClientBounds.Height;
        MapPanel.Border = new SolidBrush(Theme.Line);
        MapPanel.BorderThickness = new Thickness(2);

        FactionsPanel.Width = 250;
        FactionsPanel.Height = 200; //game.Window.ClientBounds.Height / 3;
        FactionsPanel.Border = new SolidBrush(Theme.Line);
        FactionsPanel.BorderThickness = new Thickness(2);
        FactionsPanel.Background = new SolidBrush(Theme.Panel);   // visual: theme

        MiniMapPanel.Width = 250;
        MiniMapPanel.Height = game.Window.ClientBounds.Height / 3;
        MiniMapPanel.Border = new SolidBrush(Theme.Line);
        MiniMapPanel.BorderThickness = new Thickness(2);

        DetailsPanel.Width = 250;
        DetailsPanel.Height = game.Window.ClientBounds.Height - FactionsPanel.Height - MiniMapPanel.Height;
        DetailsPanel.Border = new SolidBrush(Theme.Line);
        DetailsPanel.BorderThickness = new Thickness(2);
        DetailsPanel.Background = new SolidBrush(Theme.Panel);   // visual: theme
        DetailsPanel.Padding = new Thickness(8, 6, 8, 6);

        game.Window.ClientSizeChanged += Window_ClientSizeChanged;
        relayout();   // visual only: menu-bar-aware layout from the start
        MainGameMenu = new MainGameMenu(this);

    }

    public void show()
    {
        MainGameMenuPanel.Left = 0;
        MainGameMenuPanel.Top = 0;
        grid.Desktop.Widgets.Add(MainGameMenuPanel);
        MainGameMenuPanel.Visible = true;

        if (gcGame.Server?.gameState?.GameSettings?.IsStandaloneServer == true)
        {
            // Standalone Server: hide Main Map, Mini Map, and Details Panel
            MapPanel.Visible = false;
            MiniMapPanel.Visible = false;
            DetailsPanel.Visible = false;

            grid.Desktop.Widgets.Add(FactionsPanel);
            FactionsPanel.Left = 0;
            FactionsPanel.Top = (int)MainGameMenuPanel.Height;
            FactionsPanel.Visible = true;
        }
        else
        {
            MapPanel.Left = 0;
            MapPanel.Top = (int)MainGameMenuPanel.Height;
            grid.Desktop.Widgets.Add(MapPanel);
            MapPanel.Visible = true;

            grid.Desktop.Widgets.Add(FactionsPanel);
            FactionsPanel.Left = (int)MapPanel.Width;
            FactionsPanel.Top = (int)MainGameMenuPanel.Height;
            FactionsPanel.Visible = true;

            grid.Desktop.Widgets.Add(MiniMapPanel);
            MiniMapPanel.Left = (int)MapPanel.Width;
            MiniMapPanel.Top = (int)MainGameMenuPanel.Height + (int)FactionsPanel.Height;
            MiniMapPanel.Visible = true;

            grid.Desktop.Widgets.Add(DetailsPanel);
            DetailsPanel.Left = (int)MapPanel.Width;
            if (MiniMapPanel.Height == null)
            {
                MiniMapPanel.Height = FactionsPanel.Height;
            }
            DetailsPanel.Top = (int)MainGameMenuPanel.Height + (int)FactionsPanel.Height + (int)MiniMapPanel.Height;
            DetailsPanel.Visible = true;
        }
        IsVisible = true;
        showTimedMessagePopup("loading", 5);
    }

    public void hide()
    {
        MainGameMenuPanel.Visible = false;
        MapPanel.Visible = false;
        FactionsPanel.Visible = false;
        MiniMapPanel.Visible = false;
        DetailsPanel.Visible = false;

        try
        {
            MainGameMenuPanel.RemoveFromParent();
            MapPanel.RemoveFromParent();
            FactionsPanel.RemoveFromParent();
            MiniMapPanel.RemoveFromParent();
            DetailsPanel.RemoveFromParent();
        }
        catch(Exception exIgnore) {}
        IsVisible = false;
    }

    private void Window_ClientSizeChanged(object sender, System.EventArgs e)
    {
        if (gcGame.Server?.gameState?.GameSettings?.IsStandaloneServer == true)
        {
            if (game.Window.ClientBounds.Width > 1000)
            {
                FactionsPanel.Left = 0;
                FactionsPanel.Height = 200;
            }
            return;
        }
        relayout();
    }

    // Visual only: lay the screen out for the current window size. The side column stays 250
    // wide at the right edge; the map takes the rest. Heights leave room for the 24 px menu bar
    // (they used to add up to the whole window height and run 24 px past the bottom), the menu
    // bar follows the window width, and small windows are handled too (the old code skipped
    // anything 1000 px wide or less).
    public void relayout()
    {
        int width = game.Window.ClientBounds.Width;
        int height = game.Window.ClientBounds.Height;
        if (width <= 0 || height <= 0)
            return;
        int menuHeight = MainGameMenuPanel.Height ?? 24;
        int side = 250;
        int available = Math.Max(height - menuHeight, 300);

        MainGameMenuPanel.Width = width;
        MapPanel.Width = Math.Max(width - side, 320);
        MapPanel.Height = available;
        FactionsPanel.Left = (int)MapPanel.Width;
        MiniMapPanel.Left = (int)MapPanel.Width;
        DetailsPanel.Left = (int)MapPanel.Width;

        FactionsPanel.Height = 200;
        int miniMap = Math.Clamp(height / 3, 120, Math.Max(120, available - 200 - 220));
        MiniMapPanel.Height = miniMap;
        DetailsPanel.Height = Math.Max(available - 200 - miniMap, 120);

        MiniMapPanel.Top = menuHeight + (int)FactionsPanel.Height;
        DetailsPanel.Top = menuHeight + (int)FactionsPanel.Height + (int)MiniMapPanel.Height;
    }

    public bool IsContextMenuVisible()
    {
        return ContextMenu.IsContextMenuVisible();
        //if (MapPanel.Widgets.Count > 0)
        //{
        //    Widget widget = MapPanel.Widgets[0];
        //    return widget.Visible;
        //}
        //return false;
    }


    public void drawFactionsPanel()
    {
        //Globals.Log("MainGameScreen.drawFactionsPanel()");
        if (factionsPanelView == null)
            factionsPanelView = new FactionsPanelView(gcGame, FactionsPanel);
        factionsPanelView.drawFactionsPanel();
    }


    public void drawDetailsPanel(GlobalConquestGame gcGame, MapHex lastSelectedHex, SpriteFont font, MouseState currentMouseState)
    {
        if (detailsPanelView == null)
            detailsPanelView = new DetailsPanelView(gcGame, DetailsPanel);
        detailsPanelView.drawDetailsPanel();
        updateCountdownBadge();
    }

    // Visual only: a large countdown badge at the right of the menu bar while the execution
    // countdown runs (Timed and Grace modes). It reads SecondsRemainingUntilExecution only.
    // The server stops sending new values when everyone is ready early, which can leave an old
    // number behind, so the badge shows only while the number has changed in the last 2.5 s.
    private Label countdownBadge = null;
    public bool IsCountdownRunning { get; private set; }
    private int lastCountdownValue = -1;
    private DateTime lastCountdownChange = DateTime.MinValue;

    private void updateCountdownBadge()
    {
        if (countdownBadge == null)
        {
            countdownBadge = new Label();
            countdownBadge.HorizontalAlignment = HorizontalAlignment.Right;
            countdownBadge.VerticalAlignment = VerticalAlignment.Center;
            countdownBadge.Padding = new Thickness(12, 0, 12, 0);
            countdownBadge.Margin = new Thickness(0, 0, 4, 0);
            countdownBadge.Visible = false;
            if (Theme.HeadingSemi(18) != null) countdownBadge.Font = Theme.HeadingSemi(18);
            MainGameMenuPanel.Widgets.Add(countdownBadge);
        }
        GameState gameState = gcGame.Client?.GameState;
        if (gameState == null)
        {
            countdownBadge.Visible = false;
            return;
        }
        int seconds = gameState.SecondsRemainingUntilExecution;
        DateTime now = DateTime.Now;
        if (seconds != lastCountdownValue)
        {
            lastCountdownValue = seconds;
            lastCountdownChange = now;
        }
        bool running = seconds > 0 && (now - lastCountdownChange).TotalSeconds < 2.5 &&
                       GAME_PHASE_PLAN.Equals(gameState.CurrentPhase);   // not once execution has begun
        IsCountdownRunning = running;
        countdownBadge.Visible = running;
        if (!running)
            return;
        bool urgent = seconds <= 10;
        bool flash = urgent && now.Millisecond < 500;
        countdownBadge.Text = "EXECUTE IN " + seconds + "s";
        countdownBadge.Background = new SolidBrush(urgent ? (flash ? new Color(230, 60, 50) : new Color(150, 32, 28)) : new Color(70, 58, 12));
        countdownBadge.TextColor = urgent ? Color.White : Theme.Accent;
    }

    public void HideContextMenu()
    {
        ContextMenu.HideContextMenu();
    }
    public void ShowContextMenu(Unit unit)
    {
        if (AIRPLANE.Equals(unit.UnitType) && unit.StrengthPoints > 0)
        {
            ContextMenu.ShowContextMenuForPlane(unit);
        }
        else if (! gcGame.IsShowAirplanes)
            ContextMenu.ShowContextMenu(unit);
    }
    public void ShowContextMenu(MapHex mapHex)
    {
        ContextMenu.ShowContextMenu(mapHex);
    }
    public void ShowContextMenu(MapHex mapHex, bool isBurb)
    {
        ContextMenu.ShowContextMenu(mapHex, isBurb);
    }

    public bool IsShowContextMenu()
    {
        return ContextMenu.IsShowContextMenu;
    }

    public void showMessage(string message)
    {
        Window window = new Window
        {
            Title = message
        };
        FormKit.MessageCard(window, true);   // visual only
        window.ShowModal(grid.Desktop);
    }

    public void showTimedMessagePopup(string message, int seconds)
    {
        Window window = new Window
        {
            Title = message
        };
        FormKit.MessageCard(window, false);   // visual only
        window.Show(grid.Desktop);
        Thread timedWindowCloseThread = new Thread(() => timedWindowClose(window, seconds, null));
        timedWindowCloseThread.IsBackground = true;
        timedWindowCloseThread.Start();

    }

    public void showTimedLocationPopup(string message, int seconds, MapHex mapHex)
    {
        if (mapHex == null)
            return;
        Unit unit = mapHex.getUnit();

        Window window = new Window
        {
            Title = message
        };
        styleNotice(window, message);   // visual only
        window.Closing += (s, a) =>
        {
            if (popupStacks.ContainsKey(window.Top))
                popupStacks[window.Top] -= 1;
        };
        mapHex.IsHighlighted = true;
        gcGame.Client.GameState.Map.Hexes[mapHex.Y, mapHex.X].IsHighlighted = true;

        var locationButton = new Button()
        {
            // Visual only: a compact "Show on map" key (was "Jump to x,y").
            Content = new Label
            {
                Text = "Show on map  ·  " + mapHex.X + ", " + mapHex.Y,
                TextColor = Theme.Text,
            },
            Background = new SolidBrush(new Color(38, 45, 57)),
            OverBackground = new SolidBrush(new Color(58, 67, 82)),
            Border = new SolidBrush(Theme.LineStrong),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(8, 2, 8, 2),
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        locationButton.Click += (s, a) =>
        {
            // Navigation fix: centre the map on the hex. (scrollToPosition takes pixel
            // positions, so passing the hex's row and column scrolled to the top-left corner.)
            gcGame.centerMapOnHex(mapHex.Y, mapHex.X);
            mapHex.IsHighlighted = true;
            cleanUpPopup(window, mapHex);
        };
        window.Content = locationButton;
        // Visual only: notices stack in the top-right corner of the map instead of covering
        // the team cards.
        int leftPosition = MapPanel.Left + (int)MapPanel.Width - NOTICE_WIDTH - 12;
        int topPosition = MapPanel.Top + 10;
        //int width = gcGame.GraphicsDevice.Viewport.Width;
        //if (width > 1900)
        //    leftPosition = FactionsPanel.Left - 250;
        Point position = new Point(leftPosition, topPosition);
        bool gotPosition = false;
        if (locationToPopupWindow.ContainsKey(mapHex.X + "," + mapHex.Y))
        {
            Window oldWindow = locationToPopupWindow[mapHex.X + "," + mapHex.Y];
            if (oldWindow != null && oldWindow.Visible)
            {
                position = new Point(oldWindow.Left, oldWindow.Top);
                oldWindow.Close();                
            }
            gotPosition = true;
        }
        if (unit != null && unitIdToPopupWindow.ContainsKey(unit.Id))
        {
            Window oldWindow = unitIdToPopupWindow[unit.Id];
            if (!gotPosition && oldWindow != null && oldWindow.Visible)
            {
                position = new Point(oldWindow.Left, oldWindow.Top);
                oldWindow.Close();
            }
            gotPosition = true;
        }
        if (!gotPosition)
        {
            int popupStacksCount = 0;
            foreach (int key in popupStacks.Keys)
            {
                if(popupStacks[key] > 0)
                    popupStacksCount += 1;
            }
            position = new Point(leftPosition, topPosition + (popupStacksCount % 4) * 64);
        }
        window.Show(grid.Desktop, position);
        if (popupStacks.ContainsKey(window.Top))
            popupStacks[window.Top] += 1;
        else
            popupStacks[window.Top] = 1;
        locationToPopupWindow[mapHex.X + "," + mapHex.Y] = window;
        if (unit != null)
            unitIdToPopupWindow[unit.Id] = window;
        Thread timedWindowCloseThread = new Thread(() => timedWindowClose(window, seconds, mapHex));
        timedWindowCloseThread.IsBackground = true;
        timedWindowCloseThread.Start();
        fadeNotice(window, seconds);   // visual only
    }

    // ------------------------------------------------------------------ visual only: end screen
    /// <summary>
    /// The end-of-game screen (replaces the plain message box for won / lost): a headline, the
    /// game's own message, the turn count and the four teams ranked by the game's score.
    /// </summary>
    public void showGameOver(string headline, string message, bool won)
    {
        try
        {
            GameState gameState = gcGame.Client.GameState;
            Player me = gcGame.identifySelf();
            Color headColor = won ? Theme.Accent : new Color(230, 70, 60);

            VerticalStackPanel body = new VerticalStackPanel { Spacing = 4, Padding = new Thickness(24, 10, 24, 16), MinWidth = 420 };
            Label head = new Label { Text = headline, TextColor = headColor, HorizontalAlignment = HorizontalAlignment.Center };
            if (Theme.Heading(56) != null) head.Font = Theme.Heading(56);
            body.Widgets.Add(head);
            Label msg = new Label { Text = message, TextColor = Theme.Text, HorizontalAlignment = HorizontalAlignment.Center };
            if (Theme.BodySemi(18) != null) msg.Font = Theme.BodySemi(18);
            body.Widgets.Add(msg);
            Label turns = new Label { Text = "after " + (gameState.CurrentTurn + 1) + " turns", TextColor = Theme.Muted, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 10) };
            if (Theme.Body(14) != null) turns.Font = Theme.Body(14);
            body.Widgets.Add(turns);

            Label standings = new Label { Text = "FINAL STANDINGS", TextColor = Theme.Muted };
            if (Theme.HeadingSemi(13) != null) standings.Font = Theme.HeadingSemi(13);
            body.Widgets.Add(standings);

            List<Faction> factions = new List<Faction>();
            foreach (string color in FACTION_COLORS)
                if (gameState.Factions.ColorToFaction.ContainsKey(color))
                    factions.Add(gameState.Factions.ColorToFaction[color]);
            factions.Sort((a, b) => endScore(gameState, b).CompareTo(endScore(gameState, a)));
            int rank = 1;
            foreach (Faction faction in factions)
            {
                bool mine = me != null && faction.Color != null && faction.Color.Equals(me.FactionColor);
                Grid row = new Grid
                {
                    ColumnSpacing = 10,
                    Padding = new Thickness(8, 3, 10, 3),
                    Background = new SolidBrush(mine ? headColor * 0.16f : Theme.Card),
                    Border = new SolidBrush(mine ? headColor : Theme.Line),
                    BorderThickness = new Thickness(1),
                };
                row.ColumnsProportions.Add(new Proportion(ProportionType.Pixels, 22));
                row.ColumnsProportions.Add(new Proportion(ProportionType.Pixels, 52));
                row.ColumnsProportions.Add(new Proportion(ProportionType.Fill));
                row.ColumnsProportions.Add(new Proportion(ProportionType.Auto));
                Label place = new Label { Text = "" + rank, TextColor = rank == 1 ? Theme.Accent : Theme.Muted, VerticalAlignment = VerticalAlignment.Center };
                if (Theme.Heading(20) != null) place.Font = Theme.Heading(20);
                Grid.SetColumn(place, 0);
                row.Widgets.Add(place);
                string iconKey = factionIconKey(faction.Color);
                if (gcGame.GetTextures().ContainsKey(iconKey))
                {
                    Image icon = new Image { Renderable = new TextureRegion(gcGame.GetTextures()[iconKey]), Width = 52, Height = 36 };
                    Grid.SetColumn(icon, 1);
                    row.Widgets.Add(icon);
                }
                string name = faction.Name;
                if (faction.Color != null && gameState.Players.colorToPlayer.ContainsKey(faction.Color))
                    name = gameState.Players.colorToPlayer[faction.Color].Name;
                Label nameLabel = new Label { Text = name + (mine ? "  (you)" : ""), TextColor = Theme.Text, VerticalAlignment = VerticalAlignment.Center };
                if (Theme.BodySemi(16) != null) nameLabel.Font = Theme.BodySemi(16);
                Grid.SetColumn(nameLabel, 2);
                row.Widgets.Add(nameLabel);
                Label score = new Label { Text = "" + endScore(gameState, faction), TextColor = Theme.Text, VerticalAlignment = VerticalAlignment.Center };
                if (Theme.Heading(24) != null) score.Font = Theme.Heading(24);
                Grid.SetColumn(score, 3);
                row.Widgets.Add(score);
                body.Widgets.Add(row);
                rank++;
            }

            Window window = new Window { Title = "" };
            Button close = new Button
            {
                Id = "okButton",
                Content = new Label { Text = "Close", HorizontalAlignment = HorizontalAlignment.Center },
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 14, 0, 0),
                Width = 140,
            };
            close.Click += (s, a) => window.Close();
            body.Widgets.Add(close);
            window.Content = body;
            window.Border = new SolidBrush(headColor);
            window.BorderThickness = new Thickness(0, 3, 0, 0);
            FormKit.Restyle(window.Content);
            window.ShowModal(grid.Desktop);
        }
        catch (Exception ex)
        {
            // Never lose the result: fall back to the original message box.
            Globals.Log("showGameOver(): " + ex);
            showMessage(message);
        }
    }

    private static int endScore(GameState gameState, Faction faction)
    {
        // The same score the team cards show for the game's scoring option.
        int score = faction.CombinedScore;
        if (VICTORY_INCOME.Equals(gameState.GameSettings.ScoringOption))
            score = faction.IncomeScore;
        else if (VICTORY_HEAD_COUNT.Equals(gameState.GameSettings.ScoringOption))
            score = faction.HeadCountScore;
        else if (GlobalConquest.Burbs.BURB_CAPITAL.Equals(gameState.GameSettings.ScoringOption))
            score = faction.CapitalScore;
        return score;
    }

    private static string factionIconKey(string? color)
    {
        switch (color)
        {
            case AMBER: return "amber-array";
            case OCHER: return "ocher-order";
            case MAGENTA: return "magenta-mob";
            case CYAN: return "cyan-circle";
            default: return "amber-array";
        }
    }

    // ------------------------------------------------------------------ visual only: notices
    private const int NOTICE_WIDTH = 300;

    private static Color noticeColor(string message)
    {
        string m = (message ?? "").ToLowerInvariant();
        if (m.Contains("destroyed") || m.Contains("lost") || m.Contains("sabotaged"))
            return new Color(230, 70, 60);
        if (m.Contains("attacked"))
            return new Color(245, 150, 40);
        if (m.Contains("captured") || m.Contains("succeeded") || m.Contains("suceeded"))
            return new Color(80, 210, 110);
        if (m.Contains("discovered"))
            return new Color(110, 170, 240);
        return Theme.Accent;
    }

    private void styleNotice(Window window, string message)
    {
        Color accent = noticeColor(message);
        window.Width = NOTICE_WIDTH;
        window.Background = new SolidBrush(new Color(20, 24, 31) * 0.96f);
        window.Border = new SolidBrush(accent);
        window.BorderThickness = new Thickness(4, 1, 1, 1);
        window.Padding = new Thickness(8, 4, 6, 6);
        window.TitleTextColor = Theme.Text;
        if (Theme.BodySemi(14) != null) window.TitleFont = Theme.BodySemi(14);
        window.Opacity = 0f;
    }

    // Fades a notice in, then out just before Paul's timer closes it.
    private void fadeNotice(Window window, int seconds)
    {
        Thread fade = new Thread(() =>
        {
            try
            {
                for (int i = 1; i <= 8; i++)
                {
                    window.Opacity = i / 8f;
                    Thread.Sleep(25);
                }
                int waitMs = Math.Max(0, seconds * 1000 - 200 - 900);
                Thread.Sleep(waitMs);
                for (int i = 9; i >= 0 && window.Visible; i--)
                {
                    window.Opacity = Math.Max(0.15f, i / 10f);
                    Thread.Sleep(80);
                }
            }
            catch (Exception) { }
        });
        fade.IsBackground = true;
        fade.Start();
    }

    private void timedWindowClose(Window window, int secondsToAppear, MapHex mapHex)
    {
        DateTime startDateTime = DateTime.Now;
        int durationInSeconds = (int)((TimeSpan)(DateTime.Now - startDateTime)).TotalSeconds;
        int secondsRemaining = secondsToAppear - durationInSeconds;
        while (window != null && window.Visible &&  secondsRemaining > 0)
        {
            Thread.Sleep(1000);
            durationInSeconds = (int)((TimeSpan)(DateTime.Now - startDateTime)).TotalSeconds;
            secondsRemaining = secondsToAppear - durationInSeconds;
        }
        if (mapHex != null)
            cleanUpPopup(window, mapHex);
        else if (window != null)
            window.Close();
    }

    private void cleanUpPopup(Window window, MapHex mapHex)
    {
        bool shouldCleanup = false;
        if (!locationToPopupWindow.ContainsKey(mapHex.X + "," + mapHex.Y))
        {
            shouldCleanup = true;
        }
        else if (locationToPopupWindow.ContainsKey(mapHex.X + "," + mapHex.Y))
        {
            try
            {
                Window currentWindow = locationToPopupWindow[mapHex.X + "," + mapHex.Y];
                if (currentWindow != null && currentWindow.Equals(window))
                {
                    shouldCleanup = true;
                    locationToPopupWindow.Remove(mapHex.X + "," + mapHex.Y);
                }
            }
            catch(Exception ex) {}
        }
        Unit unit = mapHex.getUnit();
        if (unit != null && unitIdToPopupWindow.ContainsKey(unit.Id))
        {
            try
            {
                Window currentWindow = unitIdToPopupWindow[unit.Id];
                if (currentWindow != null && currentWindow.Equals(window))
                {
                    unitIdToPopupWindow.Remove(unit.Id);
                }
            }
            catch(Exception ex) {}
        }
        //if (shouldCleanup)
        //{
        //    mapHex.IsHighlighted = false;
        //    gcGame.Client.GameState.Map.Hexes[mapHex.Y, mapHex.X].IsHighlighted = false;
        //}
        if (window != null)
        {
            try
            {
                window.Close();    
            }
            catch(Exception exIgnore) {}
        }

    }

}
