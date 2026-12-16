using GlobalConquest;
using static GameConstants;
using static UnitConstants;
using GlobalConquest.Units;
using GlobalConquest.Actions;
using static GlobalConquest.Burbs;
using Myra.Graphics2D.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Myra;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.TextureAtlases;
using Myra.Graphics2D.UI;
using Microsoft.Xna.Framework.Input;
using Panel = Myra.Graphics2D.UI.Panel;
using Color = Microsoft.Xna.Framework.Color;
using Rectangle = Microsoft.Xna.Framework.Rectangle;
using Image = Myra.Graphics2D.UI.Image;
using Label = Myra.Graphics2D.UI.Label;




namespace GlobalConquest.UI;

public class DetailsPanelView
{
    public Panel DetailsPanel { get; set; }
    GlobalConquestGame gcGame;
    int xPos;
    int yPos;
    int Y;



    public DetailsPanelView(GlobalConquestGame gcGame, Panel detailsPanel)
    {
        this.gcGame = gcGame;
        DetailsPanel = detailsPanel;
        xPos = DetailsPanel.Left + 1;
        yPos = DetailsPanel.Top + 1;
        Y = yPos;
    }

    // Visual only: readable names for the unit type ids.
    internal static string unitTypeDisplayName(string unitType)
    {
        switch (unitType)
        {
            case INFANTRY: return "Infantry";
            case DUG_IN_INFANTRY: return "Dug-in Infantry";
            case TRANSPORT_INFANTRY: return "Transport (Infantry)";
            case ARMOR: return "Armor";
            case TRANSPORT_ARMOR: return "Transport (Armor)";
            case SPY: return "Spy";
            case COMMAND_CENTER: return "Command Center";
            case DECOY_COMMAND_CENTER: return "Decoy Command Center";
            case BATTLESHIP: return "Battleship";
            case AIRCRAFT_CARRIER: return "Aircraft Carrier";
            case SUBMARINE: return "Submarine";
            case AIRPLANE: return "Plane";
            case TRANSPORT: return "Transport";
            default: return unitType ?? "Unit";
        }
    }

    // ------------------------------------------------------------------ visual helpers
    // Visual only: the panel's look. Every check of what the player may see is unchanged below.

    private static Color factionColor(string? color)
    {
        switch (color)
        {
            case AMBER: return Theme.Amber;
            case OCHER: return Theme.Ocher;
            case MAGENTA: return Theme.Magenta;
            case CYAN: return Theme.Cyan;
            default: return new Color(170, 170, 170);
        }
    }

    private static string title(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return "";
        return char.ToUpperInvariant(text[0]) + text.Substring(1);
    }

    private static Label label(string text, Color color, int size, bool semi = false)
    {
        Label l = new Label();
        l.Text = text;
        l.TextColor = color;
        var font = semi ? Theme.BodySemi(size) : Theme.Body(size);
        if (font != null) l.Font = font;
        return l;
    }

    private static Label section(string text)
    {
        Label l = new Label();
        l.Text = text;
        l.TextColor = Theme.Muted;
        if (Theme.HeadingSemi(13) != null) l.Font = Theme.HeadingSemi(13);
        l.Margin = new Thickness(0, 6, 0, 1);
        return l;
    }

    // "Owner" line: a small square in the team colour, then the name.
    private static HorizontalStackPanel ownerLine(string prefix, string? color)
    {
        HorizontalStackPanel row = new HorizontalStackPanel();
        row.Spacing = 5;
        Panel swatch = new Panel();
        swatch.Width = 9;
        swatch.Height = 9;
        swatch.Background = new SolidBrush(factionColor(color));
        swatch.VerticalAlignment = VerticalAlignment.Center;
        row.Widgets.Add(swatch);
        row.Widgets.Add(label(prefix + title(color), Theme.TextSoft, 13));
        return row;
    }

    // Strength 0-100 as a bar, green / yellow / red like the ring round the tokens.
    private static Grid strengthBar(int strength)
    {
        float fraction = Math.Clamp(strength / 100f, 0f, 1f);
        Color fill = fraction > 2f / 3f ? new Color(90, 210, 90) : (fraction > 1f / 3f ? new Color(240, 200, 40) : new Color(230, 60, 50));
        Grid row = new Grid();
        row.ColumnSpacing = 8;
        row.ColumnsProportions.Add(new Proportion(ProportionType.Fill));
        row.ColumnsProportions.Add(new Proportion(ProportionType.Auto));
        Grid bar = new Grid();
        bar.Height = 8;
        bar.VerticalAlignment = VerticalAlignment.Center;
        bar.Background = new SolidBrush(new Color(52, 58, 70));
        bar.ColumnsProportions.Add(new Proportion(ProportionType.Part, Math.Max(fraction, 0.001f)));
        bar.ColumnsProportions.Add(new Proportion(ProportionType.Part, Math.Max(1f - fraction, 0.001f)));
        Panel filled = new Panel();
        filled.Background = new SolidBrush(fill);
        Grid.SetColumn(filled, 0);
        bar.Widgets.Add(filled);
        Grid.SetColumn(bar, 0);
        row.Widgets.Add(bar);
        Label value = label("" + strength, Theme.Text, 13, true);
        Grid.SetColumn(value, 1);
        row.Widgets.Add(value);
        return row;
    }

    private static Label chip(string text, Color color)
    {
        Label l = label(text, color, 12, true);
        l.Padding = new Thickness(5, 0, 5, 0);
        l.Background = new SolidBrush(color * 0.18f);
        l.Border = new SolidBrush(color * 0.7f);
        l.BorderThickness = new Thickness(1);
        return l;
    }

    public void drawDetailsPanel()
    {       
        MouseState currentMouseState = gcGame.GameControl.currentMouseState;
        GameState gameState = gcGame.Client.GameState;
        MapHex lastSelectedHex = gcGame.lastSelectedHex;
        Unit lastSelectedUnit = lastSelectedHex == null ? null : lastSelectedHex.getUnit();
        Burb lastSelectedBurb = lastSelectedHex == null ? null : lastSelectedHex.Burb;
        Unit lastSelectedPlane = lastSelectedHex == null ? null : 
          lastSelectedHex.Airplane != null ? lastSelectedHex.Airplane : 
          lastSelectedUnit == null ? null : lastSelectedUnit.Airplane; 
        string currentPhase = FACTION_STATUS_DISCONNECTED.Equals(gameState.CurrentPhase) ? GAME_PHASE_PLAN : gameState.CurrentPhase;

        VerticalStackPanel stackPanel = new VerticalStackPanel();
        stackPanel.Spacing = 2;

        // Header: turn on the left, phase and round on the right.
        Grid header = new Grid();
        header.ColumnsProportions.Add(new Proportion(ProportionType.Fill));
        header.ColumnsProportions.Add(new Proportion(ProportionType.Auto));
        string turnText = "TURN " + (gameState.CurrentTurn + 1);
        if (gameState.GameSettings.NumberOfTurnsForGame > 0)
            turnText += " / " + gameState.GameSettings.NumberOfTurnsForGame;
        Label turnLabel = new Label();
        turnLabel.Text = turnText;
        turnLabel.TextColor = Theme.Accent;
        if (Theme.Heading(18) != null) turnLabel.Font = Theme.Heading(18);
        Grid.SetColumn(turnLabel, 0);
        header.Widgets.Add(turnLabel);
        Label phaseRoundLabel = new Label();
        phaseRoundLabel.Text = ("" + currentPhase).ToUpperInvariant() + "  ·  ROUND " + (gameState.CurrentRound + 1);
        phaseRoundLabel.TextColor = Theme.TextSoft;
        if (Theme.HeadingSemi(14) != null) phaseRoundLabel.Font = Theme.HeadingSemi(14);
        phaseRoundLabel.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(phaseRoundLabel, 1);
        header.Widgets.Add(phaseRoundLabel);
        stackPanel.Widgets.Add(header);
        if (gameState.SecondsRemainingUntilExecution > 0 && gcGame.MainGameScreen.IsCountdownRunning)   // only a live countdown
            stackPanel.Widgets.Add(label("Countdown: " + gameState.SecondsRemainingUntilExecution + "s", Theme.Muted, 12));

        // Picture card: the hex as drawn on the map, with the place details beside it.
        Grid placeCard = new Grid();
        placeCard.ColumnSpacing = 8;
        placeCard.Padding = new Thickness(4);
        placeCard.Margin = new Thickness(0, 4, 0, 0);
        placeCard.Background = new SolidBrush(Theme.Card);
        placeCard.ColumnsProportions.Add(new Proportion(ProportionType.Pixels, 72));
        placeCard.ColumnsProportions.Add(new Proportion(ProportionType.Fill));
        Panel imagePanel = new Panel();
        imagePanel.Width = 72;
        imagePanel.Height = 72;
        Grid.SetColumn(imagePanel, 0);
        placeCard.Widgets.Add(imagePanel);
        VerticalStackPanel placeText = new VerticalStackPanel();
        placeText.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(placeText, 1);
        placeCard.Widgets.Add(placeText);
        bool placeShown = false;

        Player player = gcGame.identifySelf();
        string color = NATIVE_COLOR;
        if (player != null)
            color = player.FactionColor;
        Faction faction = gameState.Factions.ColorToFaction[color];

        bool teamMateVisibility = false;
        foreach (string otherFactionColor in FACTION_COLORS)
        {
            if (faction != null && player != null &&
                (TREATY_TEAM_MATES.Equals(gameState.Factions.GetCurrentTreaty(player.FactionColor, otherFactionColor)) ||
                 TREATY_ALLIANCE.Equals(gameState.Factions.GetCurrentTreaty(player.FactionColor, otherFactionColor))))
            {
                teamMateVisibility = gcGame.IsMapHexVisibleToColor(lastSelectedHex, otherFactionColor);
                if (teamMateVisibility)
                    break;
            }
        }

        if (lastSelectedHex != null && 
            (lastSelectedHex.Visibility.ContainsKey(color) && 
             lastSelectedHex.Visibility[color] || gcGame.Client.IsObserverOnly || teamMateVisibility))
        {
            Grid terrainResourceGrid = new Grid();
            terrainResourceGrid.ColumnsProportions.Add(new Proportion(ProportionType.Auto));
            terrainResourceGrid.RowsProportions.Add(new Proportion(ProportionType.Auto));
            
            Image terrainImage = new Image();
            Texture2D texture = gcGame.GetTextures()[lastSelectedHex.Terrain];
            var textureRegion = new TextureRegion(texture);
            terrainImage.Renderable = textureRegion;
            Grid.SetRow(terrainImage, 0);
            Grid.SetColumn(terrainImage, 0);
            terrainResourceGrid.Widgets.Add(terrainImage);

            Resource lastSelectedResource = lastSelectedHex.Resource;
            if (lastSelectedResource != null && 
                (gcGame.IsResourceVisibleToColor(lastSelectedHex, color) || gcGame.Client.IsObserverOnly))
            {
                string resourceTextureKey = lastSelectedResource.Type;
                if (gcGame.GetTextures().ContainsKey(resourceTextureKey))
                {
                    Image resourceImage = new Image();
                    Texture2D resourceTexture = gcGame.GetTextures()[resourceTextureKey];
                    var resourceTextureRegion = new TextureRegion(resourceTexture);
                    resourceImage.Renderable = resourceTextureRegion;
                    resourceImage.HorizontalAlignment = Myra.Graphics2D.UI.HorizontalAlignment.Center;
                    resourceImage.VerticalAlignment = Myra.Graphics2D.UI.VerticalAlignment.Center;
                    Grid.SetRow(resourceImage, 0);
                    Grid.SetColumn(resourceImage, 0);
                    terrainResourceGrid.Widgets.Add(resourceImage);
                }
            }
            
            imagePanel.Widgets.Add(terrainResourceGrid);

            placeText.Widgets.Add(label(title(lastSelectedHex?.Terrain), Theme.Text, 15, true));
            placeText.Widgets.Add(label("Hex " + lastSelectedHex?.X + ", " + lastSelectedHex?.Y, Theme.Muted, 12));
            placeShown = true;

            // Show resource owner
            if (lastSelectedResource != null &&
                (gcGame.IsResourceVisibleToColor(lastSelectedHex, color) || gcGame.Client.IsObserverOnly) &&
                lastSelectedResource.OwnerColor != null)
            {
                string parentBurb = "";
                //Globals.Log("drawDetailsPanel(): parentBurb=" + lastSelectedResource.ParentBurbXy);
                if (lastSelectedResource.ParentBurbXy != null && gameState.Burbs.HexXyToBurb.ContainsKey(lastSelectedResource.ParentBurbXy))
                {
                    parentBurb = gameState.Burbs.HexXyToBurb[lastSelectedResource.ParentBurbXy].Name + " ";
                }
                string owner = lastSelectedResource.OwnerColor;
                placeText.Widgets.Add(label(parentBurb == "" ? "Resource" : "Resource of " + parentBurb.Trim(), Theme.TextSoft, 12));
                placeText.Widgets.Add(ownerLine("", owner));
            }
        }
        if (lastSelectedBurb != null && 
            (lastSelectedHex.Visibility.ContainsKey(color) && lastSelectedHex.Visibility[color] || gcGame.Client.IsObserverOnly))
        {
            string burbName = lastSelectedBurb.Name;
            if (burbName == null)
                burbName = lastSelectedBurb.ParentBurbName;
            if (!BURB_DOCK.Equals(lastSelectedBurb.Type) && !BURB_SUBURB.Equals(lastSelectedBurb.Type))
            {
                string textureKey = lastSelectedBurb.Type;
                if (BURB_METROPLEX.Equals(lastSelectedBurb.Type))
                    textureKey = lastSelectedBurb.Color + "-metro";
                else if (BURB_CAPITAL.Equals(lastSelectedBurb.Type))
                    textureKey = BURB_CAPITAL;
                Image image = new Image();
                Texture2D texture = gcGame.GetTextures()[textureKey];
                var textureRegion = new TextureRegion(texture);
                image.Renderable = textureRegion;
                imagePanel.Widgets.Add(image);
            }
            placeText.Widgets.Add(label(burbName == null ? title(lastSelectedBurb.Type) : title(lastSelectedBurb.Type) + " " + burbName,
                                        Theme.Text, 14, true));
            if (burbName != null)
                placeText.Widgets.Add(ownerLine("", lastSelectedBurb.OwnerColor));
            placeShown = true;
        }
        if (placeShown)
            stackPanel.Widgets.Add(placeCard);


        teamMateVisibility = false;
        foreach (string otherFactionColor in FACTION_COLORS)
        {
            if (faction != null && player != null &&
                (TREATY_TEAM_MATES.Equals(gameState.Factions.GetCurrentTreaty(player.FactionColor, otherFactionColor)) ||
                 TREATY_ALLIANCE.Equals(gameState.Factions.GetCurrentTreaty(player.FactionColor, otherFactionColor))))
            {
                teamMateVisibility = gcGame.IsUnitVisibleToColor(lastSelectedUnit, otherFactionColor);
                if (teamMateVisibility)
                    break;
            }
        }

        if (lastSelectedUnit != null && lastSelectedUnit.StrengthPoints > 0 &&
            (lastSelectedUnit.Visibility.ContainsKey(color) && lastSelectedUnit.Visibility[color] || 
             gcGame.Client.IsObserverOnly || teamMateVisibility))
        {
            string textureKey = lastSelectedUnit.Color + "-" + lastSelectedUnit.UnitType;
            // Visual only: an opponent's decoy looks like a real command center here too.
            if (DECOY_COMMAND_CENTER.Equals(lastSelectedUnit.UnitType) && !gcGame.Client.IsObserverOnly &&
                (player == null || !lastSelectedUnit.Color.Equals(player.FactionColor)))
                textureKey = lastSelectedUnit.Color + "-" + COMMAND_CENTER;
            Image image = new Image();
            Texture2D texture = gcGame.GetTextures()[textureKey];
            var textureRegion = new TextureRegion(texture);
            image.Renderable = textureRegion;
            image.HorizontalAlignment = Myra.Graphics2D.UI.HorizontalAlignment.Center;
            image.VerticalAlignment = Myra.Graphics2D.UI.VerticalAlignment.Center;
            imagePanel.Widgets.Add(image);
            if (!placeShown)
            {
                stackPanel.Widgets.Add(placeCard);
                placeShown = true;
            }

            // Unit: type name, owner, strength bar, status tags, moves.
            string shownType = lastSelectedUnit.UnitType;
            if (DECOY_COMMAND_CENTER.Equals(shownType) && textureKey.EndsWith("-" + COMMAND_CENTER))
                shownType = COMMAND_CENTER;
            stackPanel.Widgets.Add(section("UNIT"));
            Label unitTypeLabel = new Label();
            unitTypeLabel.Text = unitTypeDisplayName(shownType);
            unitTypeLabel.TextColor = Theme.Text;
            if (Theme.HeadingSemi(20) != null) unitTypeLabel.Font = Theme.HeadingSemi(20);
            stackPanel.Widgets.Add(unitTypeLabel);
            stackPanel.Widgets.Add(ownerLine("", lastSelectedUnit.Color));
            stackPanel.Widgets.Add(label("Strength", Theme.Muted, 12));
            stackPanel.Widgets.Add(strengthBar(lastSelectedUnit.StrengthPoints));

            HorizontalStackPanel chips = new HorizontalStackPanel();
            chips.Spacing = 4;
            chips.Margin = new Thickness(0, 3, 0, 0);
            Color chipColor = new Color(110, 170, 240);
            if (lastSelectedUnit.IsLoading)
                chips.Widgets.Add(chip("LOADING", chipColor));
            if (lastSelectedUnit.IsUnloading)
                chips.Widgets.Add(chip("UNLOADING", chipColor));
            if (lastSelectedUnit.IsBlitzing)
                chips.Widgets.Add(chip("BLITZING", chipColor));
            if (lastSelectedUnit.IsSneaking)
                chips.Widgets.Add(chip("SNEAKING", chipColor));
            if (lastSelectedUnit.Patrol.Count > 0)
                chips.Widgets.Add(chip("PATROLLING", chipColor));
            if (chips.Widgets.Count > 0)
                stackPanel.Widgets.Add(chips);
            if (lastSelectedUnit.ActionQueue.Count > 0)
            {
                string movesText = lastSelectedUnit.ActionQueue.Count == 1 ? 
                  "Moving to " + lastSelectedUnit.ActionQueue[0].TargetX + ", " + lastSelectedUnit.ActionQueue[0].TargetY :
                  "Moving " + lastSelectedUnit.ActionQueue[0].TargetX + ", " + lastSelectedUnit.ActionQueue[0].TargetY + " … " + 
                  lastSelectedUnit.ActionQueue[lastSelectedUnit.ActionQueue.Count-1].TargetX + ", " + lastSelectedUnit.ActionQueue[lastSelectedUnit.ActionQueue.Count-1].TargetY;
                movesText += "  (" + lastSelectedUnit.MoveSteps + " MP)";
                stackPanel.Widgets.Add(label(movesText, Theme.TextSoft, 13));
            }
        }

        if (lastSelectedPlane != null && lastSelectedPlane.StrengthPoints > 0 &&
            (lastSelectedPlane.Visibility.ContainsKey(color) && lastSelectedPlane.Visibility[color] || 
             gcGame.Client.IsObserverOnly || teamMateVisibility))
        {
            bool available = lastSelectedPlane.TurnsUnavailable == 0;
            string planeText = available ? "Available" : "Grounded " + lastSelectedPlane.TurnsUnavailable + " turns";
            string textureKey = lastSelectedPlane.Color + "-plane";
            Image image = new Image();
            Texture2D texture = gcGame.GetTextures()[textureKey];
            var textureRegion = new TextureRegion(texture);
            image.Renderable = textureRegion;
            image.HorizontalAlignment = Myra.Graphics2D.UI.HorizontalAlignment.Right;
            image.VerticalAlignment = Myra.Graphics2D.UI.VerticalAlignment.Top;
            imagePanel.Widgets.Add(image);
            if (!placeShown)
            {
                stackPanel.Widgets.Add(placeCard);
                placeShown = true;
            }

            stackPanel.Widgets.Add(section("PLANE"));
            HorizontalStackPanel planeRow = new HorizontalStackPanel();
            planeRow.Spacing = 6;
            planeRow.Widgets.Add(ownerLine("", lastSelectedPlane.Color));
            planeRow.Widgets.Add(chip(planeText.ToUpperInvariant(), available ? new Color(80, 220, 110) : new Color(240, 170, 40)));
            stackPanel.Widgets.Add(planeRow);
        }

        // Pointer position, small, for reference.
        Label mouseLabel = label("Mouse " + 
                          currentMouseState.X.ToString().Trim() + "," + 
                          currentMouseState.Y.ToString().Trim() + 
                          "  ·  hex " + gcGame.mouseOverVector.X + "," + gcGame.mouseOverVector.Y, new Color(100, 110, 125), 11);
        mouseLabel.Margin = new Thickness(0, 8, 0, 0);
        stackPanel.Widgets.Add(mouseLabel);

        DetailsPanel.Widgets.Clear();
        DetailsPanel.Widgets.Add(stackPanel);

    }

}
