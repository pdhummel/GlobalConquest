using GlobalConquest;
using GlobalConquest.Units;
using GlobalConquest.Actions;
using static GameConstants;
using static GlobalConquest.Burbs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Myra;
using Myra.Graphics2D;
using Myra.Graphics2D.UI;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.TextureAtlases;
using SolidBrush = Myra.Graphics2D.Brushes.SolidBrush;
using Panel = Myra.Graphics2D.UI.Panel;
using Label = Myra.Graphics2D.UI.Label;
using HorizontalAlignment = Myra.Graphics2D.UI.HorizontalAlignment;
using VerticalAlignment = Myra.Graphics2D.UI.VerticalAlignment;
using Color = Microsoft.Xna.Framework.Color;
using System.IO;
using Myra.Graphics2D.UI.Styles;

namespace GlobalConquest.UI;

public class FactionsPanelView
{
    public Panel FactionsPanel { get; set; }
    GlobalConquestGame gcGame;
    int xPos;
    int yPos;

    private Grid grid = new Grid();
    private VerticalStackPanel amberPanel = new VerticalStackPanel();
    private VerticalStackPanel ocherPanel = new VerticalStackPanel();
    private VerticalStackPanel magentaPanel = new VerticalStackPanel();
    private VerticalStackPanel cyanPanel = new VerticalStackPanel();
    Button[] upArrowButtons = new Button[3];
    // Visual only: card size so four cards fill the 250x200 panel (2 px gaps); the treaty
    // view (three 32 px rows per card) must still fit, as it did before the restyle.
    private const int CARD_WIDTH = 120;
    private const int CARD_HEIGHT = 96;
    private Dictionary<VerticalStackPanel, Label> pendingScoreLabels = new Dictionary<VerticalStackPanel, Label>();
    Button[] downArrowButtons = new Button[3];

    public FactionsPanelView(GlobalConquestGame gcGame, Panel factionsPanel)
    {
        this.gcGame = gcGame;
        GameState gameState = gcGame.Client.GameState;
        FactionsPanel = factionsPanel;
        xPos = FactionsPanel.Left + 1;
        yPos = FactionsPanel.Top + 1;

        // Visual only: four equal cards with a little space between them.
        grid.ColumnSpacing = 2;
        grid.RowSpacing = 2;
        grid.Padding = new Thickness(1);

        drawFactionPanel(amberPanel, Theme.Amber, 0, 0);
        drawFactionPanel(ocherPanel, Theme.Ocher, 0, 1);
        drawFactionPanel(magentaPanel, Theme.Magenta, 1, 0);
        drawFactionPanel(cyanPanel, Theme.Cyan, 1, 1);
        FactionsPanel.Widgets.Add(grid);

        Player currentPlayer = gcGame.identifySelf();
        if (currentPlayer != null)
        {
            int buttonIndex = 0;
            foreach (string otherColor in FACTION_COLORS)
            {
                string color = currentPlayer.FactionColor;
                bool isCurrentPlayerFaction = currentPlayer != null && currentPlayer.FactionColor != null && currentPlayer.FactionColor.Equals(color);
                            
                if (isCurrentPlayerFaction)
                {                    
                    if (otherColor.Equals(color))
                        continue; // Skip self
                    Color panelColor = getColorForFaction(color);
                    upArrowButtons[buttonIndex] = createUpArrowButton(color, otherColor, panelColor);
                    downArrowButtons[buttonIndex] = createDownArrowButton(color, otherColor, panelColor);
                }
                buttonIndex++;

            }
        }
    }

    public void drawFactionsPanel()
    {
        amberPanel.Widgets.Clear();
        ocherPanel.Widgets.Clear();
        magentaPanel.Widgets.Clear();
        cyanPanel.Widgets.Clear();

        if (gcGame.IsShowTreaties)
        {
            drawTreatiesForColor(amberPanel, AMBER);
            drawTreatiesForColor(ocherPanel, OCHER);
            drawTreatiesForColor(magentaPanel, MAGENTA);
            drawTreatiesForColor(cyanPanel, CYAN);
        }
        else
        {
            drawMessagesForColor(amberPanel, AMBER);
            drawMessagesForColor(ocherPanel, OCHER);
            drawMessagesForColor(magentaPanel, MAGENTA);
            drawMessagesForColor(cyanPanel, CYAN);

            addFactionIcon(amberPanel, "amber-array");
            addFactionIcon(ocherPanel, "ocher-order");
            addFactionIcon(magentaPanel, "magenta-mob");
            addFactionIcon(cyanPanel, "cyan-circle");
        }
    }

    private void drawFactionPanel(VerticalStackPanel panel, Color color, int row, int col)
    {
        // Visual only: dark card with a strip of the team colour along the top.
        panel.Background = new SolidBrush(Theme.Card);
        panel.Border = new SolidBrush(color);
        panel.BorderThickness = new Thickness(0, 2, 0, 0);
        panel.Padding = new Thickness(7, 1, 4, 0);
        panel.MinWidth = CARD_WIDTH;
        panel.MinHeight = CARD_HEIGHT;
        Grid.SetColumn(panel, col);
        Grid.SetRow(panel, row);
        grid.Widgets.Add(panel);

    }

    private void addFactionIcon(VerticalStackPanel panel, string textureName)
    {
        Image image = new Image();
        Texture2D texture = gcGame.GetTexture(textureName);
        var textureRegion = new TextureRegion(texture);
        //image.Scale = new Vector2(0.75f, 0.75f);
        image.Renderable = textureRegion;

        Grid iconGrid = new Grid();
        panel.Widgets.Add(iconGrid);
        Grid.SetRow(image, 0);
        Grid.SetColumn(image, 1);
        iconGrid.Widgets.Add(image);

        // Visual only: score on the left, tile icon on the right.
        image.Width = 52;
        image.Height = 36;
        image.HorizontalAlignment = HorizontalAlignment.Right;
        iconGrid.Width = CARD_WIDTH - 11;
        iconGrid.ColumnsProportions.Add(new Proportion(ProportionType.Fill));
        iconGrid.ColumnsProportions.Add(new Proportion(ProportionType.Auto));
        Label label;
        if (pendingScoreLabels.TryGetValue(panel, out Label? scoreLabel))
        {
            label = scoreLabel;
            pendingScoreLabels.Remove(panel);
        }
        else
        {
            label = new Label();
            label.Text = " ";
        }
        Grid.SetRow(label, 0);
        Grid.SetColumn(label, 0);
        iconGrid.Widgets.Add(label);

    }

    private void drawMessagesForColor(VerticalStackPanel panel, string color)
    {
        GameState gameState = gcGame.Client.GameState;
        Faction faction = gameState.Factions.ColorToFaction[color];
        string playerName = faction.Name;
        if (gameState.Players.colorToPlayer.ContainsKey(color))
        {
            Player player = gameState.Players.colorToPlayer[color];
            playerName = player.Name;
        }
        string status = faction.Status;
        if (FACTION_STATUS_DISCONNECTED.Equals(gameState.CurrentPhase))
            status = FACTION_STATUS_DISCONNECTED;

        int score = faction.CombinedScore;
        if (VICTORY_INCOME.Equals(gameState.GameSettings.ScoringOption))
            score = faction.IncomeScore;
        else if (VICTORY_HEAD_COUNT.Equals(gameState.GameSettings.ScoringOption))
            score = faction.HeadCountScore;
        else if (BURB_CAPITAL.Equals(gameState.GameSettings.ScoringOption))
            score = faction.CapitalScore;

        // Visual only: the name sits in a frame lit in the status colour (pulsing green once the
        // player has pressed Execute), and the status word below it takes the same colour.
        Color statusColor = getStatusColor(status, out bool lit, out bool pulse);
        Label playerLabel = new Label();
        playerLabel.Text = playerName;
        playerLabel.TextColor = Theme.Text;
        if (Theme.BodySemi(15) != null) playerLabel.Font = Theme.BodySemi(15);
        playerLabel.Padding = new Thickness(4, 0, 4, 0);
        playerLabel.Margin = new Thickness(-5, 1, 0, 0);
        if (lit)
        {
            float glow = pulse ? 0.5f + 0.5f * (float)Math.Sin(DateTime.Now.TimeOfDay.TotalSeconds * 4.0) : 0.6f;
            playerLabel.Border = new SolidBrush(Color.Lerp(statusColor * 0.55f, statusColor, glow));
            playerLabel.BorderThickness = new Thickness(1);
            playerLabel.Background = new SolidBrush(statusColor * (0.16f + 0.16f * glow));
        }
        panel.Widgets.Add(playerLabel);

        Label statusLabel = new Label();
        statusLabel.Text = status == null ? "" : status.ToUpperInvariant();
        statusLabel.TextColor = statusColor;
        if (Theme.BodySemi(12) != null) statusLabel.Font = Theme.BodySemi(12);
        panel.Widgets.Add(statusLabel);

        Label scoreLabel = new Label();
        scoreLabel.Text = "" + score;
        scoreLabel.TextColor = Theme.Text;
        if (Theme.Heading(24) != null) scoreLabel.Font = Theme.Heading(24);
        scoreLabel.VerticalAlignment = VerticalAlignment.Bottom;
        // Visual only: the score shares a row with the team icon (see addFactionIcon).
        pendingScoreLabels[panel] = scoreLabel;
    }

    private void drawTreatiesForColor(VerticalStackPanel panel, string color)
    {
        GameState gameState = gcGame.Client.GameState;

        // Display treaties with other factions
        int buttonIndex = 0;
        foreach (string otherColor in FACTION_COLORS)
        {
            if (otherColor.Equals(color))
                continue; // Skip self

            string currentTreaty = gameState.Factions.GetCurrentTreaty(color, otherColor);
            Faction faction = gameState.Factions.ColorToFaction[color];
            string proposedTreaty = faction.GetProposedTreatyForColor(otherColor);
            string otherFactionTexture = getFactionTextureName(otherColor);

            // Create a horizontal panel for icon + treaty status
            HorizontalStackPanel treatyRow = new HorizontalStackPanel();
            
            // Add 32x32 faction icon
            Image factionImage = new Image();
            Texture2D texture = gcGame.GetTexture(otherFactionTexture);
            var textureRegion = new TextureRegion(texture);
            factionImage.Renderable = textureRegion;
            factionImage.Width = 32;
            factionImage.Height = 32;
            treatyRow.Widgets.Add(factionImage);

            // Add 28x28 current treaty icon
            string treatyTextureName = getTreatyTextureName(currentTreaty);
            Image treatyImage = new Image();
            Texture2D treatyTexture = gcGame.GetTexture(treatyTextureName);
            var treatyTextureRegion = new TextureRegion(treatyTexture);
            treatyImage.Renderable = treatyTextureRegion;
            treatyImage.Width = 28;
            treatyImage.Height = 28;
            treatyRow.Widgets.Add(treatyImage);

            Color panelColor = getColorForFaction(color);
            
            // Only show arrow buttons for the current player's faction
            Player currentPlayer = gcGame.identifySelf();
            bool isCurrentPlayerFaction = currentPlayer != null && currentPlayer.FactionColor != null && currentPlayer.FactionColor.Equals(color);
            
            if (isCurrentPlayerFaction)
            {
                Button upArrowButton = upArrowButtons[buttonIndex];
                treatyRow.Widgets.Add(upArrowButton);

                Button downArrowButton = downArrowButtons[buttonIndex];
                treatyRow.Widgets.Add(downArrowButton);
            }

            // If proposed treaty differs from current treaty, show the proposed treaty icon
            if (!proposedTreaty.Equals(currentTreaty) && isCurrentPlayerFaction)
            {
                //Globals.Log("drawTreatiesForColor(): propose " + proposedTreaty + " from " + currentTreaty);
                // Add 28x28 proposed treaty icon
                string proposedTreatyTextureName = getTreatyTextureName(proposedTreaty);
                Image proposedTreatyImage = new Image();
                Texture2D proposedTreatyTexture = gcGame.GetTexture(proposedTreatyTextureName);
                var proposedTreatyTextureRegion = new TextureRegion(proposedTreatyTexture);
                proposedTreatyImage.Renderable = proposedTreatyTextureRegion;
                proposedTreatyImage.Width = 28;
                proposedTreatyImage.Height = 28;
                treatyRow.Widgets.Add(proposedTreatyImage);
            }
            
            // In other faction panels, when viewing the row with the current player's faction, 
            // show what the other faction has proposed to the current player's faction
            if (currentPlayer != null && currentPlayer.FactionColor != null && !isCurrentPlayerFaction && otherColor.Equals(currentPlayer.FactionColor))
            {
                // proposedTreaty already contains what 'faction' (the other faction) has proposed to 'otherColor' (current player's faction)
                if (!proposedTreaty.Equals(currentTreaty))
                {
                    // Add 28x28 proposed treaty icon from the other faction
                    string proposedTreatyTextureName = getTreatyTextureName(proposedTreaty);
                    Image proposedTreatyImage = new Image();
                    Texture2D proposedTreatyTexture = gcGame.GetTexture(proposedTreatyTextureName);
                    var proposedTreatyTextureRegion = new TextureRegion(proposedTreatyTexture);
                    proposedTreatyImage.Renderable = proposedTreatyTextureRegion;
                    proposedTreatyImage.Width = 28;
                    proposedTreatyImage.Height = 28;
                    treatyRow.Widgets.Add(proposedTreatyImage);
                }
            }

            panel.Widgets.Add(treatyRow);
            buttonIndex++;
        }
    }

    // Visual only: colour per faction status (pending, planning, ready, executing, disconnected).
    // lit = draw a frame round the name; pulse = the frame breathes (ready).
    private static Color getStatusColor(string status, out bool lit, out bool pulse)
    {
        lit = true;
        pulse = false;
        switch (status)
        {
            case "ready":
                pulse = true;
                return new Color(80, 220, 110);
            case "executing":
                return Theme.Accent;
            case FACTION_STATUS_PLANNING:
                return new Color(110, 170, 240);
            case FACTION_STATUS_DISCONNECTED:
                return new Color(230, 70, 60);
            default:   // pending, or anything new
                lit = false;
                return Theme.Muted;
        }
    }

    private string getFactionTextureName(string color)
    {
        switch (color)
        {
            case AMBER:
                return "amber-array";
            case OCHER:
                return "ocher-order";
            case MAGENTA:
                return "magenta-mob";
            case CYAN:
                return "cyan-circle";
            default:
                return "amber-array"; // fallback
        }
    }

    private string getTreatyTextureName(string treaty)
    {
        switch (treaty)
        {
            case TREATY_AT_WAR:
                return "war";
            case TREATY_CEASE_FIRE:
                return "cease-fire";
            case TREATY_ALLIANCE:
                return "alliance";
            case TREATY_TEAM_MATES:
                return "team-mates";
            default:
                return "war"; // fallback
        }
    }

    private Color getColorForFaction(string color)
    {
        switch (color)
        {
            case AMBER:
                return Color.Yellow;
            case OCHER:
                return Color.Orange;
            case MAGENTA:
                return Color.Magenta;
            case CYAN:
                return Color.Cyan;
            default:
                return Color.Yellow; // fallback
        }
    }

    private string getNextTreatyLevel(string currentTreaty)
    {
        switch (currentTreaty)
        {
            case TREATY_AT_WAR:
                return TREATY_CEASE_FIRE;
            case TREATY_CEASE_FIRE:
                return TREATY_ALLIANCE;
            case TREATY_ALLIANCE:
                return TREATY_TEAM_MATES;
            default:
                return TREATY_CEASE_FIRE; // fallback
        }
    }

    private string getPreviousTreatyLevel(string currentTreaty)
    {
        switch (currentTreaty)
        {
            case TREATY_TEAM_MATES:
                return TREATY_ALLIANCE;
            case TREATY_ALLIANCE:
                return TREATY_CEASE_FIRE;
            case TREATY_CEASE_FIRE:
                return TREATY_AT_WAR;
            default:
                return TREATY_AT_WAR; // fallback
        }
    }

    private Button createUpArrowButton(string color, string otherColor, Color panelColor)
    {
        Globals.Log("createUpArrowButton(): " + color + " " + otherColor);
        Button upArrowButton = new Button()
        {
            Id = "upArrowButton_" + color + "_" + otherColor,
            Width = 18,
            Height = 28,
            // Visual only: dark key with the arrow in the team colour (was a bright solid block).
            Background = new SolidBrush(new Color(38, 45, 57)),
            OverBackground = new SolidBrush(new Color(58, 67, 82)),
            PressedBackground = new SolidBrush(panelColor * 0.45f),
            Border = new SolidBrush(panelColor * 0.6f),
            Margin = new Thickness(2, 0, 0, 0),
            BorderThickness = new Thickness(1),
            Visible = true,
            Enabled = true,
            Content = new Label
            {
                Text = "↑",
                TextColor = panelColor,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        upArrowButton.Click += (s, a) =>
        {
            Globals.Log("upArrowButton.Click(): " + color + " " + otherColor);
            string currentTreaty = gcGame.Client.GameState.Factions.GetCurrentTreaty(color, otherColor);
            string currentProposedTreaty = gcGame.Client.GameState.Factions.ColorToFaction[color].GetProposedTreatyForColor(otherColor);
            // Get the next treaty level based on current treaty
            string nextTreaty = getNextTreatyLevel(currentTreaty);
            string previousTreaty = getPreviousTreatyLevel(currentTreaty);
            Globals.Log("downArrowButton.Click(): currentTreaty=" + currentTreaty + ", currentProposedTreaty=" + currentProposedTreaty + ", previousTreaty=" + previousTreaty + ", nextTreaty=" + nextTreaty);
            if (currentProposedTreaty.Equals(previousTreaty) && !currentTreaty.Equals(previousTreaty))
                nextTreaty = currentTreaty;
            Globals.Log("downArrowButton.Click(): nextTreaty=" + nextTreaty);
            // Create and send action to server
            SetProposedTreatyAction action = new SetProposedTreatyAction();
            action.ClassType = "GlobalConquest.Actions.SetProposedTreatyAction";
            action.ClientIdentifier = gcGame.Client?.ClientIdentifier;
            action.FactionColor = color;
            action.OtherFactionColor = otherColor;
            action.ProposedTreaty = nextTreaty;
            if (gcGame.Client != null && action.ClientIdentifier != null)
            {
                Globals.Log("Sending action to server: " + action.ClientIdentifier + " " + action.FactionColor + " " + action.OtherFactionColor + " " + action.ProposedTreaty);
                gcGame.Client.SendAction(action.ClientIdentifier, action);
                gcGame.Client.GameState.Factions.ColorToFaction[color].ColorToProposedTreaty[otherColor] = nextTreaty;
                drawTreatiesForColor(getPanelForColor(color), color);
            }
        };
        return upArrowButton;
    }

    private Button createDownArrowButton(string color, string otherColor, Color panelColor)
    {
        Globals.Log("createDownArrowButton(): " + color + " " + otherColor);
        Button downArrowButton = new Button()
        {
            Id = "downArrowButton_" + color + "_" + otherColor,
            Width = 18,
            Height = 28,
            // Visual only: dark key with the arrow in the team colour (was a bright solid block).
            Background = new SolidBrush(new Color(38, 45, 57)),
            OverBackground = new SolidBrush(new Color(58, 67, 82)),
            PressedBackground = new SolidBrush(panelColor * 0.45f),
            Border = new SolidBrush(panelColor * 0.6f),
            Margin = new Thickness(2, 0, 0, 0),
            BorderThickness = new Thickness(1),
            Visible = true,
            Enabled = true,
            Content = new Label
            {
                Text = "↓",
                TextColor = panelColor,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        downArrowButton.Click += (s, a) =>
        {
            Globals.Log("downArrowButton.Click(): " + color + " " + otherColor);
            string currentTreaty = gcGame.Client.GameState.Factions.GetCurrentTreaty(color, otherColor);
            string currentProposedTreaty = gcGame.Client.GameState.Factions.ColorToFaction[color].GetProposedTreatyForColor(otherColor);
            // Get the previous treaty level based on current treaty
            string previousTreaty = getPreviousTreatyLevel(currentTreaty);
            string nextTreaty = getNextTreatyLevel(currentTreaty);
            Globals.Log("downArrowButton.Click(): currentTreaty=" + currentTreaty + ", currentProposedTreaty=" + currentProposedTreaty + ", previousTreaty=" + previousTreaty + ", nextTreaty=" + nextTreaty);
            if (currentProposedTreaty.Equals(nextTreaty) && !currentTreaty.Equals(nextTreaty))
                previousTreaty = currentTreaty;
            Globals.Log("downArrowButton.Click(): previousTreaty=" + previousTreaty);
            // Create and send action to server
            SetProposedTreatyAction action = new SetProposedTreatyAction();
            action.ClassType = "GlobalConquest.Actions.SetProposedTreatyAction";
            action.ClientIdentifier = gcGame.Client?.ClientIdentifier;
            action.FactionColor = color;
            action.OtherFactionColor = otherColor;
            action.ProposedTreaty = previousTreaty;
            if (gcGame.Client != null && action.ClientIdentifier != null)
            {
                Globals.Log("Sending action to server: " + action.ClientIdentifier + " " + action.FactionColor + " " + action.OtherFactionColor + " " + action.ProposedTreaty);
                gcGame.Client.SendAction(action.ClientIdentifier, action);
            }
        };
        return downArrowButton;
    }

    private VerticalStackPanel getPanelForColor(string color)
    {
        VerticalStackPanel panel = null;
        if (color.Equals(AMBER))
            panel = amberPanel;
        if (color.Equals(OCHER))
            panel = ocherPanel;
        if (color.Equals(MAGENTA))
            panel = magentaPanel;
        if (color.Equals(CYAN))
            panel = cyanPanel;
        return panel;
    }
}
