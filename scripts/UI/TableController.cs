using System;
using Godot;
using TexasHoldem.Core;
using ActionType = TexasHoldem.Core.ActionType;

namespace TexasHoldem.UI;

public partial class TableController : CanvasLayer
{
    private GameEngine _engine = null!;
    private bool _humanTurn;

    private Panel _tableFelt = null!;
    private HBoxContainer _communityCards = null!;
    private Label _potLabel = null!;
    private Label _phaseLabel = null!;
    private readonly PlayerSpotUI[] _spots = new PlayerSpotUI[6];
    private Panel _controlsBg = null!;
    private HBoxContainer _controlsPanel = null!;
    private Button _foldBtn = null!, _checkBtn = null!, _callBtn = null!, _raiseBtn = null!;
    private SpinBox _raiseInput = null!;
    private RichTextLabel _logDisplay = null!;
    private Panel _winnerOverlay = null!;
    private Label _winnerLabel = null!, _winnerHandLabel = null!;
    private Button _newGameBtn = null!;

    // Layout constants (for 1280x720 window)
    private const int TableX = 140, TableY = 5, TableW = 1000, TableH = 448;
    private static readonly float[][] SeatPos = [
        [565, 10],    // 0: top
        [1015, 68],   // 1: top-right
        [1148, 215],  // 2: right
        [565, 398],   // 3: bottom (human)
        [12, 215],    // 4: left
        [145, 68],    // 5: top-left
    ];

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

    // ============ UI Builder ============

    private void BuildUI()
    {
        // --- Dark background ---
        var bg = new ColorRect { Color = new Color(0.06f, 0.07f, 0.12f) };
        bg.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(bg);

        // --- Subtle background pattern ---
        var bgTop = new ColorRect { Color = new Color(0.08f, 0.09f, 0.15f) };
        bgTop.OffsetLeft = 0; bgTop.OffsetTop = 0;
        bgTop.OffsetRight = 1280; bgTop.OffsetBottom = 360;
        AddChild(bgTop);

        // --- Table wooden frame ---
        var frame = new Panel();
        frame.OffsetLeft = TableX - 12; frame.OffsetTop = TableY - 12;
        frame.OffsetRight = TableX + TableW + 12; frame.OffsetBottom = TableY + TableH + 12;
        frame.AddThemeStyleboxOverride("panel", MakeRoundedBox(
            new Color(0.22f, 0.13f, 0.06f), // dark wood
            new Color(0.28f, 0.17f, 0.08f), // wood border
            60, 4));
        AddChild(frame);

        // --- Table felt ---
        _tableFelt = new Panel();
        _tableFelt.OffsetLeft = TableX; _tableFelt.OffsetTop = TableY;
        _tableFelt.OffsetRight = TableX + TableW; _tableFelt.OffsetBottom = TableY + TableH;
        _tableFelt.AddThemeStyleboxOverride("panel", MakeRoundedBox(
            new Color(0.10f, 0.32f, 0.16f), // green felt
            new Color(0.07f, 0.24f, 0.11f), // felt border
            50, 3));
        AddChild(_tableFelt);

        // --- Table inner line (dashed-like decor) ---
        var innerLine = new Panel();
        innerLine.OffsetLeft = TableX + 30; innerLine.OffsetTop = TableY + 30;
        innerLine.OffsetRight = TableX + TableW - 30; innerLine.OffsetBottom = TableY + TableH - 30;
        innerLine.AddThemeStyleboxOverride("panel", MakeRoundedBox(
            new Color(0, 0, 0, 0),
            new Color(0.14f, 0.38f, 0.20f),
            40, 1));
        AddChild(innerLine);

        // --- Community card area highlight ---
        var boardArea = new Panel();
        boardArea.OffsetLeft = 445; boardArea.OffsetTop = 148;
        boardArea.OffsetRight = 835; boardArea.OffsetBottom = 266;
        boardArea.AddThemeStyleboxOverride("panel", MakeRoundedBox(
            new Color(0.08f, 0.26f, 0.13f),
            new Color(0.12f, 0.34f, 0.18f),
            10, 1));
        AddChild(boardArea);

        // --- Community cards ---
        _communityCards = new HBoxContainer();
        _communityCards.OffsetLeft = 460; _communityCards.OffsetTop = 160;
        _communityCards.AddThemeConstantOverride("separation", 8);
        for (int i = 0; i < 5; i++)
            _communityCards.AddChild(CardSlot());
        AddChild(_communityCards);

        // --- Phase label ---
        _phaseLabel = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _phaseLabel.OffsetLeft = 540; _phaseLabel.OffsetTop = 128;
        _phaseLabel.OffsetRight = 740; _phaseLabel.OffsetBottom = 148;
        _phaseLabel.AddThemeColorOverride("font_color", new Color(1, 1, 1, 0.5f));
        _phaseLabel.AddThemeFontSizeOverride("font_size", 11);
        AddChild(_phaseLabel);

        // --- Pot label ---
        _potLabel = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _potLabel.OffsetLeft = 520; _potLabel.OffsetTop = 282;
        _potLabel.OffsetRight = 760; _potLabel.OffsetBottom = 308;
        _potLabel.AddThemeColorOverride("font_color", new Color(1f, 0.84f, 0f));
        _potLabel.AddThemeFontSizeOverride("font_size", 16);
        AddChild(_potLabel);

        // --- Player spots ---
        for (int i = 0; i < 6; i++)
        {
            _spots[i] = new PlayerSpotUI();
            var c = _spots[i].Container;
            c.OffsetLeft = SeatPos[i][0]; c.OffsetTop = SeatPos[i][1];
            AddChild(c);
        }

        // --- Controls background ---
        _controlsBg = new Panel();
        _controlsBg.OffsetLeft = 60; _controlsBg.OffsetTop = 470;
        _controlsBg.OffsetRight = 1220; _controlsBg.OffsetBottom = 524;
        _controlsBg.AddThemeStyleboxOverride("panel", MakeRoundedBox(
            new Color(0.08f, 0.09f, 0.14f, 0.9f),
            new Color(0.15f, 0.16f, 0.22f, 0.9f),
            28, 1));
        AddChild(_controlsBg);

        // --- Controls ---
        _controlsPanel = new HBoxContainer();
        _controlsPanel.OffsetLeft = 100; _controlsPanel.OffsetTop = 476;
        _controlsPanel.AddThemeConstantOverride("separation", 14);

        _foldBtn = MakeBtn("Fold", new Color(0.80f, 0.18f, 0.18f));
        _checkBtn = MakeBtn("Check", new Color(0.25f, 0.32f, 0.38f));
        _callBtn = MakeBtn("Call", new Color(0.08f, 0.38f, 0.72f));
        _raiseInput = new SpinBox { MinValue = 20, MaxValue = 1000, Value = 40, Step = 10 };
        _raiseInput.CustomMinimumSize = new Vector2(72, 0);
        _raiseBtn = MakeBtn("Raise", new Color(0.88f, 0.34f, 0f));

        _controlsPanel.AddChild(_foldBtn);
        _controlsPanel.AddChild(_checkBtn);
        _controlsPanel.AddChild(_callBtn);
        _controlsPanel.AddChild(_raiseInput);
        _controlsPanel.AddChild(_raiseBtn);
        AddChild(_controlsPanel);

        // --- Log ---
        var logBg = new Panel();
        logBg.OffsetLeft = 60; logBg.OffsetTop = 538;
        logBg.OffsetRight = 1220; logBg.OffsetBottom = 710;
        logBg.AddThemeStyleboxOverride("panel", MakeRoundedBox(
            new Color(0.06f, 0.07f, 0.10f, 0.85f),
            new Color(0.12f, 0.13f, 0.18f),
            10, 1));
        AddChild(logBg);

        _logDisplay = new RichTextLabel { ScrollFollowing = true };
        _logDisplay.OffsetLeft = 72; _logDisplay.OffsetTop = 544;
        _logDisplay.OffsetRight = 1208; _logDisplay.OffsetBottom = 704;
        _logDisplay.AddThemeColorOverride("default_color", new Color(0.7f, 0.7f, 0.7f));
        _logDisplay.AddThemeFontSizeOverride("normal_font_size", 12);
        AddChild(_logDisplay);

        // --- Winner overlay ---
        _winnerOverlay = new Panel();
        _winnerOverlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _winnerOverlay.AddThemeStyleboxOverride("panel", MakeRoundedBox(
            new Color(0, 0, 0, 0.75f), new Color(0, 0, 0, 0), 0, 0));
        _winnerOverlay.Hide();
        AddChild(_winnerOverlay);

        var winBox = new VBoxContainer();
        winBox.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);

        _winnerLabel = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _winnerLabel.AddThemeFontSizeOverride("font_size", 32);
        _winnerLabel.AddThemeColorOverride("font_color", new Color(1f, 0.84f, 0f));
        winBox.AddChild(_winnerLabel);

        _winnerHandLabel = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _winnerHandLabel.AddThemeFontSizeOverride("font_size", 17);
        _winnerHandLabel.AddThemeColorOverride("font_color", new Color(0.85f, 0.85f, 0.85f));
        winBox.AddChild(_winnerHandLabel);

        var spacer = new Control { CustomMinimumSize = new Vector2(0, 18) };
        winBox.AddChild(spacer);

        _newGameBtn = MakeBtn("New Game", new Color(0.16f, 0.48f, 0.18f));
        _newGameBtn.CustomMinimumSize = new Vector2(160, 44);
        winBox.AddChild(_newGameBtn);

        _winnerOverlay.AddChild(winBox);
    }

    // ============ Helpers ============

    private static Panel CardSlot()
    {
        var slot = new Panel { CustomMinimumSize = new Vector2(62, 90) };
        slot.AddThemeStyleboxOverride("panel", MakeRoundedBox(
            new Color(0, 0, 0, 0.15f), new Color(0.3f, 0.3f, 0.3f, 0.3f), 6, 1));
        return slot;
    }

    private static Button MakeBtn(string text, Color color)
    {
        var btn = new Button { Text = text, CustomMinimumSize = new Vector2(100, 40) };
        btn.AddThemeColorOverride("font_color", Colors.White);
        btn.AddThemeFontSizeOverride("font_size", 14);

        var normal = new StyleBoxFlat { BgColor = color };
        normal.SetCornerRadiusAll(20);
        normal.ContentMarginLeft = 16; normal.ContentMarginRight = 16;

        var hover = new StyleBoxFlat { BgColor = color.Lightened(0.15f) };
        hover.SetCornerRadiusAll(20);
        hover.ContentMarginLeft = 16; hover.ContentMarginRight = 16;

        var pressed = new StyleBoxFlat { BgColor = color.Darkened(0.2f) };
        pressed.SetCornerRadiusAll(20);
        pressed.ContentMarginLeft = 16; pressed.ContentMarginRight = 16;

        btn.AddThemeStyleboxOverride("normal", normal);
        btn.AddThemeStyleboxOverride("hover", hover);
        btn.AddThemeStyleboxOverride("pressed", pressed);
        return btn;
    }

    private static StyleBoxFlat MakeRoundedBox(Color bg, Color border, int radius, int borderWidth)
    {
        var s = new StyleBoxFlat
        {
            BgColor = bg,
            BorderColor = border,
            BorderWidthLeft = borderWidth,
            BorderWidthTop = borderWidth,
            BorderWidthRight = borderWidth,
            BorderWidthBottom = borderWidth,
        };
        s.SetCornerRadiusAll(radius);
        return s;
    }

    private static Panel MakeCard(Card card)
    {
        var panel = new Panel { CustomMinimumSize = new Vector2(58, 84) };

        // Shadow
        var shadow = new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0.3f) };
        shadow.SetCornerRadiusAll(7);
        shadow.ShadowSize = 4;
        shadow.ShadowOffset = new Vector2(1, 2);
        shadow.ShadowColor = new Color(0, 0, 0, 0.35f);
        panel.AddThemeStyleboxOverride("panel", shadow);

        // Inner white card
        var inner = new Panel();
        inner.OffsetLeft = 1; inner.OffsetTop = 1;
        inner.OffsetRight = -1; inner.OffsetBottom = -1;
        var cardStyle = new StyleBoxFlat
        {
            BgColor = Colors.White,
            BorderColor = new Color(0.85f, 0.85f, 0.85f),
            BorderWidthLeft = 1, BorderWidthTop = 1,
            BorderWidthRight = 1, BorderWidthBottom = 1
        };
        cardStyle.SetCornerRadiusAll(6);
        inner.AddThemeStyleboxOverride("panel", cardStyle);
        panel.AddChild(inner);

        var color = card.IsRed ? new Color(0.82f, 0.15f, 0.15f) : new Color(0.1f, 0.1f, 0.1f);
        var sym = card.SuitSymbol;

        var topLabel = new Label { Text = card.RankString + sym };
        topLabel.OffsetLeft = 4; topLabel.OffsetTop = 2;
        topLabel.AddThemeColorOverride("font_color", color);
        topLabel.AddThemeFontSizeOverride("font_size", 15);
        inner.AddChild(topLabel);

        var centerLabel = new Label { Text = sym, HorizontalAlignment = HorizontalAlignment.Center };
        centerLabel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        centerLabel.AddThemeColorOverride("font_color", color);
        centerLabel.AddThemeFontSizeOverride("font_size", 26);
        inner.AddChild(centerLabel);

        return panel;
    }

    private static Panel MakeCardBack()
    {
        var panel = new Panel { CustomMinimumSize = new Vector2(58, 84) };
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.06f, 0.22f, 0.55f),
            BorderColor = new Color(0.9f, 0.9f, 0.9f),
            BorderWidthLeft = 2, BorderWidthTop = 2,
            BorderWidthRight = 2, BorderWidthBottom = 2
        };
        style.SetCornerRadiusAll(7);
        panel.AddThemeStyleboxOverride("panel", style);

        var pattern = new Label { Text = "♠\n♥\n♦\n♣", HorizontalAlignment = HorizontalAlignment.Center };
        pattern.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        pattern.AddThemeColorOverride("font_color", new Color(1, 1, 1, 0.12f));
        pattern.AddThemeFontSizeOverride("font_size", 13);
        panel.AddChild(pattern);

        return panel;
    }

    // ============ Game Flow (unchanged) ============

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
        if (active.IsHuman) { _humanTurn = true; RefreshControls(); }
        else
        {
            _humanTurn = false; DisableControls();
            GetTree().CreateTimer(0.5).Timeout += () =>
            {
                if (_engine.RoundComplete) return;
                var d = AI.AIDecision.Decide(active, _engine);
                _engine.HandleAction(active, d.Type, d.Amount);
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

    // ============ UI Refresh ============

    private void RefreshCommunityCards()
    {
        for (int i = 0; i < 5; i++)
        {
            var slot = _communityCards!.GetChild(i);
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

            spot.NameLabel.Text = p.Name + (isDealer ? " Ⓓ" : "");
            spot.NameLabel.AddThemeColorOverride("font_color",
                isActive ? new Color(1f, 0.84f, 0f) : new Color(0.9f, 0.9f, 0.9f));
            spot.ChipsLabel.Text = $"${p.Chips}";
            spot.BetLabel.Text = p.CurrentBet > 0 ? $"▼ {p.CurrentBet}" : "";
            spot.StatusLabel.Text = p.LastAction;
            spot.Container.Modulate = p.Folded ? new Color(1, 1, 1, 0.25f) : Colors.White;
            spot.Highlight.Visible = isActive;

            spot.ClearCards();
            if (showCards && p.HoleCards.Count == 2)
                foreach (var c in p.HoleCards) spot.AddCard(MakeCard(c));
            else if (showBacks)
                for (int j = 0; j < 2; j++) spot.AddCard(MakeCardBack());
        }
    }

    private void RefreshLabels()
    {
        _potLabel!.Text = $"POT  {_engine.Pot}";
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
        bool cf = false, cc = false, cl = false, cr = false;
        int callAmt = 0, minRaise = 0;

        foreach (var (t, a) in actions)
        {
            switch (t) { case ActionType.Fold: cf = true; break; case ActionType.Check: cc = true; break;
                case ActionType.Call: cl = true; callAmt = a; break; case ActionType.Raise: cr = true; minRaise = a; break; }
        }

        _foldBtn!.Visible = cf; _checkBtn!.Visible = cc;
        _callBtn!.Visible = cl; _callBtn!.Text = cl ? $"Call {callAmt}" : "Call";
        _raiseBtn!.Visible = cr; _raiseInput!.Visible = cr;
        if (cr) { _raiseInput.MinValue = minRaise; _raiseInput.Value = minRaise; _raiseInput.Step = _engine.MinRaise; }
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
            _winnerHandLabel!.Text = $"{_engine.WinReason}  ·  +${_engine.Pot}";
            _winnerOverlay!.Show();
        }
        DisableControls();
        _newGameBtn!.Visible = true;
    }

    private void AppendLog(string msg)
    {
        _logDisplay!.AppendText(msg + "\n");
    }
}

// ============ Player Spot ============

public class PlayerSpotUI
{
    public Control Container { get; }
    public Label NameLabel { get; }
    public Label ChipsLabel { get; }
    public Label BetLabel { get; }
    public Label StatusLabel { get; }
    public ColorRect Highlight { get; }
    private readonly HBoxContainer _cardsContainer;

    public PlayerSpotUI()
    {
        Container = new VBoxContainer { CustomMinimumSize = new Vector2(130, 0) };

        // Highlight ring for active player
        Highlight = new ColorRect { Color = new Color(1f, 0.84f, 0f, 0.15f) };
        Highlight.OffsetLeft = -8; Highlight.OffsetTop = -4;
        Highlight.OffsetRight = 8; Highlight.OffsetBottom = 4;
        Highlight.Visible = false;
        Container.AddChild(Highlight);

        _cardsContainer = new HBoxContainer();
        _cardsContainer.AddThemeConstantOverride("separation", 4);
        Container.AddChild(_cardsContainer);

        NameLabel = new Label();
        NameLabel.AddThemeFontSizeOverride("font_size", 13);
        Container.AddChild(NameLabel);

        ChipsLabel = new Label();
        ChipsLabel.AddThemeColorOverride("font_color", new Color(1f, 0.84f, 0.25f));
        ChipsLabel.AddThemeFontSizeOverride("font_size", 11);
        Container.AddChild(ChipsLabel);

        BetLabel = new Label();
        BetLabel.AddThemeColorOverride("font_color", new Color(1f, 0.6f, 0.15f));
        BetLabel.AddThemeFontSizeOverride("font_size", 10);
        Container.AddChild(BetLabel);

        StatusLabel = new Label();
        StatusLabel.AddThemeColorOverride("font_color", new Color(0.95f, 0.95f, 0.95f));
        StatusLabel.AddThemeFontSizeOverride("font_size", 10);
        Container.AddChild(StatusLabel);
    }

    public void ClearCards() { foreach (var c in _cardsContainer.GetChildren()) c.QueueFree(); }
    public void AddCard(Node c) => _cardsContainer.AddChild(c);
}
