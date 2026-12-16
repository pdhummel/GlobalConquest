using static UnitConstants;
using static GameConstants;
using static GlobalConquest.Map;
using static GlobalConquest.Burbs;
using static GlobalConquest.Resource;
using GlobalConquest.Actions;
using GlobalConquest.Units;
using Myra.Graphics2D;
using Myra.Graphics2D.UI;
using Button = Myra.Graphics2D.UI.Button;
using Label = Myra.Graphics2D.UI.Label;
using SolidBrush = Myra.Graphics2D.Brushes.SolidBrush;
using Color = Microsoft.Xna.Framework.Color;
namespace GlobalConquest.UI;

public class BurbUnitWindow
{
    public BurbUnitWindow()
    {

    }

    public void showPurchaseUnit(MainGameScreen mainGameScreen, MapHex mapHex, Burb burb)
    {
        showPurchaseUnit(mainGameScreen, mapHex, burb, null);
    }

    public void showPurchaseUnit(MainGameScreen mainGameScreen, MapHex mapHex, Burb burb, string directionToHighlight)
    {
        Globals.Log("showPurchaseUnit(): enter");
        GameState gameState = mainGameScreen.gcGame.Client.GameState;
        Map map = gameState.Map;
        Player player = mainGameScreen.gcGame.identifySelf();
        Faction faction = gameState.Factions.ColorToFaction[player.FactionColor];

        List<string> dockDirections = new List<string>();
        List<string> landDirections = new List<string>();
        List<string> airDirections = new List<string>();
        List<string> openSpaceDirections = new List<string>();
        if (mapHex.getUnit() == null)
        {
            openSpaceDirections.Add(DIRECTION_CENTER);
            landDirections.Add(DIRECTION_CENTER);
        }
        if (mapHex.Airplane == null)
        {
            airDirections.Add(DIRECTION_CENTER);
        }

        List<string> directions = [];
        if (BURB_CITY.Equals(burb.Type) || BURB_CAPITAL.Equals(burb.Type) || BURB_METROPLEX.Equals(burb.Type))
            directions = [DIRECTION_NORTH, DIRECTION_NORTH_EAST, DIRECTION_SOUTH_EAST, DIRECTION_SOUTH, DIRECTION_SOUTH_WEST, DIRECTION_NORTH_WEST];
        else if (BURB_TOWN.Equals(burb.Type))
            directions = [DIRECTION_NORTH, DIRECTION_SOUTH];
        if (BURB_TOWN.Equals(burb.Type) || BURB_CITY.Equals(burb.Type) || BURB_CAPITAL.Equals(burb.Type) || BURB_METROPLEX.Equals(burb.Type))
        {
            Dictionary<string, MapHex> neighbors = map.getSurroundingHexes(mapHex);
            foreach (string direction in directions)
            {
                if (neighbors.ContainsKey(direction))
                {
                    MapHex neighbor = neighbors[direction];
                    if (neighbor.getUnit() == null)
                    {
                        if (BURB_DOCK.Equals(neighbor.Burb.Type))
                        {
                            dockDirections.Add(direction);
                            openSpaceDirections.Add(direction);
                        }

                        if (BURB_SUBURB.Equals(neighbor.Burb.Type))
                        {
                            landDirections.Add(direction);
                            openSpaceDirections.Add(direction);
                        }
                    }
                    if (neighbor.Airplane == null)
                    {
                        if (BURB_SUBURB.Equals(neighbor.Burb.Type))
                        {
                            airDirections.Add(direction);
                        }
                    }
                }
            }

        }

        Window window = new Window
        {
            Title = "Build Unit"
        };
        // Visual only: no grid lines; unit pictures, a header with the money, styled build keys.
        Grid grid = new Grid()
        {
            ShowGridLines = false,
            ColumnSpacing = 10,
            RowSpacing = 6,
            Padding = new Thickness(6, 4, 6, 6),
        };
        teamColor = factionThemeColor(faction.Color);
        rowsWithButtons.Clear();
        rowWidgets.Clear();

        grid.ColumnsProportions.Add(new Proportion(ProportionType.Pixels, 190)); // units
        grid.ColumnsProportions.Add(new Proportion(ProportionType.Pixels, 60)); // cost (City header)
        grid.ColumnsProportions.Add(new Proportion(ProportionType.Pixels, 80));  // resource
        grid.ColumnsProportions.Add(new Proportion(ProportionType.Auto)); // buttons

        int costValue = 0;
        Dictionary<int, int> costByRow = new Dictionary<int, int>();
        Dictionary<int, string> resourceByRow = new Dictionary<int, string>();
        List<int> airUnitRows = new List<int>();
        List<int> landUnitRows = new List<int>();
        List<int> seaUnitRows = new List<int>();
        Dictionary<int, string> unitTypeByRow = new Dictionary<int, string>();
        int rowIndex = 0;
        // City name and money sit above the table (spanning them across grid columns left an
        // empty band under the column headings).
        VerticalStackPanel layout = new VerticalStackPanel { Spacing = 4, Padding = new Thickness(6, 4, 6, 0) };
        layout.Widgets.Add(styledLabel(burb.Name, Theme.Text, Theme.Heading(24)));
        HorizontalStackPanel money = new HorizontalStackPanel { Spacing = 8, Margin = new Thickness(0, 0, 0, 6) };
        money.Widgets.Add(statTile("TREASURY", "" + faction.Money));
        money.Widgets.Add(statTile("CITY BALANCE", "" + burb.Money));
        layout.Widgets.Add(money);
        layout.Widgets.Add(grid);
        window.Content = layout;

        addHeaderToGrid(grid, rowIndex, 0, "UNIT");
        addHeaderToGrid(grid, rowIndex, 1, "COST");
        addHeaderToGrid(grid, rowIndex, 2, "NEEDS");
        addHeaderToGrid(grid, rowIndex++, 3, "BUILD");


        rowIndex = addUnitRow(INFANTRY,  unitTypeByRow, 
                   costByRow, resourceByRow, rowIndex, mainGameScreen, grid, landUnitRows);
        costByRow[rowIndex] = gameState.UnitTypes.UnitTypeMap[INFANTRY].Cost;
        rowIndex = addUnitRow(ARMOR,  unitTypeByRow, 
                   costByRow, resourceByRow, rowIndex, mainGameScreen, grid, landUnitRows);
        rowIndex = addUnitRow(SUBMARINE,  unitTypeByRow, 
                   costByRow, resourceByRow, rowIndex, mainGameScreen, grid, seaUnitRows);
        rowIndex = addUnitRow(BATTLESHIP,  unitTypeByRow, 
                   costByRow, resourceByRow, rowIndex, mainGameScreen, grid, seaUnitRows);
        rowIndex = addUnitRow(AIRCRAFT_CARRIER,  unitTypeByRow, 
                   costByRow, resourceByRow, rowIndex, mainGameScreen, grid, seaUnitRows);
        rowIndex = addUnitRow(SPY,  unitTypeByRow, 
                   costByRow, resourceByRow, rowIndex, mainGameScreen, grid, landUnitRows);
        rowIndex = addUnitRow(DECOY_COMMAND_CENTER,  unitTypeByRow, 
                   costByRow, resourceByRow, rowIndex, mainGameScreen, grid, landUnitRows);
        rowIndex = addUnitRow(AIRPLANE,  unitTypeByRow, 
                   costByRow, resourceByRow, rowIndex, mainGameScreen, grid, airUnitRows);

        // Store the direction to highlight (if any)

        List<int> rows = [];
        foreach (int row in landUnitRows)
        {
            if (!gameState.CheckIfHasRequiredResources(mapHex, unitTypeByRow[row], faction.Color))
                continue;
            if (costByRow[row] <= faction.Money && !gameState.GameSettings.IsAdvancedEconomics)
                addPurchaseBuildButton(window, grid, row, mainGameScreen, mapHex, burb, openSpaceDirections, unitTypeByRow, directionToHighlight);
            else if (costByRow[row] <= burb.Money && gameState.GameSettings.IsAdvancedEconomics)
                addPurchaseBuildButton(window, grid, row, mainGameScreen, mapHex, burb, openSpaceDirections, unitTypeByRow, directionToHighlight);
        }
        foreach (int row in seaUnitRows)
        {
            if (!gameState.CheckIfHasRequiredResources(mapHex, unitTypeByRow[row], faction.Color))
                continue;
            if (costByRow[row] <= faction.Money && !gameState.GameSettings.IsAdvancedEconomics)
                addPurchaseBuildButton(window, grid, row, mainGameScreen, mapHex, burb, dockDirections, unitTypeByRow, directionToHighlight);
            else if (costByRow[row] <= burb.Money && gameState.GameSettings.IsAdvancedEconomics)
                addPurchaseBuildButton(window, grid, row, mainGameScreen, mapHex, burb, dockDirections, unitTypeByRow, directionToHighlight);

        }
        foreach (int row in airUnitRows)
        {
            if (!gameState.CheckIfHasRequiredResources(mapHex, unitTypeByRow[row], faction.Color))
                continue;
            if (costByRow[row] <= faction.Money && !gameState.GameSettings.IsAdvancedEconomics)
                addPurchaseBuildButton(window, grid, row, mainGameScreen, mapHex, burb, airDirections, unitTypeByRow, directionToHighlight);
            else if (costByRow[row] <= burb.Money && gameState.GameSettings.IsAdvancedEconomics)
                addPurchaseBuildButton(window, grid, row, mainGameScreen, mapHex, burb, airDirections, unitTypeByRow, directionToHighlight);

        }

        FormKit.Restyle(window.Content);   // visual only: setup-screen look for boxes and buttons
        styleBuildKeys(grid, directionToHighlight);
        window.ShowModal(mainGameScreen.grid.Desktop);
        window.AcceptsKeyboardFocus = true;
        window.SetKeyboardFocus();

    }

    private int addUnitRow(string unitType,  Dictionary<int, string> unitTypeByRow, 
        Dictionary<int, int> costByRow, Dictionary<int, string> resourceByRow, int rowIndex, 
        MainGameScreen mainGameScreen, Grid grid, List<int> rowNumbers)
    {
        GameState gameState = mainGameScreen.gcGame.Client.GameState;
        GameSettings gameSettings = gameState.GameSettings;
        string unitPaletteName = gameSettings.UnitPalette;
        HashSet<string> units = UNIT_PALETTES[unitPaletteName];
        if (!units.Contains(unitType))
            return rowIndex;


        costByRow[rowIndex] = gameState.UnitTypes.UnitTypeMap[unitType].Cost;
        int costValue = costByRow[rowIndex];
        string resource = "";
        if ((ARMOR.Equals(unitType) || TRANSPORT_ARMOR.Equals(unitType) || AIRPLANE.Equals(unitType)) &&
             (RESOURCE_MODE_OIL.Equals(gameSettings.ResourceMode) || RESOURCE_MODE_MINERALS.Equals(gameSettings.ResourceMode)))
        {
            resourceByRow[rowIndex] = RESOURCE_SHORT_NAME_OIL;
            resource = resourceByRow[rowIndex];
        }
        if ((BATTLESHIP.Equals(unitType) || SUBMARINE.Equals(unitType) || AIRCRAFT_CARRIER.Equals(unitType)) &&
             RESOURCE_MODE_MINERALS.Equals(gameSettings.ResourceMode))
        {
            resourceByRow[rowIndex] = RESOURCE_SHORT_NAME_MINERALS;
            resource = resourceByRow[rowIndex];
        }
        rowNumbers.Add(rowIndex);
        unitTypeByRow[rowIndex] = unitType;
        addUnitCells(mainGameScreen, grid, rowIndex, unitType, costValue, resource);
        rowIndex++;
        return rowIndex;
    }

    private void addPurchaseBuildButton(Window window, Grid grid, int row, MainGameScreen mainGameScreen, 
        MapHex mapHex, Burb burb, List<string> directions, Dictionary<int, string> unitTypeByRow, string directionToHighlight)
    {
        if (!mainGameScreen.gcGame.IsAllowedToPlan())
            return;
        GameState gameState = mainGameScreen.gcGame.Client.GameState;
        string unitPaletteName = gameState.GameSettings.UnitPalette;
        HashSet<string> units = UNIT_PALETTES[unitPaletteName];
        string unitType = unitTypeByRow[row];
        if (!units.Contains(unitType))
            return;

        Dictionary<string, string> directionToShortName = new Dictionary<string, string>();
        directionToShortName[DIRECTION_CENTER] = DIRECTION_CENTER_SHORT_NAME;
        directionToShortName[DIRECTION_NORTH] = DIRECTION_NORTH_SHORT_NAME;
        directionToShortName[DIRECTION_SOUTH] = DIRECTION_SOUTH_SHORT_NAME;
        directionToShortName[DIRECTION_NORTH_EAST] = DIRECTION_NORTH_EAST_SHORT_NAME;
        directionToShortName[DIRECTION_NORTH_WEST] = DIRECTION_NORTH_WEST_SHORT_NAME;
        directionToShortName[DIRECTION_SOUTH_EAST] = DIRECTION_SOUTH_EAST_SHORT_NAME;
        directionToShortName[DIRECTION_SOUTH_WEST] = DIRECTION_SOUTH_WEST_SHORT_NAME;
        int count = 0;
        foreach (string direction in directions)
        {
            bool shouldHighlight = directionToHighlight != null && directionToHighlight.Equals(direction);
            
            var label = new Label
            {
                Text = DIRECTION_CENTER.Equals(direction) ? "Center" : directionToShortName[direction],
                Width = DIRECTION_CENTER.Equals(direction) ? 58 : 46,
                Border = new SolidBrush("#808000FF"),
                BorderThickness = new Thickness(2)
            };
            
            if (shouldHighlight)
            {
                //label.Background = new SolidBrush("#FFD700FF"); // Gold background
                //label.TextColor = Color.Black; // Black text
                label.TextColor = new SolidBrush("#FFD700FF").Color;
            }
            
            var buildButton = new Button()
            {
                Id = "buildButton" + row + direction,
                Content = label
            };
            Grid.SetRow(buildButton, row);
            Grid.SetColumn(buildButton, 3 + count);
            grid.Widgets.Add(buildButton);
            buildButton.Click += (s, a) =>
            {
                window.Close();
                purchaseUnit(mainGameScreen, unitType, mapHex, direction);
            };

            //Globals.Log("addPurchaseBuildButton(): " + "Build " + direction + ", row=" + row + ", column=" + "" + (2 + count));
            count += 1;
            rowsWithButtons.Add(row);   // visual only
        }
    }

    private void purchaseUnit(MainGameScreen mainGameScreen, 
        string unitTypeName, MapHex mapHex, string direction)
    {
        GameState gameState = mainGameScreen.gcGame.Client.GameState;
        UnitType unitType = gameState.UnitTypes.UnitTypeMap[unitTypeName];
        Map map = gameState.Map;
        Player player = mainGameScreen.gcGame.identifySelf();
        Faction faction = gameState.Factions.ColorToFaction[player.FactionColor];
        Dictionary<string, MapHex> neighbors = map.getSurroundingHexes(mapHex);
        MapHex targetHex = mapHex;
        if (!DIRECTION_CENTER.Equals(direction))
        {
            targetHex = neighbors[direction];
        }

        PurchaseUnitAction action = new PurchaseUnitAction();
        action.ClassType = "GlobalConquest.Actions.PurchaseUnitAction";
        action.ClientIdentifier = player.Name;
        action.Unit = new Unit();
        action.Unit.Owner = faction;
        action.Unit.Color = faction.Color;
        if (INFANTRY.Equals(unitTypeName) && BURB_DOCK.Equals(targetHex.Burb.Type))
            unitTypeName = TRANSPORT_INFANTRY;
        if ((ARMOR.Equals(unitTypeName) || ARMOR.Equals(unitTypeName)) && BURB_DOCK.Equals(targetHex.Burb.Type))
            unitTypeName = TRANSPORT_ARMOR;
        action.Unit.UnitType = unitTypeName;
        action.Unit.X = targetHex.X;
        action.Unit.Y = targetHex.Y;
        action.FactionColor = faction.Color;
        if (VISIBILITY_OMNISCIENT.Equals(gameState.GameSettings.Visibility))
        {
            action.Unit.setOmniVisibility();
        }
        else
        {
            action.Unit.setBaseVisibility();
        }
        action.X = targetHex.X;
        action.Y = targetHex.Y;
        action.Cost = unitType.Cost;
        mainGameScreen.gcGame.Client.SendAction(player.Name, action);
    }

    // ------------------------------------------------------------------ visual only
    private Color teamColor = Color.White;
    private readonly HashSet<int> rowsWithButtons = new HashSet<int>();
    private readonly Dictionary<int, List<Widget>> rowWidgets = new Dictionary<int, List<Widget>>();

    private static Color factionThemeColor(string color)
    {
        switch (color)
        {
            case AMBER: return Theme.Amber;
            case OCHER: return Theme.Ocher;
            case MAGENTA: return Theme.Magenta;
            case CYAN: return Theme.Cyan;
            default: return Theme.Accent;
        }
    }

    private static string unitDisplayName(string unitType)
    {
        switch (unitType)
        {
            case INFANTRY: return "Infantry";
            case ARMOR: return "Armor";
            case SUBMARINE: return "Submarine";
            case BATTLESHIP: return "Battleship";
            case AIRCRAFT_CARRIER: return "Aircraft Carrier";
            case SPY: return "Spy";
            case DECOY_COMMAND_CENTER: return "Decoy Command Center";
            case COMMAND_CENTER: return "Command Center";
            case AIRPLANE: return "Plane";
            default: return unitType;
        }
    }

    private static Label styledLabel(string text, Color color, FontStashSharp.SpriteFontBase? font)
    {
        Label l = new Label { Text = text, TextColor = color };
        if (font != null) l.Font = font;
        return l;
    }

    private static VerticalStackPanel statTile(string caption, string value)
    {
        VerticalStackPanel tile = new VerticalStackPanel
        {
            Padding = new Thickness(10, 4, 14, 5),
            Background = new SolidBrush(Theme.Card),
            Border = new SolidBrush(Theme.Line),
            BorderThickness = new Thickness(1),
        };
        tile.Widgets.Add(styledLabel(caption, Theme.Muted, Theme.HeadingSemi(12)));
        tile.Widgets.Add(styledLabel(value, Theme.Text, Theme.Heading(22)));
        return tile;
    }

    private void addHeaderToGrid(Grid grid, int row, int col, string text)
    {
        Label l = styledLabel(text, Theme.Muted, Theme.HeadingSemi(13));
        Grid.SetRow(l, row);
        Grid.SetColumn(l, col);
        grid.Widgets.Add(l);
    }

    private void addUnitCells(MainGameScreen mainGameScreen, Grid grid, int row, string unitType, int cost, string resource)
    {
        List<Widget> cells = new List<Widget>();
        HorizontalStackPanel nameCell = new HorizontalStackPanel { Spacing = 8 };
        Player player = mainGameScreen.gcGame.identifySelf();
        string key = (player?.FactionColor ?? "") + "-" + unitType;
        var textures = mainGameScreen.gcGame.GetTextures();
        if (AIRPLANE.Equals(unitType))
            key = (player?.FactionColor ?? "") + "-plane";
        if (textures.ContainsKey(key))
        {
            Image icon = new Image
            {
                Renderable = new Myra.Graphics2D.TextureAtlases.TextureRegion(textures[key]),
                Width = 30,
                Height = 30,
                VerticalAlignment = VerticalAlignment.Center,
            };
            nameCell.Widgets.Add(icon);
        }
        Label name = styledLabel(unitDisplayName(unitType), Theme.Text, Theme.BodySemi(15));
        name.VerticalAlignment = VerticalAlignment.Center;
        nameCell.Widgets.Add(name);
        Grid.SetRow(nameCell, row);
        Grid.SetColumn(nameCell, 0);
        grid.Widgets.Add(nameCell);
        cells.Add(name);

        Label costLabel = styledLabel("" + cost, Theme.Accent, Theme.Heading(18));
        costLabel.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetRow(costLabel, row);
        Grid.SetColumn(costLabel, 1);
        grid.Widgets.Add(costLabel);
        cells.Add(costLabel);

        if (!string.IsNullOrEmpty(resource))
        {
            Label chip = styledLabel(resource.ToUpperInvariant(), new Color(110, 170, 240), Theme.BodySemi(12));
            chip.Padding = new Thickness(5, 0, 5, 0);
            chip.Background = new SolidBrush(new Color(110, 170, 240) * 0.18f);
            chip.Border = new SolidBrush(new Color(110, 170, 240) * 0.7f);
            chip.BorderThickness = new Thickness(1);
            chip.VerticalAlignment = VerticalAlignment.Center;
            chip.HorizontalAlignment = HorizontalAlignment.Left;
            Grid.SetRow(chip, row);
            Grid.SetColumn(chip, 2);
            grid.Widgets.Add(chip);
            cells.Add(chip);
        }
        rowWidgets[row] = cells;
    }

    // Build keys: dark keys edged in the team colour; the suggested side is gold. Rows the player
    // cannot build right now (no key) are dimmed.
    private void styleBuildKeys(Grid grid, string directionToHighlight)
    {
        Color gold = new Color(255, 215, 0);
        foreach (Widget widget in grid.Widgets)
        {
            if (widget is Button button && button.Id != null && button.Id.StartsWith("buildButton"))
            {
                bool highlight = directionToHighlight != null && button.Id.EndsWith(directionToHighlight);
                button.Background = new SolidBrush(highlight ? gold * 0.22f : new Color(38, 45, 57));
                button.OverBackground = new SolidBrush(highlight ? gold * 0.35f : new Color(58, 67, 82));
                button.PressedBackground = new SolidBrush(teamColor * 0.45f);
                button.Border = new SolidBrush(highlight ? gold : teamColor * 0.65f);
                button.BorderThickness = new Thickness(1);
                button.Padding = new Thickness(4, 3, 4, 2);
                button.VerticalAlignment = VerticalAlignment.Center;
                if (button.Content is Label label)
                {
                    label.TextColor = highlight ? gold : Theme.Text;
                    label.HorizontalAlignment = HorizontalAlignment.Center;
                }
            }
        }
        foreach (var entry in rowWidgets)
        {
            if (rowsWithButtons.Contains(entry.Key))
                continue;
            foreach (Widget w in entry.Value)
                if (w is Label l)
                    l.TextColor = l.TextColor * 0.45f;
        }
    }

    private void addLabelToGrid(Grid grid, int row, int col, string labelText)
    {
        Label label = new Label();
        label.Text = labelText;
        Grid.SetRow(label, row);
        Grid.SetColumn(label, col);
        grid.Widgets.Add(label);

    }

}