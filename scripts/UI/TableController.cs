using System;
using Godot;
using TexasHoldem.Core;
using ActionType = TexasHoldem.Core.ActionType;

namespace TexasHoldem.UI;

public partial class TableController : Node2D
{
    private GameEngine _engine = null!;
    private bool _humanTurn;

    // UI nodes (created in code)
    private ColorRect _tableBg = null!;
    private HBoxContainer _communityContainer = null!;
    private Label _potLabel = null!;
    private Label _phaseLabel = null!;
    private Control _playerContainer = null!;
    private readonly PlayerSpotUI[] _spots = new PlayerSpotUI[6];
    private Control _controlsPanel = null!;
    private Button _foldBtn = null!, _checkBtn = null!, _callBtn = null!, _raiseBtn = null!;
    private SpinBox _raiseInput = null!;
    private RichTextLabel _logDisplay = null!;
    private Control _winnerOverlay = null!;
    private Label _winnerLabel = null!, _winnerHandLabel = null!;
    private Button _newGameBtn = null!;

    // Layout constants
    private const int TableW = 1100, TableH = 560;
    private static readonly Vector2[] SeatPositions = [
        new(550, 45),     // 0: top-center
        new(940, 120),    // 1: top-right
        new(1040, 310),   // 2: right
        new(550, 510),    // 3: bottom (human)
        new(60, 310),     // 4: left
        new(160, 120),    // 5: top-left
    ];

    public override void _Ready()
    {
        BuildUI();
        _engine = new GameEngine();
        _engine.StateChanged += OnStateChanged;
        _engine.MessageLogged += msg => CallDeferred(nameof(AppendLog), msg);

        _foldBtn.Pressed += () => OnHumanAction(ActionType.Fold, 0);
        _checkBtn.Pressed += () => OnHumanAction(ActionType.Check, 0);
        _callBtn.Pressed += () => OnHumanAction(ActionType.Call, 0);
        _raiseBtn.Pressed += () => OnHumanAction(ActionType.Raise, (int)_raiseInput.Value);
        _newGameBtn.Pressed += StartNewGame;

        StartNewGame();
    }

    // ---- Scene Builder ----

    private void BuildUI()
    {
        // Dark background
        var bg = new ColorRect();
        bg.Color = new Color(0.1f, 0.1f, 0.18f);
        bg.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(bg);

        // Table (green oval)
        _tableBg = new ColorRect();
        _tableBg.Color = new Color(0.1f, 0.32f, 0.18f);
        _tableBg.Position = new Vector2(50, 10);
        _tableBg.Size = new Vector2(TableW, TableH);
        AddChild(_tableBg);

        // Community cards area (center of table)
        _communityContainer = new HBoxContainer();
        _communityContainer.Position = new Vector2(375, 230);
        for (int i = 0; i < 5; i++)
        {
            var slot = new Panel();
            slot.CustomMinimumSize = new Vector2(60, 88);
            _communityContainer.AddChild(slot);
        }
        AddChild(_communityContainer);

        // Pot label
        _potLabel = new Label();
        _potLabel.Position = new Vector2(490, 340);
        _potLabel.AddThemeColorOverride("font_color", new Color(1f, 0.84f, 0f));
        _potLabel.AddThemeFontSizeOverride("font_size", 18);
        AddChild(_potLabel);

        // Phase label
        _phaseLabel = new Label();
        _phaseLabel.Position = new Vector2(490, 200);
        _phaseLabel.AddThemeColorOverride("font_color", new Color(1, 1, 1, 0.6f));
        _phaseLabel.AddThemeFontSizeOverride("font_size", 14);
        AddChild(_phaseLabel);

        // Player spots
        _playerContainer = new Control();
        AddChild(_playerContainer);
        for (int i = 0; i < 6; i++)
        {
            _spots[i] = new PlayerSpotUI();
            _spots[i].Container.Position = SeatPositions[i];
            _playerContainer.AddChild(_spots[i].Container);
        }

        // Action controls (bottom)
        _controlsPanel = new HBoxContainer();
        _controlsPanel.Position = new Vector2(350, 590);
        _controlsPanel.AddThemeConstantOverride("separation", 12);

        _foldBtn = MakeButton("Fold", 0.78f, 0.16f, 0.16f);
        _checkBtn = MakeButton("Check", 0.27f, 0.35f, 0.39f);
        _callBtn = MakeButton("Call", 0.08f, 0.4f, 0.75f);
        _raiseInput = new SpinBox();
        _raiseInput.MinValue = 20;
        _raiseInput.MaxValue = 1000;
        _raiseInput.Value = 40;
        _raiseInput.Step = 10;
        _raiseInput.CustomMinimumSize = new Vector2(70, 0);
        _raiseBtn = MakeButton("Raise", 0.9f, 0.32f, 0f);

        _controlsPanel.AddChild(_foldBtn);
        _controlsPanel.AddChild(_checkBtn);
        _controlsPanel.AddChild(_callBtn);
        _controlsPanel.AddChild(_raiseInput);
        _controlsPanel.AddChild(_raiseBtn);
        AddChild(_controlsPanel);

        // Log
        _logDisplay = new RichTextLabel();
        _logDisplay.Position = new Vector2(50, 650);
        _logDisplay.Size = new Vector2(1000, 100);
        _logDisplay.ScrollFollowing = true;
        AddChild(_logDisplay);

        // Winner overlay
        _winnerOverlay = new Panel();
        _winnerOverlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _winnerOverlay.Modulate = new Color(0, 0, 0, 0.7f);
        _winnerOverlay.Visible = false;
        AddChild(_winnerOverlay);

        var winBox = new VBoxContainer();
        winBox.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        _winnerLabel = new Label();
        _winnerLabel.AddThemeFontSizeOverride("font_size", 28);
        _winnerLabel.AddThemeColorOverride("font_color", new Color(1f, 0.84f, 0f));
        _winnerHandLabel = new Label();
        _winnerHandLabel.AddThemeFontSizeOverride("font_size", 16);
        _newGameBtn = MakeButton("New Game", 0.18f, 0.49f, 0.2f);
        winBox.AddChild(_winnerLabel);
        winBox.AddChild(_winnerHandLabel);
        winBox.AddChild(_newGameBtn);
        _winnerOverlay.AddChild(winBox);
    }

    private static Button MakeButton(string text, float r, float g, float b)
    {
        var btn = new Button();
        btn.Text = text;
        btn.CustomMinimumSize = new Vector2(90, 36);
        var style = new StyleBoxFlat();
        style.BgColor = new Color(r, g, b);
        style.CornerRadiusTopLeft = 18;
        style.CornerRadiusTopRight = 18;
        style.CornerRadiusBottomLeft = 18;
        style.CornerRadiusBottomRight = 18;
        btn.AddThemeStyleboxOverride("normal", style);
        return btn;
    }

    // ---- Game Flow ----

    private void StartNewGame()
    {
        _winnerOverlay!.Visible = false;
        _logDisplay!.Clear();
        _engine = new GameEngine();
        _engine.StateChanged += OnStateChanged;
        _engine.MessageLogged += msg => CallDeferred(nameof(AppendLog), msg);
        _engine.DealerIndex = new Random().Next(6);
        _engine.StartHand();
        ResumeGame();
    }

    private void ResumeGame()
    {
        RefreshPlayerSpots();
        RefreshCommunityCards();
        RefreshPotPhase();

        if (_engine.RoundComplete) { ShowWinner(); return; }

        // Skip inactive players
        for (int safety = 0; safety < 20; safety++)
        {
            var player = _engine.ActivePlayer;
            if (player.Folded || player.AllIn || player.Chips <= 0)
            {
                _engine.ActiveIndex = (_engine.ActiveIndex + 1) % _engine.Players.Count;
                if (_engine.RoundComplete) { ShowWinner(); return; }
                continue;
            }
            break;
        }

        var active = _engine.ActivePlayer;
        if (active.IsHuman)
        {
            _humanTurn = true;
            RefreshControls();
        }
        else
        {
            _humanTurn = false;
            DisableControls();
            GetTree().CreateTimer(0.6).Timeout += () =>
            {
                var decision = AI.AIDecision.Decide(active, _engine);
                _engine.HandleAction(active, decision.Type, decision.Amount);
                ResumeGame();
            };
        }
    }

    private void OnHumanAction(ActionType action, int amount)
    {
        if (!_humanTurn || _engine.RoundComplete) return;
        _humanTurn = false;
        _engine.HandleAction(_engine.Players[0], action, amount);
        ResumeGame();
    }

    private void OnStateChanged() { }

    // ---- UI Refresh ----

    private void RefreshCommunityCards()
    {
        for (int i = 0; i < 5; i++)
        {
            var slot = _communityContainer!.GetChild<Panel>(i);
            foreach (var child in slot.GetChildren()) child.QueueFree();
            if (i < _engine.CommunityCards.Count)
            {
                var card = MakeCard(_engine.CommunityCards[i]);
                slot.AddChild(card);
            }
        }
    }

    private void RefreshPlayerSpots()
    {
        for (int i = 0; i < 6; i++)
        {
            var p = _engine.Players[i];
            var spot = _spots[i];
            bool isActive = i == _engine.ActiveIndex && !_engine.RoundComplete;
            bool isDealer = i == _engine.DealerIndex;
            bool showCards = p.IsHuman || _engine.Phase == GamePhase.Showdown;

            spot.NameLabel.Text = p.Name + (isDealer ? " [D]" : "");
            spot.NameLabel.AddThemeColorOverride("font_color", isActive ? new Color(1f, 0.84f, 0f) : Colors.White);
            spot.ChipsLabel.Text = $"${p.Chips}";
            spot.BetLabel.Text = p.CurrentBet > 0 ? $"Bet: {p.CurrentBet}" : "";
            spot.StatusLabel.Text = p.LastAction;
            spot.Container.Modulate = p.Folded ? new Color(1, 1, 1, 0.3f) : Colors.White;

            // Cards
            spot.ClearCards();
            if (showCards && p.HoleCards.Count == 2)
            {
                foreach (var c in p.HoleCards)
                    spot.AddCard(MakeCard(c));
            }
            else if (p.Chips > 0 || p.AllIn)
            {
                for (int j = 0; j < 2; j++)
                    spot.AddCard(MakeCardBack());
            }
        }
    }

    private void RefreshPotPhase()
    {
        _potLabel!.Text = $"Pot: {_engine.Pot}";
        _phaseLabel!.Text = _engine.Phase switch
        {
            GamePhase.PreFlop => "PRE-FLOP",
            GamePhase.Flop => "FLOP",
            GamePhase.Turn => "TURN",
            GamePhase.River => "RIVER",
            GamePhase.Showdown => "SHOWDOWN",
            _ => ""
        };
    }

    private void RefreshControls()
    {
        if (!_humanTurn || _engine.RoundComplete) { DisableControls(); return; }
        var actions = _engine.GetValidActions(_engine.Players[0]);
        bool canFold = false, canCheck = false, canCall = false, canRaise = false;
        int callAmt = 0, minRaise = 0;

        foreach (var (type, amount) in actions)
        {
            switch (type)
            {
                case ActionType.Fold: canFold = true; break;
                case ActionType.Check: canCheck = true; break;
                case ActionType.Call: canCall = true; callAmt = amount; break;
                case ActionType.Raise: canRaise = true; minRaise = amount; break;
            }
        }

        _foldBtn!.Visible = canFold;
        _checkBtn!.Visible = canCheck;
        _callBtn!.Visible = canCall;
        _callBtn.Text = callAmt > 0 ? $"Call ({callAmt})" : "Call";
        _raiseBtn!.Visible = canRaise;
        _raiseInput!.Visible = canRaise;
        _raiseInput.MinValue = minRaise;
        _raiseInput.Value = minRaise;
        _raiseInput.Step = _engine.MinRaise;
    }

    private void DisableControls()
    {
        _foldBtn!.Visible = false;
        _checkBtn!.Visible = false;
        _callBtn!.Visible = false;
        _raiseBtn!.Visible = false;
        _raiseInput!.Visible = false;
    }

    private void ShowWinner()
    {
        if (_engine.Winners.Count > 0)
        {
            _winnerLabel!.Text = $"{_engine.Winners[0].Name} Wins!";
            _winnerHandLabel!.Text = _engine.WinReason;
            _winnerOverlay!.Visible = true;
        }
        DisableControls();
        _newGameBtn!.Visible = true;
    }

    private void AppendLog(string msg)
    {
        _logDisplay!.AppendText(msg + "\n");
    }

    // ---- Card Drawing ----

    private static Panel MakeCard(Card card)
    {
        var panel = new Panel();
        panel.CustomMinimumSize = new Vector2(56, 82);
        var style = new StyleBoxFlat();
        style.BgColor = Colors.White;
        style.CornerRadiusTopLeft = 6;
        style.CornerRadiusTopRight = 6;
        style.CornerRadiusBottomLeft = 6;
        style.CornerRadiusBottomRight = 6;
        style.BorderWidthLeft = 1;
        style.BorderWidthTop = 1;
        style.BorderWidthRight = 1;
        style.BorderWidthBottom = 1;
        style.BorderColor = new Color(0, 0, 0, 0.2f);
        panel.AddThemeStyleboxOverride("panel", style);

        var label = new Label();
        var sym = card.SuitSymbol;
        label.Text = $"{card.RankString}{sym}";
        label.AddThemeColorOverride("font_color", card.IsRed ? new Color(0.8f, 0.15f, 0.15f) : Colors.Black);
        label.AddThemeFontSizeOverride("font_size", 16);
        label.Position = new Vector2(3, 2);
        panel.AddChild(label);

        var center = new Label();
        center.Text = sym;
        center.AddThemeColorOverride("font_color", card.IsRed ? new Color(0.8f, 0.15f, 0.15f) : Colors.Black);
        center.AddThemeFontSizeOverride("font_size", 28);
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        panel.AddChild(center);

        return panel;
    }

    private static Panel MakeCardBack()
    {
        var panel = new Panel();
        panel.CustomMinimumSize = new Vector2(56, 82);
        var style = new StyleBoxFlat();
        style.BgColor = new Color(0.05f, 0.28f, 0.63f);
        style.CornerRadiusTopLeft = 6;
        style.CornerRadiusTopRight = 6;
        style.CornerRadiusBottomLeft = 6;
        style.CornerRadiusBottomRight = 6;
        style.BorderWidthLeft = 2;
        style.BorderWidthTop = 2;
        style.BorderWidthRight = 2;
        style.BorderWidthBottom = 2;
        style.BorderColor = Colors.White;
        panel.AddThemeStyleboxOverride("panel", style);
        return panel;
    }
}

// Helper class for player spot UI
public class PlayerSpotUI
{
    public Control Container { get; }
    public Label NameLabel { get; }
    public Label ChipsLabel { get; }
    public Label BetLabel { get; }
    public Label StatusLabel { get; }
    private readonly Control _cardsContainer;

    public PlayerSpotUI()
    {
        Container = new VBoxContainer();
        Container.CustomMinimumSize = new Vector2(120, 0);

        NameLabel = new Label();
        NameLabel.AddThemeFontSizeOverride("font_size", 12);
        ChipsLabel = new Label();
        ChipsLabel.AddThemeColorOverride("font_color", new Color(1f, 0.84f, 0f));
        ChipsLabel.AddThemeFontSizeOverride("font_size", 11);
        _cardsContainer = new HBoxContainer();
        Container.AddChild(NameLabel);
        Container.AddChild(ChipsLabel);
        Container.AddChild(_cardsContainer);
        BetLabel = new Label();
        BetLabel.AddThemeColorOverride("font_color", new Color(1f, 0.6f, 0f));
        BetLabel.AddThemeFontSizeOverride("font_size", 10);
        StatusLabel = new Label();
        StatusLabel.AddThemeColorOverride("font_color", new Color(1f, 0.32f, 0.32f));
        StatusLabel.AddThemeFontSizeOverride("font_size", 10);
        Container.AddChild(BetLabel);
        Container.AddChild(StatusLabel);
    }

    public void ClearCards()
    {
        foreach (var child in _cardsContainer.GetChildren()) child.QueueFree();
    }

    public void AddCard(Node card) => _cardsContainer.AddChild(card);
}
