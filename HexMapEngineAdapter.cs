using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework;
using static GlobalConquest.Map;
using static GlobalConquest.Burbs;
using GlobalConquest.HexMapEngine;
using GlobalConquest.HexMapEngine.Classes;
using GlobalConquest.HexMapEngine.Structures;
using Vector2 = Microsoft.Xna.Framework.Vector2;
using GlobalConquest.Actions;
using GlobalConquest.Units;
using static UnitConstants;
using static GameConstants;
using Rectangle = Microsoft.Xna.Framework.Rectangle;
using Color = Microsoft.Xna.Framework.Color;

namespace GlobalConquest;

class HexMapEngineAdapter
{
    public Dictionary<string, HexTexture2D> terrain = new Dictionary<string, HexTexture2D>();
    Dictionary<int, HexTexture2D> idToTerrain = new Dictionary<int, HexTexture2D>();

    GraphicsDevice GraphicsDevice;
    Game game;
    GlobalConquestGame gcGame;
    private Microsoft.Xna.Framework.GraphicsDeviceManager coGraphicsDeviceManager;

    private int ciRowPosition = 0; // 24?
    private int ciColumnPosition = 0;
    private string csScrollDirection = "";  // R,L,U,D used for key-based scrolling
    private int ciScreenWidth = Globals.WIDTH;

    private int ciScreenHeight = Globals.HEIGHT;

    private int hexWidth;
    private int hexHeight;

    // Set by PreBase_Process_DrawEvent
    private HexTileMap coHexTileMap;

    // Set by LoadContent
    private Microsoft.Xna.Framework.Graphics.SpriteBatch coSpriteBatch;


    private Microsoft.Xna.Framework.Graphics.Texture2D coTexture2DTile;
    private Microsoft.Xna.Framework.Graphics.Texture2D coTextureYellowBorder2DTile;

    private Textures loadedTextures;


    public HexMapEngineAdapter(Game game, GraphicsDevice graphicsDevice, GraphicsDeviceManager graphics, int hexHeight, int hexWidth)
    {
        this.game = game;
        this.gcGame = (GlobalConquestGame)game;
        this.loadedTextures = gcGame.textures;
        this.GraphicsDevice = graphicsDevice;
        this.coGraphicsDeviceManager = graphics;
        this.hexHeight = hexHeight;
        this.hexWidth = hexWidth;
    }

    public void LoadContent()
    {
        Globals.Log("LoadContent(): enter");
        coSpriteBatch = Globals.spriteBatch;
        this.LoadContent(coSpriteBatch);
    }

    public void LoadContent(SpriteBatch coSpriteBatch)
    {
        Globals.Log("LoadContent(): enter");

        Globals.pixel = new Texture2D(GraphicsDevice, 1, 1);
        Globals.pixel.SetData<Color>(new Microsoft.Xna.Framework.Color[] { Color.White });

        Global.ACTUAL_MAP_WIDTH_IN_TILES = hexWidth;
        Global.ACTUAL_MAP_HEIGHT_IN_TILES = hexHeight;

        createHexTexture2D(0, TERRAIN_UNKNOWN, "unknown-flat-hex-72x72");
        createHexTexture2D(1, TERRAIN_SEA, "sea-flat-hex-72x72");
        createHexTexture2D(2, TERRAIN_GRASS, "grass-flat-hex-72x72");
        createHexTexture2D(3, TERRAIN_MOUNTAIN, "mountain-flat-hex-72x72");
        createHexTexture2D(4, TERRAIN_SWAMP, "swamp-flat-hex-72x72");
        createHexTexture2D(5, TERRAIN_FOREST, "forest-flat-hex-72x72");
        createHexTexture2D(6, "desert", "desert-flat-hex-72x72");


        Globals.Log("LoadContent(): hexHeight=" + hexHeight + ", hexWidth=" + hexWidth);
        updateMap();
        Globals.Log("LoadContent(): hex count=" + Global.MAP_HEX_TILE_ARRAY.Length);

        Myra.MyraEnvironment.Game = game;
    }

    public void updateMap()
    {
        if (Global.MAP_HEX_TILE_ARRAY != null && Global.MAP_HEX_TILE_ARRAY.Length > 0)
            return;
        Globals.Log("updateMap(): enter");
        HexTileMapLoad loHexTileMapLoad = new HexMapEngine.Classes.HexTileMapLoad(hexHeight, hexWidth);
        Global.MYRAUI_DEFAULT_SPRITE_FONT = loHexTileMapLoad.Load_MyraUIDefaultSpriteFont(game);
        Texture2D[,] textures = new Texture2D[hexHeight, hexWidth];
        //Globals.Log("updateMap(): hexes=" + gcGame.Client.GameState.Map.Hexes.GetLength(0) + "," + gcGame.Client.GameState.Map.Hexes.GetLength(1));
        for (int liY = 0; liY < hexHeight; liY++)
        {
            for (int liX = 0; liX < hexWidth; liX++)
            {
                //Globals.Log("updateMap(): x=" + liX + ", y=" + liY +
                //            ", h=" + gcGame.Client.GameState.Map.Hexes.GetLength(0) +
                //            ", w=" + gcGame.Client.GameState.Map.Hexes.GetLength(1));
                if (liY < gcGame.Client.GameState.Map.Hexes.GetLength(0) && liX < gcGame.Client.GameState.Map.Hexes.GetLength(1))
                {
                    string biome = gcGame.Client.GameState.Map.Hexes[liY, liX].Terrain;
                    if (terrain.ContainsKey(biome))
                        textures[liY, liX] = terrain[biome].TEXTURE2D_IMAGE_TILE;
                }
            }
        }
        HexTile[,] hexTiles = loHexTileMapLoad.Load_MapHexTileArray(textures);
        Global.MAP_HEX_TILE_ARRAY = hexTiles;
        Globals.Log("updateMap(): exit");

    }

    private HexTexture2D createHexTexture2D(int id, string name, string terrainFileName)
    {
        HexTexture2D hexTexture2D = createHexTexture2D(id, terrainFileName);
        terrain[name] = hexTexture2D;
        idToTerrain[id] = hexTexture2D;
        loadedTextures.textures[name] = hexTexture2D.TEXTURE2D_IMAGE_TILE;
        return hexTexture2D;
    }

    private HexTexture2D createHexTexture2D(int id, string terrainFileName)
    {
        HexTexture2D hexTexture2D = new HexTexture2D();
        Texture2D texture2D = game.Content.Load<Texture2D>(terrainFileName);
        hexTexture2D.TEXTURE2D_ID = id;
        hexTexture2D.TEXTURE2D_IMAGE_TILE = texture2D;
        return hexTexture2D;
    }

    public void Process_DrawEvent(GameTime gameTime, int maxPixelsX, int maxPixelsY)
    {
        //Globals.Log("Process_DrawEvent(): enter");
        // set screen background color
        //GraphicsDevice.Clear(Color.Black);
        Global.X_MAX_PIXELS = maxPixelsX;
        Global.Y_MAX_PIXELS = maxPixelsY;

        if (coHexTileMap == null)
        {
            coHexTileMap = new HexTileMap(coSpriteBatch,
                                                            Global.MYRAUI_DEFAULT_SPRITE_FONT,
                                                            coGraphicsDeviceManager,
                                                            coTexture2DTile,
                                                            coTextureYellowBorder2DTile);
        }
        //Globals.Log("Process_DrawEvent(): " + Global.MAP_HEX_TILE_ARRAY[0, 0]);
        //coHexTileMap.Draw_TileMap(csScrollDirection, ciRowPosition, ciColumnPosition);
        Draw_TileMap(csScrollDirection, ciRowPosition, ciColumnPosition);
        //DrawCities();
        //DrawUnits();
    }

    private void drawUnitAtHex(int row, int column, string unitTypeId, Rectangle? sourceRectangle, Unit? plane = null)
    {
        Vector2 currentPixelPosition = this.getCurrentPixelPosition();
        Vector2 rowColVector = new Vector2(column, row);
        Vector2 pixelVector = ConvertHexToPixels(rowColVector);
        //Globals.Log("drawUnitAtHex(): row=" + row + ", col=" + column +
        //    ", currentPixelX=" + currentPixelPosition.X + ", currentPixelY=" + currentPixelPosition.Y +
        //    ", pixelX=" + pixelVector.X + ", PixelY=" + pixelVector.Y
        //);
        if (pixelVector.X + Global.ACTUAL_TILE_WIDTH_IN_PIXELS < currentPixelPosition.X ||
            pixelVector.X > currentPixelPosition.X + gcGame.MainGameScreen.MapPanel.Width ||
            pixelVector.Y + Global.ACTUAL_TILE_HEIGHT_IN_PIXELS < currentPixelPosition.Y ||
            pixelVector.Y > currentPixelPosition.Y + gcGame.MainGameScreen.MapPanel.Height
           )
        {
            if (!TAG_MINI_MAP.Equals(Globals.spriteBatch?.Tag))
                return;
        }

        if (!TAG_MINI_MAP.Equals(Globals.spriteBatch?.Tag))
        {
            if (unitTypeId.Contains(AIRPLANE))
            {
                // Visual only: a plane stationed on a unit sits in the hex's top-right corner so it
                // does not cover the unit's token; a plane alone on a hex stays centred.
                Unit? unitBelow = gcGame.Client.GameState.Map.Hexes[row, column].getUnit();
                if (unitBelow != null && unitBelow.StrengthPoints > 0)
                {
                    pixelVector.X += 40 - currentPixelPosition.X;
                    pixelVector.Y += 3 - currentPixelPosition.Y;
                }
                else
                {
                    pixelVector.X += 20 - currentPixelPosition.X;
                    pixelVector.Y += 19 - currentPixelPosition.Y;
                }
            }
            else
            {
                pixelVector.X += 10 - currentPixelPosition.X;
                pixelVector.Y += 9 - currentPixelPosition.Y;
            }
        }
        else
        {
            pixelVector.X += 10;
            pixelVector.Y += 9;
        }
        if (!TAG_MINI_MAP.Equals(Globals.spriteBatch?.Tag) &&
            // Visual only: skip only what is wholly outside the panel; the scissor clip trims the rest.
            (pixelVector.X > gcGame.MainGameScreen.MapPanel.Left + gcGame.MainGameScreen.MapPanel.Width ||
            pixelVector.Y > gcGame.MainGameScreen.MapPanel.Top + gcGame.MainGameScreen.MapPanel.Height) ||
            pixelVector.Y < Global.Y_VIEW_OFFSET_PIXELS / 2 - Global.ACTUAL_TILE_HEIGHT_IN_PIXELS   // visual only: partly visible top row too (clipped)
            )
        {
            return;
        }
        float layerDepth = LAYER_UNIT;
        if (unitTypeId.Contains(AIRPLANE))
            layerDepth = LAYER_PLANE;
        // Visual only: a plane that has flown is grounded (TurnsUnavailable > 0); draw it dimmed
        // with an hourglass badge so used planes stand out. Reads the value; changes nothing.
        bool planeGrounded = plane != null && plane.TurnsUnavailable > 0;
        if (loadedTextures.units.ContainsKey(unitTypeId))
        {
            coSpriteBatch.Draw(
                                loadedTextures.units[unitTypeId],
                                pixelVector,
                                sourceRectangle,
                                planeGrounded ? new Color(110, 110, 110) : Color.White,
                                0.0f,
                                Vector2.Zero,
                                new Vector2(1.0f, 1.0f),
                                SpriteEffects.None,
                                layerDepth  // higher number at bottom
                                );
            if (!unitTypeId.Contains(AIRPLANE) && !TAG_MINI_MAP.Equals(Globals.spriteBatch?.Tag))
                drawHealthRing(row, column, pixelVector);
            if (planeGrounded && !TAG_MINI_MAP.Equals(Globals.spriteBatch?.Tag) &&
                loadedTextures.textures.ContainsKey("plane-grounded"))
            {
                coSpriteBatch.Draw(
                                    loadedTextures.textures["plane-grounded"],
                                    new Vector2(pixelVector.X + 18, pixelVector.Y + 13),
                                    null,
                                    Color.White,
                                    0.0f,
                                    Vector2.Zero,
                                    new Vector2(1.0f, 1.0f),
                                    SpriteEffects.None,
                                    LAYER_PLANE - 0.01f  // just above the plane
                                    );
            }
        }
        if (gcGame.IsShowDestinations)
        {
            Player player = identifySelf();
            MapHex mapHex = gcGame.Client.GameState.Map.Hexes[row, column];
            Unit unit = mapHex.getUnit();
            if (unit != null && player != null && unit.Color.Equals(player.FactionColor))
            {
                gcGame.DrawPathForUnit(unit);
            }
        }
    }


    // Visual only: draws the unit's strength (0-100) as a coloured arc around its round token.
    // Reads StrengthPoints; changes nothing.
    private const int HEALTH_RING_STEPS = 24;      // frames 0..24 in health-ring-sheet.png
    private const int HEALTH_RING_FRAME = 48;
    private static readonly Color HEALTH_GOOD = new Color(90, 210, 90);
    private static readonly Color HEALTH_HURT = new Color(240, 200, 40);
    private static readonly Color HEALTH_LOW = new Color(230, 60, 50);

    private void drawHealthRing(int row, int column, Vector2 tokenPosition)
    {
        if (!loadedTextures.textures.ContainsKey("health-ring"))
            return;
        Unit? unit = gcGame.Client.GameState.Map.Hexes[row, column].getUnit();
        if (unit == null || unit.StrengthPoints <= 0)
            return;
        float fraction = Math.Clamp(unit.StrengthPoints / 100f, 0f, 1f);
        int frame = (int)Math.Ceiling(fraction * HEALTH_RING_STEPS);
        Color color = fraction > 2f / 3f ? HEALTH_GOOD : (fraction > 1f / 3f ? HEALTH_HURT : HEALTH_LOW);
        coSpriteBatch.Draw(
                            loadedTextures.textures["health-ring"],
                            tokenPosition,
                            new Rectangle(frame * HEALTH_RING_FRAME, 0, HEALTH_RING_FRAME, HEALTH_RING_FRAME),
                            color,
                            0.0f,
                            Vector2.Zero,
                            new Vector2(1.0f, 1.0f),
                            SpriteEffects.None,
                            LAYER_UNIT - 0.01f  // just above the token, below planes
                            );
    }

    // Visual only: draws plane mission flights and their result labels over the map.
    public void drawPlaneMissionFx(PlaneMissionFx fx, CombatFx? combatFx = null)
    {
        if (fx == null || coSpriteBatch == null || coHexTileMap == null)
            return;
        Vector2 current = getCurrentPixelPosition();
        var panel = gcGame.MainGameScreen.MapPanel;
        Rectangle clip = new Rectangle(panel.Left + 2, panel.Top + 2,
                                       (int)panel.Width - 4, (int)panel.Height - 4);
        fx.Draw(coSpriteBatch,
                (row, column) =>
                {
                    Vector2 p = ConvertHexToPixels(new Vector2(column, row));
                    return new Vector2(p.X + 34 - current.X, p.Y + 33 - current.Y);
                },
                clip, loadedTextures.units, loadedTextures.textures);
        drawMapOverlays(clip);
        combatFx?.Draw(coSpriteBatch,
                (row, column) =>
                {
                    Vector2 p = ConvertHexToPixels(new Vector2(column, row));
                    return new Vector2(p.X + 34 - current.X, p.Y + 33 - current.Y);
                },
                clip, loadedTextures.textures);
    }

    // ------------------------------------------------------------------ visual only: overlays
    // The selected hex gets a pulsing outline in your team colour, the hex under the pointer a
    // faint one, and a banner announces a new turn or the start of execution.
    private string? bannerText;
    private DateTime bannerStart = DateTime.MinValue;
    private int lastSeenTurn = -1;
    private string? lastSeenPhase;
    private Texture2D? overlayPixel;
    private const double BANNER_SECONDS = 2.2;

    private void drawMapOverlays(Rectangle clip)
    {
        if (overlayPixel == null)
        {
            overlayPixel = new Texture2D(coSpriteBatch.GraphicsDevice, 1, 1);
            overlayPixel.SetData(new[] { Color.White });
        }
        Vector2 current = getCurrentPixelPosition();
        Player? me = identifySelf();
        Color team = teamColor(me?.FactionColor);
        Map? map = gcGame.Client?.GameState?.Map;
        if (map != null && loadedTextures.textures.ContainsKey("hex-outline-white"))
        {
            Texture2D outlineTexture = loadedTextures.textures["hex-outline-white"];
            // hover
            Vector2 hover = gcGame.mouseOverVector;
            Point mouse = gcGame.GameControl.currentMouseState.Position;
            if (clip.Contains(mouse) && hover.X >= 0 && hover.Y >= 0 && hover.X < map.X && hover.Y < map.Y)
            {
                Vector2 p = ConvertHexToPixels(new Vector2((int)hover.X, (int)hover.Y));
                Vector2 at = new Vector2(p.X - current.X, p.Y - current.Y);
                coSpriteBatch.Draw(outlineTexture, at, null, Color.White * 0.32f, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0.545f);
            }
            // selection
            MapHex? selected = gcGame.lastSelectedHex;
            if (selected != null && selected.X >= 0 && selected.Y >= 0 && selected.X < map.X && selected.Y < map.Y)
            {
                float pulse = 0.65f + 0.35f * (float)Math.Sin(DateTime.Now.TimeOfDay.TotalSeconds * 5.0);
                Vector2 p = ConvertHexToPixels(new Vector2(selected.X, selected.Y));
                Vector2 at = new Vector2(p.X - current.X, p.Y - current.Y);
                coSpriteBatch.Draw(outlineTexture, at, null, team * pulse, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0.54f);
            }
        }
        drawTurnBanner(clip);
    }

    private static Color teamColor(string? color)
    {
        switch (color)
        {
            case AMBER: return GlobalConquest.UI.Theme.Amber;
            case OCHER: return GlobalConquest.UI.Theme.Ocher;
            case MAGENTA: return GlobalConquest.UI.Theme.Magenta;
            case CYAN: return GlobalConquest.UI.Theme.Cyan;
            default: return Color.White;
        }
    }

    private void drawTurnBanner(Rectangle clip)
    {
        GameState? gameState = gcGame.Client?.GameState;
        if (gameState == null)
            return;
        int turn = gameState.CurrentTurn;
        string phase = gameState.CurrentPhase ?? "";
        if (phase != FACTION_STATUS_DISCONNECTED && (turn != lastSeenTurn || phase != lastSeenPhase))
        {
            bool first = lastSeenPhase == null;
            lastSeenTurn = turn;
            lastSeenPhase = phase;
            if (!first)
            {
                if (phase == GAME_PHASE_PLAN)
                    bannerText = "TURN " + (turn + 1) + "  ·  PLAN YOUR MOVES";
                else if (phase == "execution")
                    bannerText = "EXECUTING TURN " + (turn + 1);
                else
                    bannerText = null;
                bannerStart = DateTime.Now;
            }
        }
        if (bannerText == null || overlayPixel == null)
            return;
        double t = (DateTime.Now - bannerStart).TotalSeconds;
        if (t > BANNER_SECONDS)
        {
            bannerText = null;
            return;
        }
        var font = GlobalConquest.UI.Theme.Heading(34);
        if (font == null)
            return;
        float alpha = (float)Math.Clamp(Math.Min(t / 0.2, (BANNER_SECONDS - t) / 0.5), 0.0, 1.0);
        Vector2 size = font.MeasureString(bannerText);
        int bandHeight = (int)size.Y + 18;
        int bandTop = clip.Y + 40;
        Rectangle band = new Rectangle(clip.X, bandTop, clip.Width, bandHeight);
        bool executing = lastSeenPhase == "execution";
        Color accent = executing ? new Color(240, 120, 50) : GlobalConquest.UI.Theme.Accent;
        coSpriteBatch.Draw(overlayPixel, band, null, new Color(12, 14, 19) * (0.78f * alpha), 0f, Vector2.Zero, SpriteEffects.None, 0.031f);
        coSpriteBatch.Draw(overlayPixel, new Rectangle(band.X, band.Y, band.Width, 2), null, accent * alpha, 0f, Vector2.Zero, SpriteEffects.None, 0.030f);
        coSpriteBatch.Draw(overlayPixel, new Rectangle(band.X, band.Bottom - 2, band.Width, 2), null, accent * alpha, 0f, Vector2.Zero, SpriteEffects.None, 0.030f);
        Vector2 textPos = new Vector2(clip.X + (clip.Width - size.X) / 2f, bandTop + 9);
        font.DrawText(coSpriteBatch, bannerText, textPos, accent * alpha, 0f, Vector2.Zero, null, 0.029f);
    }

    private Player identifySelf()
    {
        return gcGame.identifySelf();
    }

    public void adjustZoom(float zoom)
    {
        Global.X_ZOOM_FACTOR = zoom;
        Global.Y_ZOOM_FACTOR = zoom;
    }


    public void Process_UpdateEvent(GameTime gameTime)
    {
        //Globals.Log("Process_UpdateEvent(): enter");
        // user-defined update logic here
        //if (GamePad.GetState(PlayerIndex.One).Buttons.Back == Microsoft.Xna.Framework.Input.ButtonState.Pressed || Keyboard.GetState().IsKeyDown(Microsoft.Xna.Framework.Input.Keys.Escape))
        //{
        //    game.Exit();
        //}

        mouseScroll(false);
    }


    private void mouseScroll(bool isEnabled)
    {
        // Scroll when the mouse position is outside the board --
        // This has been replaced by using arrow keys.
        if (isEnabled)
        {
            csScrollDirection = "";
            if (gcGame.GameControl.currentMouseState.X < 1)
            {
                scrollLeft();
            }
            if (gcGame.GameControl.currentMouseState.X > gcGame.MainGameScreen.MapPanel.Left + gcGame.MainGameScreen.MapPanel.Width)
            {
                scrollRight();
            }
            if (gcGame.GameControl.currentMouseState.Y < 1)
            {
                scrollUp();
            }
            if (gcGame.GameControl.currentMouseState.Y > ciScreenHeight)
            {
                scrollDown();
            }
        }
    }

    public void scrollRight()
    {
        csScrollDirection = "R";
        Rectangle worldBounds = getPixelWorldBounds();
        int mapPanelWidth = (int)gcGame.MainGameScreen.MapPanel.Width;
        if (ciColumnPosition + 3 < worldBounds.Right - mapPanelWidth + 72 + 72)
            scrollToPosition(ciRowPosition, ciColumnPosition + 3);
    }

    public void scrollLeft()
    {
        csScrollDirection = "L";
        scrollToPosition(ciRowPosition, ciColumnPosition - 3);
    }

    public void scrollDown()
    {
        csScrollDirection = "D";
        Rectangle worldBounds = getPixelWorldBounds();
        int mapPanelHeight = (int)gcGame.MainGameScreen.MapPanel.Height;
        if (ciRowPosition + 3 < worldBounds.Bottom - mapPanelHeight + 72)
            scrollToPosition(ciRowPosition + 3, ciColumnPosition);
    }

    public void scrollUp()
    {
        csScrollDirection = "U";
        scrollToPosition(ciRowPosition - 3, ciColumnPosition);
    }

    // ------------------------------------------------------------------ visual only: navigation
    // Largest scroll position, the same limits scrollRight() and scrollDown() use.
    private Vector2 maxScrollPosition()
    {
        Rectangle worldBounds = getPixelWorldBounds();
        int mapPanelWidth = (int)gcGame.MainGameScreen.MapPanel.Width;
        int mapPanelHeight = (int)gcGame.MainGameScreen.MapPanel.Height;
        return new Vector2(Math.Max(0, worldBounds.Right - mapPanelWidth + 144),
                           Math.Max(0, worldBounds.Bottom - mapPanelHeight + 72));
    }

    /// <summary>Scrolls the view by a number of pixels (mouse drag, wheel), kept inside the map.</summary>
    public void panBy(int dx, int dy)
    {
        if (coHexTileMap == null)
            return;
        Vector2 max = maxScrollPosition();
        int column = (int)MathHelper.Clamp(ciColumnPosition + dx, 0, max.X);
        int row = (int)MathHelper.Clamp(ciRowPosition + dy, 0, max.Y);
        if (column != ciColumnPosition || row != ciRowPosition)
            scrollToPosition(row, column);
    }

    /// <summary>Scrolls so the given hex sits in the middle of the map panel.</summary>
    public void centerOnHex(int row, int column)
    {
        if (coHexTileMap == null)
            return;
        Vector2 p = ConvertHexToPixels(new Vector2(column, row));
        int targetX = (int)(p.X + 36 - (float)gcGame.MainGameScreen.MapPanel.Width / 2);
        int targetY = (int)(p.Y + 36 - (float)gcGame.MainGameScreen.MapPanel.Height / 2);
        panBy(targetX - ciColumnPosition, targetY - ciRowPosition);
    }

    public void scrollToPosition(int row, int column)
    {
        int yIncrement = row - ciRowPosition;
        int xIncrement = column - ciColumnPosition;
        ciRowPosition = row;
        ciColumnPosition = column;

        coHexTileMap.cameraWrapper.coCameraVector2Location.X =
            MathHelper.Clamp(coHexTileMap.cameraWrapper.coCameraVector2Location.X + xIncrement,
                                0,
                                getPixelCenter().X * 2 + 72);

        coHexTileMap.cameraWrapper.coCameraVector2Location.Y =
            MathHelper.Clamp(coHexTileMap.cameraWrapper.coCameraVector2Location.Y + yIncrement,
                                0,
                            getPixelCenter().Y * 2 + 72);

        //Globals.Log("oldRow=" + oldRowPosition + ", oldCol=" + oldColPosition +
        //", newrow=" + row + ", newcol=" + column + ", yinc=" + yIncrement + ", xinc=" + xIncrement +
        //", hexCamY=" + coHexTileMap.cameraWrapper.coCameraVector2Location.Y + ", hexCamX=" + coHexTileMap.cameraWrapper.coCameraVector2Location.X);
    }


    public Vector2 getCurrentPixelPosition()
    {
        if (ciColumnPosition < 0)
            ciColumnPosition = 0;
        // TODO?
        if (ciRowPosition < 0)
            ciRowPosition = 0;
        return new Vector2(ciColumnPosition, ciRowPosition);
    }

    public Vector2 getPixelCenter()
    {
        if (coHexTileMap == null)
        {
            coHexTileMap = new HexTileMap(coSpriteBatch,
                                                            Global.MYRAUI_DEFAULT_SPRITE_FONT,
                                                            coGraphicsDeviceManager,
                                                            coTexture2DTile,
                                                            coTextureYellowBorder2DTile);
        }
        return coHexTileMap.getPixelCenter();
    }

    public Rectangle getPixelWorldBounds()
    {
        Vector2 v2 = getPixelCenter();
        Rectangle worldBounds = new Rectangle(0, 0, (int)v2.X * 2, (int)v2.Y * 2);
        return worldBounds;
    }


    // A row is like a snake, it goes up or down per column
    public Vector2 ConvertHexToPixels(Vector2 hexVector)
    {
        if (coHexTileMap == null)
            return new Vector2(-1, -1);
        Vector2 pixelVector = coHexTileMap.hexToPixel(hexVector);
        return new Vector2(pixelVector.X, pixelVector.Y);
    }
    public Vector2 ConvertHexCenterToVisiblePixel(Vector2 hexVector)
    {
        if (coHexTileMap == null)
            return new Vector2(-1, -1);
        Vector2 pixelVector = coHexTileMap.hexToPixel(hexVector);
        Vector2 currentPixelPosition = getCurrentPixelPosition();
        return new Vector2(pixelVector.X + 36 - currentPixelPosition.X, pixelVector.Y + 36 - currentPixelPosition.Y);
    }


    public Vector2 ConvertPixelsToHex(Vector2 pixelVector)
    {
        float pixelX = pixelVector.X;
        float pixelY = pixelVector.Y;
        Vector2 currentPixelPosition = getCurrentPixelPosition();
        //float hexX = (pixelX - Global.X_VIEW_OFFSET_PIXELS) / Global.MAP_TILE_OFFSET_X;
        //float hexX = (pixelX) / Global.MAP_TILE_OFFSET_X;
        float hexX = (pixelX + currentPixelPosition.X) / Global.MAP_TILE_OFFSET_X;
        if (hexX < 0)
            hexX = 0;
        //float hexY = (pixelY - Global.Y_VIEW_OFFSET_PIXELS) / Global.ACTUAL_TILE_HEIGHT_IN_PIXELS;
        float hexY = (pixelY + currentPixelPosition.Y) / Global.ACTUAL_TILE_HEIGHT_IN_PIXELS;
        if (hexY < 0)
            hexY = 0;
        //float hexY2 = (pixelY / Global.ACTUAL_TILE_HEIGHT_IN_PIXELS) - Global.MAP_TILE_OFFSET_Y;
        float hexY2 = (pixelY + currentPixelPosition.Y) / Global.MAP_TILE_OFFSET_Y;
        if (hexY2 < 0)
            hexY2 = 0;

        Vector2 hexVector = new Vector2((int)hexX, (int)hexY);
        Vector2 hexVector2 = new Vector2((int)hexX, (int)hexY2);
        Vector2 hexVector3 = new Vector2((int)hexX, (int)hexY - 1);
        Vector2 hexVector4 = new Vector2((int)hexX, (int)hexY + 1);
        Vector2 hexVector5 = new Vector2((int)hexX, (int)hexY2 - 1);
        Vector2 hexVector6 = new Vector2((int)hexX, (int)hexY2 + 1);
        Vector2 tmpPixelVector = ConvertHexToPixels(hexVector);
        Vector2 tmpPixelVector2 = ConvertHexToPixels(hexVector2);
        Vector2 tmpPixelVector3 = ConvertHexToPixels(hexVector3);
        Vector2 tmpPixelVector4 = ConvertHexToPixels(hexVector4);
        Vector2 tmpPixelVector5 = ConvertHexToPixels(hexVector5);
        Vector2 tmpPixelVector6 = ConvertHexToPixels(hexVector6);
        Vector2 returnVector;
        if (pixelVector.Y + currentPixelPosition.Y >= tmpPixelVector.Y &&
            pixelVector.Y + currentPixelPosition.Y <= tmpPixelVector.Y + Global.ACTUAL_TILE_HEIGHT_IN_PIXELS + Global.Y_VIEW_OFFSET_PIXELS)
            returnVector = hexVector;
        else if (pixelVector.Y + currentPixelPosition.Y >= tmpPixelVector2.Y &&
                 pixelVector.Y + currentPixelPosition.Y <= tmpPixelVector2.Y + Global.ACTUAL_TILE_HEIGHT_IN_PIXELS + Global.Y_VIEW_OFFSET_PIXELS)
            returnVector = hexVector2;
        else if (pixelVector.Y + currentPixelPosition.Y >= tmpPixelVector3.Y &&
                 pixelVector.Y + currentPixelPosition.Y <= tmpPixelVector3.Y + Global.ACTUAL_TILE_HEIGHT_IN_PIXELS + Global.Y_VIEW_OFFSET_PIXELS)
            returnVector = hexVector3;
        else if (pixelVector.Y + currentPixelPosition.Y >= tmpPixelVector4.Y &&
                 pixelVector.Y + currentPixelPosition.Y <= tmpPixelVector4.Y + Global.ACTUAL_TILE_HEIGHT_IN_PIXELS + Global.Y_VIEW_OFFSET_PIXELS)
            returnVector = hexVector4;
        else if (pixelVector.Y + currentPixelPosition.Y >= tmpPixelVector5.Y &&
                 pixelVector.Y + currentPixelPosition.Y <= tmpPixelVector5.Y + Global.ACTUAL_TILE_HEIGHT_IN_PIXELS + Global.Y_VIEW_OFFSET_PIXELS)
            returnVector = hexVector5;
        else if (pixelVector.Y + currentPixelPosition.Y >= tmpPixelVector6.Y &&
                 pixelVector.Y + currentPixelPosition.Y <= tmpPixelVector6.Y + Global.ACTUAL_TILE_HEIGHT_IN_PIXELS + Global.Y_VIEW_OFFSET_PIXELS)
            returnVector = hexVector6;
        else
        {
            returnVector = new Vector2(-1, -1);
        }
        if (returnVector.X < 0 || returnVector.Y < 0)
        {
            //Globals.Log("ConvertPixelsToHex(): pixelY=" + pixelY +
            //    ", currentY=" + currentPixelPosition.Y +
            //    ", hexX=" + hexX + ", hexY=" + hexY + ", hexY2=" + hexY2 +
            //    ", tmpPixelY=" + tmpPixelVector.Y +
            //    ", tmpPixelY2=" + tmpPixelVector2.Y);
        }
        return returnVector;
    }

    public void setYPixelOffset(int offset)
    {
        Global.Y_VIEW_OFFSET_PIXELS = offset;
    }


    public void Draw_TileMap(string psScrollDirection,
                                int piRowPosition,
                                int piColumnPosition)
    {
        int liCalculatedMapTileX = 0;
        int liCalculatedMapTileY = 0;

        HexMapEngine.Structures.HexTile loHexTile;
        HexMapEngine.Structures.HexTile[,] loMapHexTileArray = null;
        HexMapEngine.Classes.TextFileIO loTextFileIO = new HexMapEngine.Classes.TextFileIO();


        Vector2 loTileOffset = new Vector2(coHexTileMap.cameraWrapper.CAMERA_VECTOR2_LOCATION.X % HexMapEngine.Structures.Global.MAP_TILE_OFFSET_X,
                                            coHexTileMap.cameraWrapper.CAMERA_VECTOR2_LOCATION.Y % HexMapEngine.Structures.Global.MAP_TILE_OFFSET_Y);

        int liTileOffsetX = (int)coHexTileMap.cameraWrapper.CAMERA_VECTOR2_LOCATION.X;
        int liTileOffsetY = (int)coHexTileMap.cameraWrapper.CAMERA_VECTOR2_LOCATION.Y;
        Rectangle unitRectangle = new Rectangle(0, 0, 48, 48);
        Rectangle planeRectangle = new Rectangle(0, 0, 30, 30);

        MapHex[,] hexes = gcGame.Client.GameState.Map.Hexes;
        bool isObserver = gcGame.Client.IsObserverOnly;
        Rectangle sourceRectangle = new Rectangle(0, 0, HexMapEngine.Structures.Global.ACTUAL_TILE_WIDTH_IN_PIXELS, HexMapEngine.Structures.Global.ACTUAL_TILE_HEIGHT_IN_PIXELS);
        Player player = identifySelf();

        for (int liY = 0; liY < (HexMapEngine.Structures.Global.ACTUAL_MAP_HEIGHT_IN_TILES); liY++)
        {
            for (int liX = 0; liX < (HexMapEngine.Structures.Global.ACTUAL_MAP_WIDTH_IN_TILES); liX++)
            {
                loHexTile = (HexMapEngine.Structures.HexTile)HexMapEngine.Structures.Global.MAP_HEX_TILE_ARRAY[liY, liX];
                //Globals.Log("Draw_tileMap(): x=" + liX + ", y=" + liY +
                //            ", h=" + hexes.GetLength(0) +
                //            ", w=" + hexes.GetLength(1));

                if (liY >= hexes.GetLength(0) || liX >= hexes.GetLength(1))
                    continue;
                MapHex mapHex = hexes[liY, liX];

                if (loHexTile.TILE_COUNT > 0)
                {
                    Vector2 pixelVector = coHexTileMap.hexToPixel(new Vector2(liX, liY), liTileOffsetX, liTileOffsetY);
                    liCalculatedMapTileX = (int)pixelVector.X;
                    liCalculatedMapTileY = (int)pixelVector.Y;
                    int tmpCalculatedMapTileX = (int)((float)liCalculatedMapTileX * Global.X_ZOOM_FACTOR);
                    int tmpCalculatedMapTileY = (int)((float)liCalculatedMapTileY * Global.Y_ZOOM_FACTOR);

                    if ((Global.X_MAX_PIXELS < 0 || tmpCalculatedMapTileX < Global.X_MAX_PIXELS) &&
                        (Global.Y_MAX_PIXELS < 0 || tmpCalculatedMapTileY < Global.Y_MAX_PIXELS) &&
                         tmpCalculatedMapTileY >= Global.Y_VIEW_OFFSET_PIXELS - HexMapEngine.Structures.Global.ACTUAL_TILE_HEIGHT_IN_PIXELS)   // visual only: partly visible top row too (clipped)
                    {
                        loHexTile.PixelX = liCalculatedMapTileX;
                        loHexTile.PixelY = liCalculatedMapTileY;

                        if (mapHex != null && mapHex.IsHighlighted)
                        {
                            Vector2 destination = new Vector2(liCalculatedMapTileX, liCalculatedMapTileY);
                            if (loadedTextures.textures.ContainsKey("mapHexHighlight"))
                                coSpriteBatch.Draw(
                                    loadedTextures.textures["mapHexHighlight"],
                                    destination,
                                    sourceRectangle,
                                    Color.White,
                                    0.0f,
                                    Vector2.Zero,
                                    new Vector2(1.0f, 1.0f),
                                    SpriteEffects.None,
                                    LAYER_HEX_HIGHLIGHT
                                    );
                        }
                        Draw_HexTile(loHexTile,
                                        liCalculatedMapTileX,
                                        liCalculatedMapTileY,
                                        sourceRectangle, player);

                        DrawOwnershipOutline(mapHex, liCalculatedMapTileX, liCalculatedMapTileY, sourceRectangle, player);

                    }

                }

                DrawBurbAtMapHex(mapHex, player, sourceRectangle);
                DrawResourceAtMapHex(mapHex, player, planeRectangle);

                DrawUnitAtMapHex(mapHex, isObserver, player, unitRectangle, planeRectangle);
            }
        }

    }

    private void DrawOwnershipOutline(MapHex mapHex, int liCalculatedMapTileX, int liCalculatedMapTileY, Rectangle sourceRectangle, Player player)
    {
        if (mapHex == null || (mapHex.Burb == null && mapHex.Resource == null) || 
            (mapHex.Burb != null && mapHex.Burb.Type != null && 
            (BURB_SUBURB.Equals(mapHex.Burb.Type) || BURB_DOCK.Equals(mapHex.Burb.Type))))
            return;

        // Check if the MapHex itself is visible before showing faction color highlight
        bool isObserver = gcGame.Client.IsObserverOnly;
        bool visibility = false;
        Faction faction = null;
        if (player != null && mapHex != null)
        {
            visibility = gcGame.IsMapHexVisibleToColor(mapHex, player.FactionColor);
            faction = gcGame.Client.GameState.Factions.ColorToFaction[player.FactionColor];
        }
        bool teamMateVisibility = false;
        foreach (string otherFactionColor in FACTION_COLORS)
        {
            if (faction != null && 
                (gcGame.Client.GameState.Factions.GetCurrentTreaty(player.FactionColor, otherFactionColor).Equals(TREATY_TEAM_MATES) ||
                 gcGame.Client.GameState.Factions.GetCurrentTreaty(player.FactionColor, otherFactionColor).Equals(TREATY_ALLIANCE)))
            {
                teamMateVisibility = gcGame.IsMapHexVisibleToColor(mapHex, otherFactionColor);
                if (teamMateVisibility)
                    break;
            }
        }
        // Don't show faction color highlight if the MapHex itself is not visible
        if (!isObserver && !visibility && !teamMateVisibility)
            return;

        string? ownerColor = null;
        Burb? burbToCheck = null;

        // Check if burb is owned by a faction (show on village, town, city, capital, but not suburb or dock)
        if (mapHex.Burb != null)
        {
            // Check if this is a main burb (village, town, city, capital)
            if (BURB_VILLAGE.Equals(mapHex.Burb.Type) ||
                BURB_TOWN.Equals(mapHex.Burb.Type) ||
                BURB_CITY.Equals(mapHex.Burb.Type) ||
                BURB_CAPITAL.Equals(mapHex.Burb.Type))
            {
                burbToCheck = mapHex.Burb;
            }
            // Check if this is a suburb/dock with a parent burb that's a village/town/city/capital
            else if ((BURB_SUBURB.Equals(mapHex.Burb.Type) || BURB_DOCK.Equals(mapHex.Burb.Type)) &&
                     mapHex.Burb.ParentBurbName != null &&
                     gcGame.Client.GameState.Burbs.NameToBurb.ContainsKey(mapHex.Burb.ParentBurbName))
            {
                Burb parentBurb = gcGame.Client.GameState.Burbs.NameToBurb[mapHex.Burb.ParentBurbName];
                if (BURB_VILLAGE.Equals(parentBurb.Type) ||
                    BURB_TOWN.Equals(parentBurb.Type) ||
                    BURB_CITY.Equals(parentBurb.Type) ||
                    BURB_CAPITAL.Equals(parentBurb.Type))
                {
                    burbToCheck = parentBurb;
                }
            }
        }

        if (burbToCheck != null && 
            burbToCheck.OwnerColor != null && 
            !NATIVE_COLOR.Equals(burbToCheck.OwnerColor))
        {
            ownerColor = burbToCheck.OwnerColor;
        }
        // Check if resource is owned by a faction
        else if (mapHex.Resource != null && mapHex.Resource.OwnerColor != null && !NATIVE_COLOR.Equals(mapHex.Resource.OwnerColor))
        {
            ownerColor = mapHex.Resource.OwnerColor;
        }

        // Draw the appropriate colored outline
        if (ownerColor != null)
        {
            string outlineKey = ownerColor + "-outline";
            if (loadedTextures.textures.ContainsKey(outlineKey))
            {
                Vector2 destination = new Vector2(liCalculatedMapTileX, liCalculatedMapTileY);
                // Draw after burbs but before units
                coSpriteBatch.Draw(
                    loadedTextures.textures[outlineKey],
                    destination,
                    sourceRectangle,
                    Color.White,
                    0.0f,
                    Vector2.Zero,
                    new Vector2(1.0f, 1.0f),
                    SpriteEffects.None,
                    LAYER_HEX_HIGHLIGHT
                    );
            }
        }
    }

    private void DrawBurbAtMapHex(MapHex mapHex, Player player, Rectangle sourceRectangle)
    {
        if (mapHex == null)
            return;
        int liY = mapHex.Y;
        int liX = mapHex.X;
        Burb? burb = mapHex.Burb;
        if (burb != null && !BURB_SUBURB.Equals(burb.Type) && !BURB_DOCK.Equals(burb.Type))
        {
            string burbId = burb.Type;
            if (BURB_METROPLEX.Equals(burb.Type))
                burbId = burb.Color + "-" + burb.Type;
            drawBurbAtHex(liY, liX, burbId, burb, sourceRectangle, player);
        }
        if (burb != null && burb.DirectionFromParent != null)
        {
            drawBurbAtHex(liY, liX, "", burb, sourceRectangle, player);
        }
    }

    private void DrawResourceAtMapHex(MapHex mapHex, Player player, Rectangle sourceRectangle)
    {
        if (mapHex == null)
            return;
        Resource? resource = mapHex.Resource;
        if (resource == null)
            return;
        
        bool isObserver = gcGame.Client.IsObserverOnly;
        Faction faction = null;
        if (player != null && mapHex != null)
        {
            faction = gcGame.Client.GameState.Factions.ColorToFaction[player.FactionColor];
        }
        bool teamMateVisibility = false;
        foreach (string otherFactionColor in FACTION_COLORS)
        {
            if (faction != null && 
                (gcGame.Client.GameState.Factions.GetCurrentTreaty(player.FactionColor, otherFactionColor).Equals(TREATY_TEAM_MATES) ||
                    gcGame.Client.GameState.Factions.GetCurrentTreaty(player.FactionColor, otherFactionColor).Equals(TREATY_ALLIANCE)))
            {
                teamMateVisibility = gcGame.IsResourceVisibleToColor(mapHex, otherFactionColor);
                if (teamMateVisibility)
                    break;
            }
        }

        //Globals.Log("DrawResourceAtMapHex(): is resource visible?");
        if (!isObserver && ! teamMateVisibility && !(player != null && gcGame.IsResourceVisibleToColor(mapHex, player.FactionColor)))
            return;

        //Globals.Log("DrawResourceAtMapHex(): resource should be visible " + isObserver + " " + teamMateVisibility);
        Vector2 currentPixelPosition = this.getCurrentPixelPosition();
        Vector2 rowColVector = new Vector2(mapHex.X, mapHex.Y);
        Vector2 pixelVector = ConvertHexToPixels(rowColVector);
        if (pixelVector.X + Global.ACTUAL_TILE_WIDTH_IN_PIXELS < currentPixelPosition.X ||
            pixelVector.X > currentPixelPosition.X + gcGame.MainGameScreen.MapPanel.Width ||
            pixelVector.Y + Global.ACTUAL_TILE_HEIGHT_IN_PIXELS < currentPixelPosition.Y ||
            pixelVector.Y > currentPixelPosition.Y + gcGame.MainGameScreen.MapPanel.Height
           )
        {
            if (!TAG_MINI_MAP.Equals(Globals.spriteBatch?.Tag))
            {
                //Globals.Log("DrawResourceAtMapHex(): return1");
                return;
            }
        }

        pixelVector.X += 20 - currentPixelPosition.X;
        pixelVector.Y += 19 - currentPixelPosition.Y;

        if (!TAG_MINI_MAP.Equals(Globals.spriteBatch?.Tag) &&
            // Visual only: skip only what is wholly outside the panel; the scissor clip trims the rest.
            (pixelVector.X > gcGame.MainGameScreen.MapPanel.Left + gcGame.MainGameScreen.MapPanel.Width ||
            pixelVector.Y > gcGame.MainGameScreen.MapPanel.Top + gcGame.MainGameScreen.MapPanel.Height) ||
            pixelVector.Y < Global.Y_VIEW_OFFSET_PIXELS / 2 - Global.ACTUAL_TILE_HEIGHT_IN_PIXELS   // visual only: partly visible top row too (clipped)
            )
        {
            //Globals.Log("DrawResourceAtMapHex(): return2");
            return;
        }

        string resourceId = resource.Type;
        if (loadedTextures.textures.ContainsKey(resourceId))
        {
            //Globals.Log("DrawResourceAtMapHex(): drawing resource " + resourceId);
            coSpriteBatch.Draw(
                                loadedTextures.textures[resourceId],
                                pixelVector,
                                sourceRectangle,
                                Color.White,
                                0.0f,
                                Vector2.Zero,
                                new Vector2(1.0f, 1.0f),
                                SpriteEffects.None,
                                LAYER_RESOURCE  // higher number at bottom
                                );
            //DrawOwnershipOutline(mapHex, (int)currentPixelPosition.X, (int)currentPixelPosition.Y, sourceRectangle, player);
        }
    }

    private void DrawUnitAtMapHex(MapHex mapHex, bool isObserver, Player player, Rectangle unitRectangle, Rectangle planeRectangle)
    {
        if (mapHex == null)
            return;
        Unit unit = mapHex.getUnit();
        int liY = mapHex.Y;
        int liX = mapHex.X;
        if (unit != null && unit.StrengthPoints > 0)
        {
            string unitTypeId = unit.Color + "-" + unit.UnitType;
            // Visual only: the decoy's "D" token shows only to the faction that built it (and observers);
            // everyone else sees an ordinary command center. (The old test, player == null && ...,
            // could never be true, so opponents saw the decoy.)
            if (DECOY_COMMAND_CENTER.Equals(unit.UnitType) && !isObserver && (player == null || !unit.Color.Equals(player.FactionColor)))
            {
                unitTypeId = unit.Color + "-" + COMMAND_CENTER;
            }
            Faction faction = null;
            if (player != null && mapHex != null)
            {
                faction = gcGame.Client.GameState.Factions.ColorToFaction[player.FactionColor];
            }
            bool teamMateVisibility = false;
            foreach (string otherFactionColor in FACTION_COLORS)
            {
                if (faction != null && 
                    (gcGame.Client.GameState.Factions.GetCurrentTreaty(player.FactionColor, otherFactionColor).Equals(TREATY_TEAM_MATES) ||
                     gcGame.Client.GameState.Factions.GetCurrentTreaty(player.FactionColor, otherFactionColor).Equals(TREATY_ALLIANCE)))
                {
                    teamMateVisibility = gcGame.IsMapHexVisibleToColor(mapHex, otherFactionColor);
                    if (teamMateVisibility)
                        break;
                }
            }

            if (isObserver || (player != null && gcGame.IsUnitVisibleToColor(unit, player.FactionColor) || teamMateVisibility))
            {
                if (unit.ParentUnitId == null || !gcGame.IsShowAirplanes)
                {
                    drawUnitAtHex(liY, liX, unitTypeId, unitRectangle);
                }
                if (unit.Airplane != null && gcGame.IsShowAirplanes)
                {
                    //Globals.Log("DrawUnits(): plane found on unit");
                    drawUnitAtHex(liY, liX, unit.Color + "-plane", planeRectangle, unit.Airplane);
                }
            }
            //if (unit.IsAttacked)
            //    drawFlame(liY, liX);
        }
        Unit plane = mapHex.Airplane;
        if (plane != null && plane.StrengthPoints > 0)
        {
            string unitTypeId = plane.Color + "-" + plane.UnitType;
            // TODO: figure out plane visibility settings
            if (isObserver || (player != null && gcGame.IsMapHexVisibleToColor(mapHex, player.FactionColor) || 
                gcGame.IsUnitVisibleToColor(unit, player.FactionColor)))
            {
                if (plane != null && gcGame.IsShowAirplanes)
                {
                    //Globals.Log("DrawUnits(): plane found on hex");
                    drawUnitAtHex(liY, liX, unitTypeId, planeRectangle, plane);
                }
            }
        }        
    }

    private void Draw_HexTile(HexMapEngine.Structures.HexTile poHexTile,
                                int piCalculatedMapTileX,
                                int piCalculatedMapTileY,
                                Rectangle sourceRectangle, Player player)
    {
        if (coSpriteBatch == null)
            return;
        bool isObserver = gcGame.Client.IsObserverOnly;
        Texture2D loTexture2DTile = null;
        Map map = gcGame.Client.GameState.Map;
        if (terrain == null)
            return;

        MapHex mapHex = null;
        if (map != null && map.Hexes != null)
            mapHex = map.Hexes[poHexTile.ROW_ID, poHexTile.COLUMN_ID];
        if (poHexTile.texture2D != null)
        {
            loTexture2DTile = poHexTile.texture2D;
        }
        else
        {
            //loTexture2DTile = Get_TileTextureFromArrayListById(poHexTile.BASE_HEX_TEXTURE_ID);
            if (mapHex != null && mapHex.Terrain != null)
                loTexture2DTile = terrain[mapHex.Terrain].TEXTURE2D_IMAGE_TILE;
        }

        Vector2 destination = new Vector2(piCalculatedMapTileX, piCalculatedMapTileY);
        bool visibility = false;
        Faction faction = null;
        if (player != null && mapHex != null)
        {
            visibility = gcGame.IsMapHexVisibleToColor(mapHex, player.FactionColor);
            faction = gcGame.Client.GameState.Factions.ColorToFaction[player.FactionColor];
        }
        bool teamMateVisibility = false;
        foreach (string otherFactionColor in FACTION_COLORS)
        {
            if (faction != null && 
                (gcGame.Client.GameState.Factions.GetCurrentTreaty(player.FactionColor, otherFactionColor).Equals(TREATY_TEAM_MATES) ||
                 gcGame.Client.GameState.Factions.GetCurrentTreaty(player.FactionColor, otherFactionColor).Equals(TREATY_ALLIANCE)))
            {
                teamMateVisibility = gcGame.IsMapHexVisibleToColor(mapHex, otherFactionColor);
                if (teamMateVisibility)
                    break;
            }
        }
        if ((!isObserver && !visibility && !teamMateVisibility) || loTexture2DTile == null)
        {
            if (terrain.ContainsKey(TERRAIN_UNKNOWN))
                coSpriteBatch.Draw(
                                terrain[TERRAIN_UNKNOWN].TEXTURE2D_IMAGE_TILE,
                                destination,
                                sourceRectangle,
                                Color.White,
                                0.0f,
                                Vector2.Zero,
                                new Vector2(1.0f, 1.0f),
                                SpriteEffects.None,
                                LAYER_TERRAIN
                                );
            return;
        }

        coSpriteBatch.Draw(
                            loTexture2DTile,
                            destination,
                            sourceRectangle,
                            Color.White,
                            0.0f,
                            Vector2.Zero,
                            new Vector2(1.0f, 1.0f),
                            SpriteEffects.None,
                            LAYER_TERRAIN
                            );



        // update hex tile in array pixel positions on map board
        if (coHexTileMap != null)
            coHexTileMap.Update_HexTileArrayPixelPositions(poHexTile, piCalculatedMapTileX, piCalculatedMapTileY);
    }

    private void drawBurbAtHex(int row, int column, string burbId, Burb burb, Rectangle? sourceRectangle, Player player)
    {
        bool isObserver = gcGame.Client.IsObserverOnly;
        Vector2 currentPixelPosition = this.getCurrentPixelPosition();
        Vector2 rowColVector = new Vector2(column, row);
        Vector2 pixelVector = ConvertHexToPixels(rowColVector);
        if (pixelVector.X + Global.ACTUAL_TILE_WIDTH_IN_PIXELS < currentPixelPosition.X ||
            pixelVector.X > currentPixelPosition.X + gcGame.MainGameScreen.MapPanel.Width ||
            pixelVector.Y + Global.ACTUAL_TILE_HEIGHT_IN_PIXELS < currentPixelPosition.Y ||
            pixelVector.Y > currentPixelPosition.Y + gcGame.MainGameScreen.MapPanel.Height
           )
        {
            if (!TAG_MINI_MAP.Equals(Globals.spriteBatch?.Tag))
                return;
        }

        if (!TAG_MINI_MAP.Equals(Globals.spriteBatch?.Tag))
        {
            pixelVector.X += 0 - currentPixelPosition.X;
            pixelVector.Y += 0 - currentPixelPosition.Y;
        }
        else
        {
            pixelVector.X += 0;
            pixelVector.Y += 0;
        }
        if (!TAG_MINI_MAP.Equals(Globals.spriteBatch?.Tag) &&
            // Visual only: skip only what is wholly outside the panel; the scissor clip trims the rest.
            (pixelVector.X > gcGame.MainGameScreen.MapPanel.Left + gcGame.MainGameScreen.MapPanel.Width ||
            pixelVector.Y > gcGame.MainGameScreen.MapPanel.Top + gcGame.MainGameScreen.MapPanel.Height) ||
            pixelVector.Y < Global.Y_VIEW_OFFSET_PIXELS / 2 - Global.ACTUAL_TILE_HEIGHT_IN_PIXELS   // visual only: partly visible top row too (clipped)
            )
        {
            return;
        }

        Map map = gcGame.Client.GameState.Map;
        MapHex mapHex = map.Hexes[row, column];
        bool visibility = false;
        Faction faction = null;
        if (player != null)
        {
            visibility = mapHex.IsVisibleToColor(player.FactionColor);
            faction = gcGame.Client.GameState.Factions.ColorToFaction[player.FactionColor];
        }
        bool teamMateVisibility = false;
        foreach (string otherFactionColor in FACTION_COLORS)
        {
            if (faction != null && 
                (gcGame.Client.GameState.Factions.GetCurrentTreaty(player.FactionColor, otherFactionColor).Equals(TREATY_TEAM_MATES) ||
                 gcGame.Client.GameState.Factions.GetCurrentTreaty(player.FactionColor, otherFactionColor).Equals(TREATY_ALLIANCE)))
            {
                teamMateVisibility = gcGame.IsMapHexVisibleToColor(mapHex, otherFactionColor);
                if (teamMateVisibility)
                    break;
            }
        }
        if (!isObserver && !visibility && !teamMateVisibility)
        {
            if (terrain.ContainsKey(TERRAIN_UNKNOWN))
                coSpriteBatch.Draw(
                                terrain[TERRAIN_UNKNOWN].TEXTURE2D_IMAGE_TILE,
                                pixelVector,
                                null,
                                Color.White,
                                0.0f,
                                Vector2.Zero,
                                new Vector2(1.0f, 1.0f),
                                SpriteEffects.None,
                                LAYER_BURB
                                );
            return;
        }
        if (burb != null && burb.DirectionFromParent != null && loadedTextures.textures.ContainsKey(burb.DirectionFromParent) &&
            gcGame.Client.GameState.Burbs.NameToBurb.ContainsKey(burb.ParentBurbName))
        {
            //DrawOwnershipOutline(mapHex, (int)currentPixelPosition.X, (int)currentPixelPosition.Y, (Rectangle)sourceRectangle, player);
            Burb parentBurb = gcGame.Client.GameState.Burbs.NameToBurb[burb.ParentBurbName];
            string texture = burb.DirectionFromParent;
            if (BURB_METROPLEX.Equals(parentBurb.Type))
                texture = burb.DirectionFromParent + "-tab-" + parentBurb.Color;
            if (BURB_CAPITAL.Equals(parentBurb.Type))
                texture = burb.DirectionFromParent + "-tab-capital";
            // Visual only: a dock gets the same tab with a pier drawn on it.
            if (BURB_DOCK.Equals(burb.Type))
            {
                string dockTexture = texture.Contains("-tab-") ? texture.Replace("-tab-", "-dock-") : texture + "-dock-white";
                if (loadedTextures.textures.ContainsKey(dockTexture))
                    texture = dockTexture;
            }
            if (loadedTextures.textures.ContainsKey(texture))
                coSpriteBatch.Draw(
                            loadedTextures.textures[texture],
                            pixelVector,
                            sourceRectangle,
                            Color.White,
                            0.0f,
                            Vector2.Zero,
                            new Vector2(1.0f, 1.0f),
                            SpriteEffects.None,
                            LAYER_BURB
                            );
            return;
        }
        if (!loadedTextures.burbs.ContainsKey(burbId))
            return;
        if (loadedTextures.burbs.ContainsKey(burbId))
            coSpriteBatch.Draw(
                            loadedTextures.burbs[burbId],
                            pixelVector,
                            sourceRectangle,
                            Color.White,
                            0.0f,
                            Vector2.Zero,
                            new Vector2(1.0f, 1.0f),
                            SpriteEffects.None,
                            LAYER_BURB
                            );

    }

}
