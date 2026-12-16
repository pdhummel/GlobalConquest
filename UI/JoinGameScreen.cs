using System.Windows;
using GlobalConquest.Actions;
using static GameConstants;
using static GlobalConquest.Factions;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Myra;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.TextureAtlases;
using Myra.Graphics2D.UI;
using Button = Myra.Graphics2D.UI.Button;
using Image = Myra.Graphics2D.UI.Image;
using Label = Myra.Graphics2D.UI.Label;
using SolidBrush = Myra.Graphics2D.Brushes.SolidBrush;
using TextBox = Myra.Graphics2D.UI.TextBox;
using Thickness = Myra.Graphics2D.Thickness;
using HorizontalAlignment = Myra.Graphics2D.UI.HorizontalAlignment;
using Panel = Myra.Graphics2D.UI.Panel;
using Microsoft.Xna.Framework.Audio;

namespace GlobalConquest.UI;

public class JoinGameScreen
{
    Game game;
    Grid grid;
    ConquestMenu conquestMenu;
    Label joinGameLabel = new Label();
    Label observerOnlyLabel = new Label();
    CheckButton observerOnlyCheckButton = new CheckButton();
    Label gameSpeedLabel = new Label();
    ComboView gameSpeedComboView = new ComboView();
    Label soundVolumeLabel = new Label();
    TextBox soundVolumeTextBox = new TextBox();

    Label hostIpLabel = new Label();
    TextBox hostIpTextBox = new TextBox();
    Label portLabel = new Label();
    TextBox portTextBox = new TextBox();
    Label nameLabel = new Label();
    TextBox nameTextBox = new TextBox();
    Label fightingForceLabel = new Label();
    ComboView fightingForceComboView = new ComboView();
    Button okButton;
    Button cancelButton;
    Image gcImage = new Image();
    MainGameScreen mainGameScreen;
    // Visual only: the setup card, and the chosen team's icon next to the team picker
    VerticalStackPanel? card;
    Image teamImage = new Image { Width = 60, Height = 42 };
    static readonly string[] teamIcons = { "amber-array", "ocher-order", "magenta-mob", "cyan-circle" };



    public JoinGameScreen(ConquestMenu conquestMenu, Game game, Grid grid)
    {
        this.conquestMenu = conquestMenu;
        this.game = game;
        this.grid = grid;
        okButton = new Button()
        {
            Id = "okButton",
            Content = new Label
            {
                Text = "Ok",
                Width = 75,
                Border = new SolidBrush("#808000FF"),
                BorderThickness = new Thickness(2)
            }
        };
        cancelButton = new Button()
        {
            Id = "cancelButton",
            Content = new Label
            {
                Text = "Cancel",
                Width = 75,
                Border = new SolidBrush("#808000FF"),
                BorderThickness = new Thickness(2)
            }
        };
    }

    public void LoadContent()
    {
        ((GlobalConquestGame)game).JoinGameScreen = this;

        Texture2D gcTexture = game.Content.Load<Texture2D>("GC-cropped-intro_000");
        var textureRegion = new TextureRegion(gcTexture);
        gcImage.Renderable = textureRegion;

        joinGameLabel.Id = "joinGameLabel";
        joinGameLabel.Text = "JOIN A GAME";

        observerOnlyLabel.Id = "observerOnlyLabel";
        observerOnlyLabel.Text = "Observer only";

        gameSpeedLabel.Id = "gameSpeedLabel";
        gameSpeedLabel.Text = "Game speed";

        hostIpLabel.Id = "hostIpLabel";
        hostIpLabel.Text = "Host address";
        hostIpLabel.HorizontalAlignment = Myra.Graphics2D.UI.HorizontalAlignment.Right;

        hostIpTextBox.Id = "hostIPTextBox";
        hostIpTextBox.Width = 150;
        hostIpTextBox.Text = "127.0.0.1";
        hostIpTextBox.Border = new SolidBrush("#808000FF");
        hostIpTextBox.BorderThickness = new Thickness(2);

        portLabel.Id = "portLabel";
        portLabel.Text = "Port";
        portLabel.HorizontalAlignment = Myra.Graphics2D.UI.HorizontalAlignment.Right;

        portTextBox.Id = "portTextBox";
        portTextBox.Width = 50;
        portTextBox.Text = "5005";
        portTextBox.Border = new SolidBrush("#808000FF");
        portTextBox.BorderThickness = new Thickness(2);

        nameLabel.Id = "nameLabel";
        nameLabel.Text = "Your name";
        nameLabel.HorizontalAlignment = Myra.Graphics2D.UI.HorizontalAlignment.Right;

        nameTextBox.Id = "nameTextBox";
        nameTextBox.Width = 200;
        string currentUser = Environment.UserName;
        nameTextBox.Text = currentUser;
        nameTextBox.Border = new SolidBrush("#808000FF");
        nameTextBox.BorderThickness = new Thickness(2);

        fightingForceLabel.Id = "fightingForceLabel";
        fightingForceLabel.Text = "Team";
        fightingForceLabel.HorizontalAlignment = Myra.Graphics2D.UI.HorizontalAlignment.Right;
        fightingForceComboView.Id = "fightingForceComboView";
        fightingForceComboView.Border = new SolidBrush("#808000FF");
        fightingForceComboView.BorderThickness = new Thickness(2);

        Label amberArrayLabel = new Label();
        amberArrayLabel.Text = FACTION_AMBER_ARRAY;
        Label ochreOrderLabel = new Label();
        ochreOrderLabel.Text = FACTION_OCHER_ORDER;
        Label magentaMobLabel = new Label();
        magentaMobLabel.Text = FACTION_MAGENTA_MOB;
        Label cyanCircleLabel = new Label();
        cyanCircleLabel.Text = FACTION_CYAN_CIRCLE;
        fightingForceComboView.Widgets.Add(amberArrayLabel);
        fightingForceComboView.Widgets.Add(ochreOrderLabel);
        fightingForceComboView.Widgets.Add(magentaMobLabel);
        fightingForceComboView.Widgets.Add(cyanCircleLabel);
        fightingForceComboView.SelectedIndex = 0;
        fightingForceComboView.SelectedIndexChanged += (s, a) => updateTeamImage();   // visual only

        Label snailLabel = new Label();
        snailLabel.Text = "snail";
        Label turtleLabel = new Label();
        turtleLabel.Text = "turtle";
        Label rabbitLabel = new Label();
        rabbitLabel.Text = "rabbit";
        Label jaguarLabel = new Label();
        jaguarLabel.Text = "jaguar";
        Label falconLabel = new Label();
        falconLabel.Text = "falcon";
        gameSpeedComboView.Widgets.Add(snailLabel);
        gameSpeedComboView.Widgets.Add(turtleLabel);
        gameSpeedComboView.Widgets.Add(rabbitLabel);
        gameSpeedComboView.Widgets.Add(jaguarLabel);
        gameSpeedComboView.Widgets.Add(falconLabel);
        gameSpeedComboView.SelectedIndex = 2;

        soundVolumeLabel.Id = "soundVolumeLabel";
        soundVolumeLabel.Text = "Sound volume";
        soundVolumeLabel.HorizontalAlignment = HorizontalAlignment.Right;
        soundVolumeTextBox.Id = "soundVolumeTextBox";
        soundVolumeTextBox.Text = "50";
        soundVolumeTextBox.Width = 50;
        soundVolumeTextBox.Border = new SolidBrush("#808000FF");
        soundVolumeTextBox.BorderThickness = new Thickness(2);

        cancelButton.Click += cancelButtonClicked;
        okButton.Click += okButtonClicked;

    }

    public void show()
    {
        VerticalStackPanel verticalStackPanel = (VerticalStackPanel)grid.Widgets[0];
        // Visual only: a smaller logo and one card with the same fields, grouped and hinted.
        gcImage.Width = 420;
        gcImage.Height = 130;
        gcImage.HorizontalAlignment = HorizontalAlignment.Center;
        verticalStackPanel.Widgets.Add(gcImage);
        gcImage.Visible = true;

        const int width = 468;
        FormKit.Input(nameTextBox, 200);
        FormKit.Input(hostIpTextBox, 200);
        FormKit.Input(portTextBox, 84);
        FormKit.Input(soundVolumeTextBox, 84);
        FormKit.Select(fightingForceComboView, 170);
        FormKit.Select(gameSpeedComboView, 150);
        card = FormKit.Card(width + 52);

        joinGameLabel.RemoveFromParent();
        joinGameLabel.Visible = true;
        joinGameLabel.HorizontalAlignment = HorizontalAlignment.Left;
        card.Widgets.Add(FormKit.Title(joinGameLabel, "JOIN A GAME"));

        card.Widgets.Add(FormKit.Section("YOU"));
        card.Widgets.Add(FormKit.Row(width, nameLabel, nameTextBox));
        updateTeamImage();
        card.Widgets.Add(FormKit.Row(width, fightingForceLabel, FormKit.Inline(teamImage, fightingForceComboView), 54));
        card.Widgets.Add(FormKit.Section("SERVER", 10));
        card.Widgets.Add(FormKit.Row(width, hostIpLabel, hostIpTextBox));
        card.Widgets.Add(FormKit.Row(width, portLabel, portTextBox));
        card.Widgets.Add(FormKit.Row(width, FormKit.WithHint(observerOnlyLabel, "Watch without playing", below: true), observerOnlyCheckButton, 50));
        card.Widgets.Add(FormKit.Section("PLAY", 10));
        card.Widgets.Add(FormKit.Row(width, FormKit.WithHint(gameSpeedLabel, "snail (slowest) to falcon (fastest)", below: true), gameSpeedComboView, 50));
        card.Widgets.Add(FormKit.Row(width, FormKit.WithHint(soundVolumeLabel, "0 to 100"), soundVolumeTextBox));

        card.Widgets.Add(FormKit.Divider(width));
        FormKit.Button(cancelButton, "BACK", primary: false);
        FormKit.Button(okButton, "JOIN GAME", primary: true);
        card.Widgets.Add(FormKit.Buttons(cancelButton, okButton));
        verticalStackPanel.Widgets.Add(card);

        verticalStackPanel.AcceptsKeyboardFocus = true;
        verticalStackPanel.SetKeyboardFocus();

    }

    public void hide()
    {
        gcImage.Visible = false;
        joinGameLabel.Visible = false;
        observerOnlyLabel.Visible = false;
        observerOnlyCheckButton.Visible = false;
        hostIpLabel.Visible = false;
        hostIpTextBox.Visible = false;
        portLabel.Visible = false;
        portTextBox.Visible = false;
        nameLabel.Visible = false;
        nameTextBox.Visible = false;
        fightingForceLabel.Visible = false;
        fightingForceComboView.Visible = false;
        gameSpeedLabel.Visible = false;
        gameSpeedComboView.Visible = false;
        soundVolumeLabel.Visible = false;
        soundVolumeTextBox.Visible = false;
        okButton.Visible = false;
        cancelButton.Visible = false;

        gcImage.RemoveFromParent();
        joinGameLabel.RemoveFromParent();
        observerOnlyLabel.RemoveFromParent();
        observerOnlyCheckButton.RemoveFromParent();
        hostIpLabel.RemoveFromParent();
        hostIpTextBox.RemoveFromParent();
        portLabel.RemoveFromParent();
        portTextBox.RemoveFromParent();
        nameLabel.RemoveFromParent();
        nameTextBox.RemoveFromParent();
        fightingForceLabel.RemoveFromParent();
        fightingForceComboView.RemoveFromParent();
        gameSpeedLabel.RemoveFromParent();
        gameSpeedComboView.RemoveFromParent();
        soundVolumeLabel.RemoveFromParent();
        soundVolumeLabel.RemoveFromParent();
        okButton.RemoveFromParent();
        cancelButton.RemoveFromParent();
        teamImage.RemoveFromParent();
        card?.RemoveFromParent();   // visual: the setup card itself
        card = null;
    }

    // Visual only: show the icon of the team picked in the team picker.
    private void updateTeamImage()
    {
        int index = fightingForceComboView.SelectedIndex ?? 0;
        if (index < 0 || index >= teamIcons.Length)
            index = 0;
        Texture2D? texture = ((GlobalConquestGame)game).GetTexture(teamIcons[index]);
        if (texture != null)
            teamImage.Renderable = new TextureRegion(texture);
    }

    private void addPanelRow(VerticalStackPanel verticalStackPanel, Label label, Widget widget)
    {
        var panel = new Panel();
        panel.Width = 350;
        panel.MaxWidth = 350;
        verticalStackPanel.Widgets.Add(panel);
        panel.Widgets.Add(label);
        label.Visible = true;
        label.HorizontalAlignment = HorizontalAlignment.Left;
        widget.HorizontalAlignment = HorizontalAlignment.Right;
        panel.Widgets.Add(widget);
        widget.Visible = true;
    }


    private void cancelButtonClicked(object? sender, EventArgs e)
    {
        this.hide();
        conquestMenu.LoadContent();
    }

    private void okButtonClicked(object? sender, EventArgs e)
    {
        GameSettings gameSettings = new GameSettings();
        GlobalConquestGame gcGame = (GlobalConquestGame)game;
        gcGame.Client = new Client(gcGame);
        GameState gameState = gcGame.Client.GameState;
        JoinGameValues joinGameValues = new JoinGameValues();
        bool isValid = true;
        if (observerOnlyCheckButton.IsChecked)
        {
            joinGameValues.IsObserverOnly = true;
            gcGame.Client.IsObserverOnly = true;
        }
        try
        {
            joinGameValues.Port = validateTextBoxInteger(portLabel.Text, portTextBox, 1024, 49151);
            joinGameValues.SoundVolume = validateTextBoxInteger(soundVolumeLabel.Text, soundVolumeTextBox, 0, 100);
        }
        catch(Exception ex)
        {
            isValid = false;
        }
        joinGameValues.HostIp = hostIpTextBox.Text;
        joinGameValues.Name = nameTextBox.Text;
        joinGameValues.FactionName = ((Label)fightingForceComboView.SelectedItem).Text;
        joinGameValues.setGameExecutionSpeed(((Label)gameSpeedComboView.SelectedItem).Text);
        gcGame.Client.JoinGameValues = joinGameValues;
        gcGame.MyJoinGameValues = joinGameValues;
        SoundEffect.MasterVolume = (float)joinGameValues.SoundVolume / 100f;

        // depends on joinGameValues
        mainGameScreen = new MainGameScreen(game, grid);
        mainGameScreen.LoadContent();

        if (isValid)
        {
            this.hide();
            gcGame.Client.Connect(joinGameValues, "GlobalConquest");
            gcGame.MyJoinGameValues = joinGameValues;
            mainGameScreen.show();
        }
    }


    private int validateTextBoxInteger(string fieldName, TextBox textBox, int min, int max)
    {
        int number = 0;
        bool isValid = true;
        try 
        {
            number = (Int32.Parse(textBox.Text));
            if (number < min || number > max)
            {
                isValid = false;
                showMessage(fieldName + " must have a value between " + min + " and " + max + ".");
            }
        }
        catch(Exception e) 
        {
            isValid = false;
            showMessage("Could not parse " + fieldName + ".");
        }
        if (!isValid)
        {
            throw new Exception(fieldName + " was not valid.");
        }
        return number;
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


}
