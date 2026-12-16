using GlobalConquest;
using GlobalConquest.Actions;
using GlobalConquest.Units;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using Button = Myra.Graphics2D.UI.Button;
using Label = Myra.Graphics2D.UI.Label;
using SolidBrush = Myra.Graphics2D.Brushes.SolidBrush;
namespace GlobalConquest.UI;

public class ClientLogWindow
{
    public ClientLogWindow()
    {

    }

    public void showClientLogWindow(MainGameScreen mainGameScreen)
    {
        Window window = new Window
        {
            Title = "Client Log"
        };
        // Visual only: no grid lines, muted headings, striped rows, and a scroll area so a long
        // log stays on screen.
        Grid grid = new Grid()
        {
            ShowGridLines = false,
            ColumnSpacing = 14,
            RowSpacing = 2,
            Padding = new Thickness(6, 4, 10, 6),
        };
        int eventCount = mainGameScreen.gcGame.GamePlayEvents.Count;
        window.Content = new ScrollViewer
        {
            Content = grid,
            Height = Math.Min(60 + eventCount * 24, 520),
            MinWidth = 520,
        };
        grid.ColumnsProportions.Add(new Proportion(ProportionType.Auto));
        grid.ColumnsProportions.Add(new Proportion(ProportionType.Auto));
        grid.ColumnsProportions.Add(new Proportion(ProportionType.Auto));
        grid.ColumnsProportions.Add(new Proportion(ProportionType.Auto));
        addHeaderToGrid(grid, 0, 0, "TURN");
        addHeaderToGrid(grid, 0, 1, "ROUND");
        addHeaderToGrid(grid, 0, 2, "EVENT");
        addHeaderToGrid(grid, 0, 3, "LOCATION");


        window.Closed += (s, a) =>
        {
            // Called when window is closed
        };

        addEventRows(mainGameScreen, window, grid);
        window.ShowModal(mainGameScreen.grid.Desktop);
        window.AcceptsKeyboardFocus = true;
        window.SetKeyboardFocus();

    }

    private void addEventRows(MainGameScreen mainGameScreen, Window window, Grid grid)
    {
        GlobalConquestGame game = mainGameScreen.gcGame;
        Client client = game.Client;
        GameState gameState = client.GameState;
        
        int row = 1;
        //foreach (GameEvent gameEvent in gameState.GamePlayEvents.Reverse<GameEvent>())
        foreach (GameEvent gameEvent in game.GamePlayEvents.Reverse<GameEvent>())
        {
            addEventRow(mainGameScreen, window, grid, row, gameEvent);
            row += 1;
        }
    }

    private void addEventRow(MainGameScreen mainGameScreen, Window window, Grid grid, int row, GameEvent gameEvent)
    {
        if (row % 2 == 1)
        {
            Panel stripe = new Panel { Background = new SolidBrush(Microsoft.Xna.Framework.Color.White * 0.04f) };
            Grid.SetRow(stripe, row);
            Grid.SetColumnSpan(stripe, 4);
            grid.Widgets.Add(stripe);
        }
        addLabelToGrid(grid, row, 0, "" + (gameEvent.Turn + 1));
        addLabelToGrid(grid, row, 1, "" + (gameEvent.Round + 1));
        addLabelToGrid(grid, row, 2, gameEvent.EventString);
        addLabelToGrid(grid, row, 3, gameEvent.GetLocation(true));

    }

    private void addHeaderToGrid(Grid grid, int row, int col, string text)
    {
        Label l = new Label { Text = text, TextColor = Theme.Muted, Margin = new Thickness(0, 0, 0, 4) };
        if (Theme.HeadingSemi(13) != null) l.Font = Theme.HeadingSemi(13);
        Grid.SetRow(l, row);
        Grid.SetColumn(l, col);
        grid.Widgets.Add(l);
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