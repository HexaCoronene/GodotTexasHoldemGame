using System;
using Godot;
using TexasHoldem.Core;
using ActionType = TexasHoldem.Core.ActionType;

namespace TexasHoldem.UI;

public partial class TableController : CanvasLayer
{
    private GameEngine _engine = null!;
    private bool _humanTurn;

    private ColorRect _tableBg = null!;
    private HBoxContainer _communityCards = null!;
    private Label _potLabel = null!;
    private Label _phaseLabel = null!;
    private readonly PlayerSpotUI[] _spots = new PlayerSpotUI[6];
    private HBoxContainer _controlsPanel = null!;
    private Button _foldBtn = null!, _checkBtn = null!, _callBtn = null!, _raiseBtn = null!;
    private SpinBox _raiseInput = null!;
    private RichTextLabel _logDisplay = null!;
    private Panel _winnerOverlay = null!;
    private Label _winnerLabel = null!, _winnerHandLabel = null!;
    private Button _newGameBtn = null!;

    public override void _Ready()
    {
        BuildUI();
        _engine = new GameEngine();
        _engine.StateChanged += OnStateChanged;
        _engine.MessageLogged += msg => CallDeferred("AppendLog", msg);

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
        // Full-screen dark background
        var bg = new ColorRect { Color = new Color(0.1f, 0.1f, 0.18f) };
        bg.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(bg);

        // Green table: X=140 Y=0, 1000x460
        _tableBg = new ColorRect { Color = new Color(0.12f, 0.35f, 0.2f) };
        _tableBg.OffsetLeft = 140; _tableBg.OffsetTop = 0;
        _tableBg.OffsetRight = 1140; _tableBg.OffsetBottom = 460;
        AddChild(_tableBg);

        // Community cards (centered, Y=165)
        _communityCards = new HBoxContainer();
        _communityCards.OffsetLeft = 460; _communityCards.OffsetTop = 165;
        for (int i = 0; i < 5; i++)
            _communityCards.AddChild(CreateCardSlot());
        AddChild(_communityCards);

        // Pot label
        _potLabel = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _potLabel.OffsetLeft = 540; _potLabel.OffsetTop = 272;
        _potLabel.OffsetRight = 740; _potLabel.OffsetBottom = 296;
        _potLabel.AddThemeColorOverride("font_color", new Color(1f, 0.84f, 0f));
        _potLabel.AddThemeFontSizeOverride("font_size", 18);
        AddChild(_potLabel);

        // Phase label
        _phaseLabel = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _phaseLabel.OffsetLeft = 540; _phaseLabel.OffsetTop = 132;
        _phaseLabel.OffsetRight = 740; _phaseLabel.OffsetBottom = 152;
        _phaseLabel.AddThemeColorOverride("font_color", new Color(1, 1, 1, 0.6f));
        _phaseLabel.AddThemeFontSizeOverride("font_size", 13);
        AddChild(_phaseLabel);

        // Player seats around the table
        float[][] seatPos = [
            [560, 5],     // 0: top-center
            [980, 60],    // 1: top-right
            [1120, 205],  // 2: right
            [560, 330],   // 3: bottom (human)
            [40, 205],    // 4: left
            [180, 60],    // 5: top-left
        ];
        for (int i = 0; i < 6; i++)
        {
            _spots[i] = new PlayerSpotUI();
            _spots[i].Container.OffsetLeft = seatPos[i][0];
            _spots[i].Container.OffsetTop = seatPos[i][1];
            AddChild(_spots[i].Container);
        }

        // Controls panel (below table)
        _controlsPanel = new HBoxContainer();
        _controlsPanel.OffsetLeft = 360; _controlsPanel.OffsetTop = 475;
        _controlsPanel.AddThemeConstantOverride("separation", 12);

        _foldBtn = MakeButton("Fold", 0.78f, 0.16f, 0.16f);
        _checkBtn = MakeButton("Check", 0.27f, 0.35f, 0.39f);
        _callBtn = MakeButton("Call", 0.08f, 0.4f, 0.75f);
        _raiseInput = new SpinBox { MinValue = 20, MaxValue = 1000, Value = 40, Step = 10, CustomMinimumSize = new Vector2(70, 0) };
        _raiseBtn = MakeButton("Raise", 0.9f, 0.32f, 0f);

        _controlsPanel.AddChild(_foldBtn);
        _controlsPanel.AddChild(_checkBtn);
        _controlsPanel.AddChild(_callBtn);
        _controlsPanel.AddChild(_raiseInput);
        _controlsPanel.AddChild(_raiseBtn);
        AddChild(_controlsPanel);

        // Log
        _logDisplay = new RichTextLabel { ScrollFollowing = true };
        _logDisplay.OffsetLeft = 40; _logDisplay.OffsetTop = 530;
        _logDisplay.OffsetRight = 1240; _logDisplay.OffsetBottom = 715;
        AddChild(_logDisplay);

        // Winner overlay
        _winnerOverlay = new Panel();
        _winnerOverlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _winnerOverlay.Modulate = new Color(0, 0, 0, 0.7f);
        _winnerOverlay.Hide();
        AddChild(_winnerOverlay);

        var winVBox = new VBoxContainer();
        winVBox.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        _winnerLabel = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _winnerLabel.AddThemeFontSizeOverride("font_size", 28);
        _winnerLabel.AddThemeColorOverride("font_color", new Color(1f, 0.84f, 0f));
        _winnerHandLabel = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _winnerHandLabel.AddThemeFontSizeOverride("font_size", 16);
        _newGameBtn = MakeButton("New Game", 0.18f, 0.49f, 0.2f);
        winVBox.AddChild(_winnerLabel);
        winVBox.AddChild(_winnerHandLabel);
        winVBox.AddChild(_newGameBtn);
        _winnerOverlay.AddChild(winVBox);
    }

    private static Panel CreateCardSlot()
    {
        return new Panel { CustomMinimumSize = new Vector2(60, 88) };
    }

    private static Button MakeButton(string text, float r, float g, float b)
    {
        var btn = new Button { Text = text, CustomMinimumSize = new Vector2(90, 36) };
        var style = new StyleBoxFlat { BgColor = new Color(r, g, b) };
        style.SetCornerRadiusAll(18);
        btn.AddThemeStyleboxOverride("normal", style);
        return btn;
    }

    // ---- Game Flow ----

    private void StartNewGame()
    {
        _winnerOverlay!.Hide();
        _logDisplay!.Clear();
        _engine = new GameEngine();
        _engine.StateChanged += OnStateChanged;
        _engine.MessageLogged += msg => CallDeferred("AppendLog", msg);
        _engine.DealerIndex = new Random().Next(6);
        _engine.StartHand();
        ResumeGame();
    }

    private void ResumeGame()
    {
        RefreshPlayerSpots();
        RefreshCommunityCards();
        RefreshLabels();

        if (_engine.RoundComplete) { ShowWinner(); return; }

        for (int s = 0; s < 20; s++)
        {
            var p = _engine.ActivePlayer;
            if (p.Folded || p.AllIn || p.Chips <= 0)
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
                if (_engine.RoundComplete) return;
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
            var slot = _communityCards!.GetChild<Panel>(i);
            foreach (var child in slot.GetChildren()) child.QueueFree();
            if (i < _engine.CommunityCards.Count)
                slot.AddChild(MakeCard(_engine.CommunityCards[i]));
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
            bool showBacks = !showCards && (p.Chips > 0 || p.AllIn);

            spot.NameLabel.Text = p.Name + (isDealer ? " [D]" : "");
            spot.NameLabel.AddThemeColorOverride("font_color", isActive ? new Color(1f, 0.84f, 0f) : Colors.White);
            spot.ChipsLabel.Text = $"${p.Chips}";
            spot.BetLabel.Text = p.CurrentBet > 0 ? $"Bet: {p.CurrentBet}" : "";
            spot.StatusLabel.Text = p.LastAction;
            spot.Container.Modulate = p.Folded ? new Color(1, 1, 1, 0.3f) : Colors.White;

            spot.ClearCards();
            if (showCards)
                foreach (var c in p.HoleCards) spot.AddCard(MakeCard(c));
            else if (showBacks)
                for (int j = 0; j < 2; j++) spot.AddCard(MakeCardBack());
        }
    }

    private void RefreshLabels()
    {
        _potLabel!.Text = $"Pot: {_engine.Pot}";
        _phaseLabel!.Text = _engine.Phase switch
        {
            GamePhase.PreFlop => "PRE-FLOP", GamePhase.Flop => "FLOP",
            GamePhase.Turn => "TURN", GamePhase.River => "RIVER",
            GamePhase.Showdown => "SHOWDOWN", _ => ""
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

        _foldBtn!.Visible = canFold; _checkBtn!.Visible = canCheck;
        _callBtn!.Visible = canCall; _callBtn.Text = callAmt > 0 ? $"Call ({callAmt})" : "Call";
        _raiseBtn!.Visible = canRaise; _raiseInput!.Visible = canRaise;
        _raiseInput.MinValue = minRaise; _raiseInput.Value = minRaise;
        _raiseInput.Step = _engine.MinRaise;
    }

    private void DisableControls()
    {
        _foldBtn!.Visible = _checkBtn!.Visible = _callBtn!.Visible = _raiseBtn!.Visible = _raiseInput!.Visible = false;
    }

    private void ShowWinner()
    {
        if (_engine.Winners.Count > 0)
        {
            _winnerLabel!.Text = $"{_engine.Winners[0].Name} Wins!";
            _winnerHandLabel!.Text = _engine.WinReason;
            _winnerOverlay!.Show();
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
        var panel = new Panel { CustomMinimumSize = new Vector2(56, 82) };
        var style = new StyleBoxFlat
        {
            BgColor = Colors.White, BorderWidthLeft = 1, BorderWidthTop = 1,
            BorderWidthRight = 1, BorderWidthBottom = 1, BorderColor = new Color(0, 0, 0, 0.2f)
        };
        style.SetCornerRadiusAll(6);
        panel.AddThemeStyleboxOverride("panel", style);

        var color = card.IsRed ? new Color(0.85f, 0.15f, 0.15f) : Colors.Black;
        var sym = card.SuitSymbol;

        var topLabel = new Label { Text = $"{card.RankString}{sym}" };
        topLabel.OffsetLeft = 3; topLabel.OffsetTop = 2;
        topLabel.AddThemeColorOverride("font_color", color);
        topLabel.AddThemeFontSizeOverride("font_size", 15);
        panel.AddChild(topLabel);

        var centerLabel = new Label { Text = sym };
        centerLabel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        centerLabel.AddThemeColorOverride("font_color", color);
        centerLabel.AddThemeFontSizeOverride("font_size", 28);
        panel.AddChild(centerLabel);

        return panel;
    }

    private static Panel MakeCardBack()
    {
        var panel = new Panel { CustomMinimumSize = new Vector2(56, 82) };
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.05f, 0.28f, 0.63f),
            BorderWidthLeft = 2, BorderWidthTop = 2,
            BorderWidthRight = 2, BorderWidthBottom = 2, BorderColor = Colors.White
        };
        style.SetCornerRadiusAll(6);
        panel.AddThemeStyleboxOverride("panel", style);
        return panel;
    }
}

public class PlayerSpotUI
{
    public Control Container { get; }
    public Label NameLabel { get; }
    public Label ChipsLabel { get; }
    public Label BetLabel { get; }
    public Label StatusLabel { get; }
    private readonly HBoxContainer _cardsContainer;

    public PlayerSpotUI()
    {
        Container = new VBoxContainer { CustomMinimumSize = new Vector2(120, 0) };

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
