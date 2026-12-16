using static UnitConstants;
using static GameConstants;
using static GlobalConquest.Map;
using static GlobalConquest.Burbs;
using GlobalConquest.Actions;
using GlobalConquest.Units;
using Myra.Graphics2D;
using Myra.Graphics2D.UI;
using Button = Myra.Graphics2D.UI.Button;
using Label = Myra.Graphics2D.UI.Label;
using SolidBrush = Myra.Graphics2D.Brushes.SolidBrush;
using Color = Microsoft.Xna.Framework.Color;
namespace GlobalConquest.UI;

public class BurbWindow
{
    public BurbWindow()
    {

    }

    public void showBurbWindow(MainGameScreen mainGameScreen)
    {
        Window window = new Window
        {
            Title = "Burbs"
        };
        // Visual only: no grid lines, muted column headings, striped rows, pictures and colours.
        Grid grid = new Grid()
        {
            ShowGridLines = false,
            ColumnSpacing = 14,
            RowSpacing = 2,
            Padding = new Thickness(6, 4, 6, 6),
        };
        window.Content = grid;
        // Burb Name    Location       Type    Owner    Action
        addHeaderToGrid(grid, 0, 0, "NAME");
        addHeaderToGrid(grid, 0, 1, "HEX");
        addHeaderToGrid(grid, 0, 2, "TYPE");
        addHeaderToGrid(grid, 0, 3, "OWNER");
        addHeaderToGrid(grid, 0, 4, "");

        window.Closed += (s, a) =>
        {
            // Called when window is closed
        };

        addBurbRows(mainGameScreen, window, grid);
        FormKit.Restyle(window.Content);   // visual only: setup-screen look for boxes and buttons
        styleButtons(grid);
        window.ShowModal(mainGameScreen.grid.Desktop);
        window.AcceptsKeyboardFocus = true;
        window.SetKeyboardFocus();

    }

    private void addBurbRows(MainGameScreen mainGameScreen, Window window, Grid grid)
    {
        Player player = mainGameScreen.gcGame.identifySelf();
        GameState gameState = mainGameScreen.gcGame.Client.GameState;
        Burbs burbs = gameState.Burbs;
        int row = 1;
        foreach (string key in gameState.Burbs.HexXyToBurb.Keys)
        {
            Burb burb = burbs.HexXyToBurb[key];
            string[] parts = key.Split(",");
            int x = Int32.Parse(parts[0]);
            int y = Int32.Parse(parts[1]);
            MapHex mapHex = gameState.Map.Hexes[y, x];
            if (player != null && mapHex.Visibility[player.FactionColor])
            {
                burb = mapHex.Burb;
                addBurbRow(mainGameScreen, window, grid, row, mapHex, burb);
                row += 1;
            }
        }
    }

    private void addBurbRow(MainGameScreen mainGameScreen, Window window, Grid grid, int row, MapHex mapHex, Burb burb)
    {
        Player player = mainGameScreen.gcGame.identifySelf();
        GameState gameState = mainGameScreen.gcGame.Client.GameState;
        Faction faction = gameState.Factions.ColorToFaction[player.FactionColor];
        addRowCells(mainGameScreen, grid, row, mapHex, burb);

        if (player.FactionColor.Equals(burb.OwnerColor) && faction.Money > 0)
        {
            // plane
            if (row == 9 && (BURB_TOWN.Equals(burb.Type) || BURB_VILLAGE.Equals(burb.Type)) && mapHex.Airplane != null)
            {
                return; // no space to build planes
            }
            else if ((BURB_TOWN.Equals(burb.Type) || BURB_VILLAGE.Equals(burb.Type)) && 
                     !(mapHex.getUnit() == null || mapHex.Airplane == null))
            {
                return; // no space to build
            }
            // TODO: check cities, metros, capital for space to build

            var buildButton = new Button()
            {
                Id = "buildButton" + burb.Name,
                Content = new Label
                {
                    Text = "Build",
                    Width = 75,
                    Border = new SolidBrush("#808000FF"),
                    BorderThickness = new Thickness(2)
                }
            };
            Grid.SetRow(buildButton, row);
            Grid.SetColumn(buildButton, 4);
            grid.Widgets.Add(buildButton);
            buildButton.Click += (s, a) =>
            {
                window.Close();
                BurbUnitWindow burbUnitWindow = new BurbUnitWindow();
                burbUnitWindow.showPurchaseUnit(mainGameScreen, mapHex, burb);
            };

            if (gameState.GameSettings.IsAdvancedEconomics)
            {
                var moneyButton = new Button()
                {
                    Id = "moneyButton" + burb.Name,
                    Content = new Label
                    {
                        Text = "Transfer $",
                        Width = 100,
                        Border = new SolidBrush("#808000FF"),
                        BorderThickness = new Thickness(2)
                    }
                };
                Grid.SetRow(moneyButton, row);
                Grid.SetColumn(moneyButton, 5);
                grid.Widgets.Add(moneyButton);
                moneyButton.Click += (s, a) =>
                {
                    window.Close();
                    //showPurchaseUnit(mainGameScreen, mapHex, burb);
                };
            }
        }


    }

    // ------------------------------------------------------------------ visual only
    private static Color ownerColor(string? color)
    {
        switch (color)
        {
            case AMBER: return Theme.Amber;
            case OCHER: return Theme.Ocher;
            case MAGENTA: return Theme.Magenta;
            case CYAN: return Theme.Cyan;
            default: return Theme.Muted;
        }
    }

    private static string title(string? text) =>
        string.IsNullOrEmpty(text) ? "" : char.ToUpperInvariant(text[0]) + text.Substring(1);

    private void addHeaderToGrid(Grid grid, int row, int col, string text)
    {
        Label l = new Label { Text = text, TextColor = Theme.Muted, Margin = new Thickness(0, 0, 0, 4) };
        if (Theme.HeadingSemi(13) != null) l.Font = Theme.HeadingSemi(13);
        Grid.SetRow(l, row);
        Grid.SetColumn(l, col);
        grid.Widgets.Add(l);
    }

    private void addRowCells(MainGameScreen mainGameScreen, Grid grid, int row, MapHex mapHex, Burb burb)
    {
        // light stripe behind every other row
        if (row % 2 == 1)
        {
            Panel stripe = new Panel { Background = new SolidBrush(Color.White * 0.04f) };
            Grid.SetRow(stripe, row);
            Grid.SetColumn(stripe, 0);
            Grid.SetColumnSpan(stripe, 6);
            grid.Widgets.Add(stripe);
        }
        Label name = new Label { Text = burb.Name, TextColor = Theme.Text, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0) };
        if (Theme.BodySemi(15) != null) name.Font = Theme.BodySemi(15);
        Grid.SetRow(name, row);
        Grid.SetColumn(name, 0);
        grid.Widgets.Add(name);

        Label hex = new Label { Text = mapHex.X + ", " + mapHex.Y, TextColor = Theme.Muted, VerticalAlignment = VerticalAlignment.Center };
        if (Theme.Body(13) != null) hex.Font = Theme.Body(13);
        Grid.SetRow(hex, row);
        Grid.SetColumn(hex, 1);
        grid.Widgets.Add(hex);

        HorizontalStackPanel type = new HorizontalStackPanel { Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        string textureKey = BURB_METROPLEX.Equals(burb.Type) ? burb.Color + "-metro" : burb.Type;
        var textures = mainGameScreen.gcGame.GetTextures();
        if (textureKey != null && textures.ContainsKey(textureKey))
            type.Widgets.Add(new Image { Renderable = new Myra.Graphics2D.TextureAtlases.TextureRegion(textures[textureKey]), Width = 26, Height = 26 });
        Label typeLabel = new Label { Text = title(burb.Type), TextColor = Theme.TextSoft, VerticalAlignment = VerticalAlignment.Center };
        if (Theme.Body(14) != null) typeLabel.Font = Theme.Body(14);
        type.Widgets.Add(typeLabel);
        Grid.SetRow(type, row);
        Grid.SetColumn(type, 2);
        grid.Widgets.Add(type);

        HorizontalStackPanel owner = new HorizontalStackPanel { Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        owner.Widgets.Add(new Panel { Width = 10, Height = 10, Background = new SolidBrush(ownerColor(burb.OwnerColor)), VerticalAlignment = VerticalAlignment.Center });
        Label ownerLabel = new Label { Text = burb.OwnerColor == null ? "none" : title(burb.OwnerColor), TextColor = ownerColor(burb.OwnerColor), VerticalAlignment = VerticalAlignment.Center };
        if (Theme.BodySemi(14) != null) ownerLabel.Font = Theme.BodySemi(14);
        owner.Widgets.Add(ownerLabel);
        Grid.SetRow(owner, row);
        Grid.SetColumn(owner, 3);
        grid.Widgets.Add(owner);
    }

    // Build is the main action (filled), Transfer $ is secondary (outlined).
    private void styleButtons(Grid grid)
    {
        foreach (Widget widget in grid.Widgets)
        {
            if (widget is not Button button || button.Id == null)
                continue;
            bool build = button.Id.StartsWith("buildButton");
            button.Background = new SolidBrush(build ? Theme.MenuSelect : new Color(38, 45, 57));
            button.OverBackground = new SolidBrush(build ? new Color(214, 96, 34) : new Color(58, 67, 82));
            button.Border = build ? null : new SolidBrush(Theme.LineStrong);
            button.BorderThickness = new Thickness(build ? 0 : 1);
            button.Padding = new Thickness(10, 2, 10, 2);
            button.Margin = new Thickness(0, 2, 0, 2);
            if (button.Content is Label label)
            {
                label.Width = null;
                label.TextColor = Theme.Text;
                if (Theme.BodySemi(14) != null) label.Font = Theme.BodySemi(14);
            }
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