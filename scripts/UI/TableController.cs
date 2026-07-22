using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using TexasHoldem.Core;
using TexasHoldem.Network;
using ActionType = TexasHoldem.Core.ActionType;

namespace TexasHoldem.UI;

public partial class TableController : Control
{
    private GameEngine _engine = null!;
    private NetworkManager? _net;
    private bool _isMultiplayer;
    private bool _humanTurn;
    private GameState? _clientState; // last state received from host (client mode)
    private string[] _clientHoleCards = []; // hole cards received from host

    // Nodes from scene
    private ColorRect _background = null!;
    private Panel _tableFrame = null!, _tableFelt = null!, _tableInnerLine = null!;
    private Panel _boardArea = null!, _controlsBg = null!, _logBg = null!;
    private HBoxContainer _communityCards = null!, _controlsPanel = null!;
    private Label _phaseLabel = null!, _potLabel = null!;
    private Button _foldBtn = null!, _checkBtn = null!, _callBtn = null!, _raiseBtn = null!, _allInBtn = null!;
    private SpinBox _raiseInput = null!;
    private RichTextLabel _logDisplay = null!;
    private Panel _winnerOverlay = null!;
    private Label _winnerLabel = null!, _winnerHandLabel = null!;
    private Button _newGameBtn = null!;
    private Control _playerSpots = null!;

    // Dynamic
    private readonly PlayerSpotUI[] _spots = new PlayerSpotUI[6];
    private bool _firstHand = true;
    private int _nextDealer = -1;

    // Visual clockwise order: 0(bottom) → 1(right) → 2(top-right) → 3(top) → 4(top-left) → 5(left)
    private static readonly float[][] SeatPos = [
        [840, 548], [1402, 315], [1402, 102], [840, 18], [240, 102], [240, 315]
    ];

    private AudioStreamPlayer? _sfxPlayer;

    public override void _Ready()
    {
        FindSceneNodes();
        ApplyStyles();
        WireEvents();
        CreatePlayerSpots();
        SetupSound();

        // Detect multiplayer mode via autoload
        _net = GetNodeOrNull<NetworkManager>("/root/NetworkManager");

        if (_net != null && _net.Engine != null)
        {
            _isMultiplayer = true;
            _engine = _net.Engine;
            _net.StateReceived += OnNetState;
            _net.HoleCardsReceived += (_, c1, c2) => _clientHoleCards = [c1, c2];
            _net.YourTurnReceived += _ => { _humanTurn = true; RefreshControls(); };

            if (_net.IsHost)
                StartNewGame(); // Host: start hand + broadcast
            else
                ShowWaiting();  // Client: wait for first state
        }
        else
        {
            _engine = new GameEngine();
            _engine.StateChanged += () => { };
            _engine.MessageLogged += msg => CallDeferred("AppendLog", msg);
            StartNewGame();
        }
    }

    private void SetupSound()
    {
        var generator = new AudioStreamGenerator();
        generator.MixRate = 44100;
        generator.BufferLength = 0.05f; // keep latency low
        _sfxPlayer = new AudioStreamPlayer { Stream = generator, Bus = "Master" };
        AddChild(_sfxPlayer);
    }

    private void PlayBeep(float freq, float duration, float vol = 0.3f)
    {
        if (_sfxPlayer?.Stream is not AudioStreamGenerator gen) return;
        _sfxPlayer.Stop();
        _sfxPlayer.Play();
        var pb = (AudioStreamGeneratorPlayback)_sfxPlayer.GetStreamPlayback();
        int total = (int)(gen.MixRate * duration);
        for (int i = 0; i < total; i++)
        {
            float t = (float)i / gen.MixRate;
            float env = Math.Max(0, 1f - t / duration);
            float v = MathF.Sin(t * freq * MathF.PI * 2) * env * vol;
            pb.PushFrame(new Vector2(v, v));
        }
    }

    private void PlaySweep(float f0, float f1, float duration, float vol = 0.3f)
    {
        if (_sfxPlayer?.Stream is not AudioStreamGenerator gen) return;
        _sfxPlayer.Stop();
        _sfxPlayer.Play();
        var pb = (AudioStreamGeneratorPlayback)_sfxPlayer.GetStreamPlayback();
        int total = (int)(gen.MixRate * duration);
        for (int i = 0; i < total; i++)
        {
            float t = (float)i / gen.MixRate;
            float freq = f0 + (f1 - f0) * (t / duration);
            float env = Math.Max(0, 1f - t / duration);
            float v = MathF.Sin(t * freq * MathF.PI * 2) * env * vol;
            pb.PushFrame(new Vector2(v, v));
        }
    }

    private void PlayChord(float[] freqs, float duration, float vol = 0.25f)
    {
        if (_sfxPlayer?.Stream is not AudioStreamGenerator gen) return;
        _sfxPlayer.Stop();
        _sfxPlayer.Play();
        var pb = (AudioStreamGeneratorPlayback)_sfxPlayer.GetStreamPlayback();
        int total = (int)(gen.MixRate * duration);
        for (int i = 0; i < total; i++)
        {
            float t = (float)i / gen.MixRate;
            float env = Math.Max(0, 1f - t / duration);
            float v = 0;
            foreach (var f in freqs)
                v += MathF.Sin(t * f * MathF.PI * 2);
            v = v / freqs.Length * env * vol;
            pb.PushFrame(new Vector2(v, v));
        }
    }

    // ============ Node Discovery ============

    private void FindSceneNodes()
    {
        _background = GetNode<ColorRect>("Background");
        _tableFrame = GetNode<Panel>("TableFrame");
        _tableFelt = GetNode<Panel>("TableFelt");
        _tableInnerLine = GetNode<Panel>("TableInnerLine");
        _boardArea = GetNode<Panel>("BoardArea");
        _communityCards = GetNode<HBoxContainer>("CommunityCards");
        _phaseLabel = GetNode<Label>("PhaseLabel");
        _potLabel = GetNode<Label>("PotLabel");
        _playerSpots = GetNode<Control>("PlayerSpots");
        _controlsBg = GetNode<Panel>("ControlsBg");
        _controlsPanel = GetNode<HBoxContainer>("ControlsPanel");
        _foldBtn = GetNode<Button>("ControlsPanel/FoldBtn");
        _checkBtn = GetNode<Button>("ControlsPanel/CheckBtn");
        _callBtn = GetNode<Button>("ControlsPanel/CallBtn");
        _raiseBtn = GetNode<Button>("ControlsPanel/RaiseBtn");
        _raiseInput = GetNode<SpinBox>("ControlsPanel/RaiseInput");
        _logBg = GetNode<Panel>("LogBg");
        _logDisplay = GetNode<RichTextLabel>("LogDisplay");
        _winnerOverlay = GetNode<Panel>("WinnerOverlay");
        _winnerLabel = GetNode<Label>("WinnerOverlay/WinBox/WinnerLabel");
        _winnerHandLabel = GetNode<Label>("WinnerOverlay/WinBox/WinnerHandLabel");
        _newGameBtn = GetNode<Button>("WinnerOverlay/WinBox/NewGameBtn");
    }

    // ============ Style Application ============

    private void ApplyStyles()
    {
        _background.Color = new Color(0.04f, 0.05f, 0.08f);

        // Rich mahogany wood frame
        var woodStyle = new StyleBoxFlat {
            BgColor = new Color(0.20f, 0.11f, 0.04f),
            BorderColor = new Color(0.32f, 0.18f, 0.06f),
            BorderWidthLeft = 5, BorderWidthTop = 5,
            BorderWidthRight = 5, BorderWidthBottom = 5,
            ShadowSize = 15, ShadowColor = new Color(0, 0, 0, 0.5f),
            ShadowOffset = new Vector2(0, 4)
        };
        woodStyle.SetCornerRadiusAll(60);
        _tableFrame.AddThemeStyleboxOverride("panel", woodStyle);

        // Deep green felt with shadow
        var feltStyle = new StyleBoxFlat {
            BgColor = new Color(0.07f, 0.26f, 0.13f),
            BorderColor = new Color(0.05f, 0.18f, 0.08f),
            BorderWidthLeft = 3, BorderWidthTop = 3,
            BorderWidthRight = 3, BorderWidthBottom = 3,
            ShadowSize = 30, ShadowColor = new Color(0, 0, 0, 0.25f),
            ShadowOffset = new Vector2(0, 0)
        };
        feltStyle.SetCornerRadiusAll(50);
        _tableFelt.AddThemeStyleboxOverride("panel", feltStyle);

        _tableInnerLine.AddThemeStyleboxOverride("panel", RoundedBox(
            new Color(0,0,0,0), new Color(0.12f, 0.36f, 0.18f, 0.5f), 40, 1));

        _boardArea.AddThemeStyleboxOverride("panel", RoundedBox(
            new Color(0.05f, 0.20f, 0.10f, 0.6f), new Color(0.10f, 0.30f, 0.16f, 0.5f), 10, 1));

        _phaseLabel.AddThemeColorOverride("font_color", new Color(1,1,1,0.45f));
        _phaseLabel.AddThemeFontSizeOverride("font_size", 13);
        _potLabel.AddThemeColorOverride("font_color", new Color(1f, 0.82f, 0.05f));
        _potLabel.AddThemeFontSizeOverride("font_size", 20);

        _controlsBg.AddThemeStyleboxOverride("panel", RoundedBox(
            new Color(0.05f,0.06f,0.10f,0.95f), new Color(0.20f,0.21f,0.28f,0.5f), 28, 1));
        _logBg.AddThemeStyleboxOverride("panel", RoundedBox(
            new Color(0.03f,0.04f,0.07f,0.9f), new Color(0.12f,0.13f,0.18f), 10, 1));
        _winnerOverlay.AddThemeStyleboxOverride("panel", RoundedBox(
            new Color(0,0,0,0.82f), new Color(0,0,0,0), 0, 0));

        _winnerLabel.AddThemeFontSizeOverride("font_size", 36);
        _winnerLabel.AddThemeColorOverride("font_color", new Color(1f,0.84f,0f));
        _winnerHandLabel.AddThemeFontSizeOverride("font_size", 18);
        _winnerHandLabel.AddThemeColorOverride("font_color", new Color(0.8f,0.8f,0.8f));
        _logDisplay.AddThemeColorOverride("default_color", new Color(0.6f,0.6f,0.6f));
        _logDisplay.AddThemeFontSizeOverride("normal_font_size", 13);

        StyleBtn(_foldBtn,    new Color(0.85f, 0.12f, 0.12f));
        StyleBtn(_checkBtn,   new Color(0.20f, 0.26f, 0.33f));
        StyleBtn(_callBtn,    new Color(0.06f, 0.34f, 0.70f));
        StyleBtn(_raiseBtn,   new Color(0.92f, 0.36f, 0.02f));
        StyleBtn(_newGameBtn, new Color(0.12f, 0.48f, 0.14f));
    }

    private void WireEvents()
    {
        _foldBtn.Pressed += () => OnHumanAction(ActionType.Fold, 0);
        _checkBtn.Pressed += () => OnHumanAction(ActionType.Check, 0);
        _callBtn.Pressed += () => OnHumanAction(ActionType.Call, 0);
        _raiseBtn.Pressed += () => OnHumanAction(ActionType.Raise, (int)_raiseInput.Value);
        _newGameBtn.Pressed += StartNewGame;

        // All-In button (added programmatically)
        _allInBtn = MakeBtn("All In", new Color(0.75f, 0.55f, 0.05f));
        _allInBtn.Pressed += () => OnHumanAction(ActionType.Raise, _engine.Players[0].Chips);
        _controlsPanel.AddChild(_allInBtn);
    }

    private static Button MakeBtn(string text, Color c)
    {
        var btn = new Button { Text = text, CustomMinimumSize = new Vector2(150, 60) };
        btn.AddThemeColorOverride("font_color", Colors.White);
        btn.AddThemeFontSizeOverride("font_size", 21);
        btn.AddThemeStyleboxOverride("normal", PillStyle(c));
        btn.AddThemeStyleboxOverride("hover", PillStyle(c.Lightened(0.15f)));
        btn.AddThemeStyleboxOverride("pressed", PillStyle(c.Darkened(0.2f)));
        return btn;
    }

    private void CreatePlayerSpots()
    {
        for (int i = 0; i < 6; i++)
        {
            _spots[i] = new PlayerSpotUI();
            var c = _spots[i].Container;
            c.OffsetLeft = SeatPos[i][0]; c.OffsetTop = SeatPos[i][1];
            _playerSpots.AddChild(c);
        }
    }

    // ============ Helpers ============

    private static StyleBoxFlat RoundedBox(Color bg, Color border, int radius, int borderWidth)
    {
        var s = new StyleBoxFlat { BgColor = bg, BorderColor = border,
            BorderWidthLeft = borderWidth, BorderWidthTop = borderWidth,
            BorderWidthRight = borderWidth, BorderWidthBottom = borderWidth };
        s.SetCornerRadiusAll(radius);
        return s;
    }

    private static void StyleBtn(Button btn, Color c)
    {
        btn.AddThemeColorOverride("font_color", Colors.White);
        btn.AddThemeFontSizeOverride("font_size", 21);
        btn.AddThemeStyleboxOverride("normal", PillStyle(c));
        btn.AddThemeStyleboxOverride("hover", PillStyle(c.Lightened(0.15f)));
        btn.AddThemeStyleboxOverride("pressed", PillStyle(c.Darkened(0.2f)));
    }

    private static StyleBoxFlat PillStyle(Color c)
    {
        var s = new StyleBoxFlat { BgColor = c };
        s.SetCornerRadiusAll(20);
        s.ContentMarginLeft = 16; s.ContentMarginRight = 16;
        return s;
    }

    private static void AnimatePopIn(Control node)
    {
        node.Scale = Vector2.Zero;
        var tween = node.CreateTween();
        tween.SetEase(Tween.EaseType.Out);
        tween.SetTrans(Tween.TransitionType.Back);
        tween.TweenProperty(node, "scale", Vector2.One, 0.35f);
    }

    private void ShowActionBubble(Control parent, string text, int seatIndex)
    {
        // Sound per action type
        if (text.StartsWith("Fold")) { PlayBeep(250, 0.12f, 0.2f); }
        else if (text.StartsWith("Check")) PlayBeep(500, 0.07f, 0.15f);
        else if (text.StartsWith("Call")) { PlayBeep(700, 0.08f, 0.2f); }
        else if (text.StartsWith("Raise")) { PlaySweep(400, 900, 0.12f, 0.22f); }

        bool goDown = SeatPos[seatIndex][1] < 200; // top-row seats: bubble goes down
        float startY = goDown ? 20 : -60;
        float endY   = goDown ? 45 : -85;

        var bubble = new Label { Text = text };
        bubble.AddThemeColorOverride("font_color", Colors.White);
        bubble.AddThemeFontSizeOverride("font_size", 20);
        bubble.Position = new Vector2(0, startY);
        bubble.Modulate = new Color(1, 1, 1, 0);
        parent.AddChild(bubble);

        var tween = CreateTween();
        tween.SetParallel(true);
        tween.TweenProperty(bubble, "position:y", endY, 0.8f);
        tween.TweenProperty(bubble, "modulate:a", 1.0f, 0.15f);
        tween.Chain().TweenProperty(bubble, "modulate:a", 0f, 0.6f);
        tween.TweenCallback(Callable.From(() => bubble.QueueFree()));
    }

    // ============ Game Flow ============

    private void StartNewGame()
    {
        _winnerOverlay!.Hide();
        _logDisplay!.Clear();

        int playerCount = _engine.Players.Count;

        // First game: random dealer. Subsequent: rotate clockwise.
        if (_firstHand || _nextDealer < 0)
        {
            _nextDealer = new Random().Next(playerCount);
            _firstHand = false;
            if (!_isMultiplayer)
            {
                _engine = new GameEngine();
                _engine.StateChanged += () => { };
                _engine.MessageLogged += msg => CallDeferred("AppendLog", msg);
            }
        }

        _engine.DealerIndex = _nextDealer;
        _nextDealer = (_nextDealer + 1) % playerCount;
        _engine.StartHand();

        if (_isMultiplayer && _net != null && _net.IsHost)
            _net.BroadcastState();

        ResumeGame();
    }

    private void ResumeGame()
    {
        if (_isMultiplayer && !_net!.IsHost && _clientState != null)
        {
            // Client mode: just render from received state
            RefreshFromState(_clientState);
            RefreshControls(); // will enable/disable based on _humanTurn
            return;
        }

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
        bool isRemote = _isMultiplayer && _net != null &&
            _net.Slots[_engine.ActiveIndex].Type == SeatType.Remote &&
            _net.Slots[_engine.ActiveIndex].PeerId != _net.LocalPeerId;

        if (active.IsHuman || isRemote)
        {
            _humanTurn = active.IsHuman;
            RefreshControls();
            if (_isMultiplayer && _net!.IsHost)
                _net.BroadcastState();
            return; // Wait for remote player's RPC
        }

        // AI turn (host only)
        _humanTurn = false; DisableControls();
        GetTree().CreateTimer(1.2).Timeout += () =>
        {
            if (_engine.RoundComplete) return;
            var d = AI.AIDecision.Decide(active, _engine);
            _engine.HandleAction(active, d.Type, d.Amount);
            if (_isMultiplayer && _net!.IsHost) _net.BroadcastState();
            ResumeGame();
        };
    }

    private void ShowWaiting()
    {
        _phaseLabel!.Text = "WAITING FOR HOST...";
        _potLabel!.Text = "";
        DisableControls();
    }

    private void OnNetState(GameState state)
    {
        _clientState = state;
        CallDeferred(nameof(ApplyNetState));
    }

    private void ApplyNetState()
    {
        if (_clientState == null) return;
        var s = _clientState;
        var pl = _engine.Players;

        for (int i = 0; i < pl.Count && i < s.Chips.Length; i++)
        {
            pl[i].Chips = s.Chips[i];
            pl[i].Folded = s.Folded[i];
            pl[i].AllIn = s.AllIn[i];
            pl[i].CurrentBet = s.CurrentBet[i];
            pl[i].LastAction = s.LastAction[i];
        }
        _engine.CommunityCards.Clear();
        _engine.CommunityCards.AddRange(s.CommunityCards);
        _engine.Pot = s.Pot;
        _engine.CurrentBet = s.CurrentBetAmount;
        _engine.ActiveIndex = s.ActiveIndex;
        _engine.DealerIndex = s.DealerIndex;
        _engine.Phase = (GamePhase)s.Phase;
        _engine.RoundComplete = s.RoundComplete;

        if (!string.IsNullOrEmpty(s.WinInfo) && s.RoundComplete)
        {
            var parts = s.WinInfo.Split('|');
            if (parts.Length >= 2) { _engine.WinReason = parts[1]; }
        }

        RefreshPlayerSpots();
        RefreshCommunityCards();
        RefreshLabels();
        if (_engine.RoundComplete) ShowWinner();
        else RefreshControls();
    }

    private void RefreshFromState(GameState s)
    {
        RefreshPlayerSpots();
        RefreshCommunityCards();
        RefreshLabels();
    }

    private void OnHumanAction(ActionType action, int amount)
    {
        if (!_humanTurn || _engine.RoundComplete) return;
        PlayBeep(1000, 0.04f, 0.2f);
        _humanTurn = false;

        if (_isMultiplayer && _net != null && !_net.IsHost)
        {
            // Client mode: send action to host
            _net.RpcAction((int)action, amount);
            return;
        }

        _engine.HandleAction(_engine.Players[0], action, amount);

        if (_isMultiplayer && _net != null && _net.IsHost)
            _net.BroadcastState();

        ResumeGame();
    }

    // ============ UI Refresh ============

    private void RefreshCommunityCards()
    {
        for (int i = 0; i < 5; i++)
        {
            // Only recreate cards when count changes (avoids flash)
            while (_communityCards!.GetChildCount() <= i)
                _communityCards.AddChild(CardSlot());
            var slot = _communityCards.GetChild(i);
            int expectedCount = i < _engine.CommunityCards.Count ? 1 : 0;
            bool wasEmpty = slot.GetChildCount() == 0;
            if (slot.GetChildCount() != expectedCount)
            {
                foreach (var child in slot.GetChildren()) child.QueueFree();
                if (expectedCount > 0)
                {
                    var cardNode = MakeCard(_engine.CommunityCards[i]);
                    slot.AddChild(cardNode);
                    if (wasEmpty) { AnimatePopIn(cardNode); PlayBeep(900, 0.06f, 0.2f); }
                }
            }
        }
    }

    private void RefreshPlayerSpots()
    {
        var count = _engine.Players.Count;
        for (int i = 0; i < 6; i++)
        {
            // Hide unused seats (multiplayer with fewer players)
            _spots[i].Container.Visible = i < count;
            if (i >= count) continue;

            var p = _engine.Players[i];
            var spot = _spots[i];
            bool isActive = i == _engine.ActiveIndex && !_engine.RoundComplete;
            bool isDealer = i == _engine.DealerIndex;
            bool showCards = p.IsHuman || _engine.Phase == GamePhase.Showdown;
            bool showBacks = !showCards && (p.Chips > 0 || p.AllIn);

            var prevAction = spot.StatusLabel.Text;
            spot.NameLabel.Text = p.Name;
            spot.NameLabel.AddThemeColorOverride("font_color",
                isActive ? new Color(1f, 0.84f, 0f) : new Color(0.9f, 0.9f, 0.9f));
            spot.ChipsLabel.Text = $"${p.Chips}";
            spot.BetLabel.Text = p.CurrentBet > 0 ? $"▼ {p.CurrentBet}" : "";
            spot.StatusLabel.Text = p.LastAction;
            spot.Container.Modulate = p.Folded ? new Color(1,1,1,0.25f) : Colors.White;
            spot.DealerChip.Visible = isDealer;
            spot.Glow.Visible = isActive;

            // Show floating action bubble when player acts
            if (!string.IsNullOrEmpty(p.LastAction) && p.LastAction != prevAction)
                ShowActionBubble(spot.Container, p.LastAction, i);

            // Only redraw cards when state changes (avoids flash)
            int expectedCards = (showCards || showBacks) ? 2 : 0;
            if (spot.CardCount != expectedCards)
            {
                bool hadCards = spot.HasCards;
                spot.ClearCards();
                if (showCards && p.HoleCards.Count == 2)
                    foreach (var c in p.HoleCards) spot.AddCard(MakeCard(c));
                else if (showBacks)
                    for (int j = 0; j < 2; j++) spot.AddCard(MakeCardBack());
                if (!hadCards && spot.HasCards)
                {
                    foreach (var c in spot.GetCardNodes()) AnimatePopIn(c);
                    PlayBeep(900, 0.06f, 0.15f);
                }
            }
        }
    }

    private string _prevPhase = "";

    private void RefreshLabels()
    {
        _potLabel!.Text = $"POT  {_engine.Pot}";
        var phase = _engine.Phase switch
        {
            GamePhase.PreFlop => "PRE-FLOP", GamePhase.Flop => "FLOP",
            GamePhase.Turn => "TURN", GamePhase.River => "RIVER",
            GamePhase.Showdown => "SHOWDOWN", _ => ""
        };
        if (phase != _prevPhase && phase != "" && phase != "PRE-FLOP" && phase != "SHOWDOWN")
        {
            PlayBeep(660, 0.08f, 0.18f);
            
        }
        _prevPhase = phase;
        _phaseLabel!.Text = phase;
    }

    private void RefreshControls()
    {
        if (!_humanTurn || _engine.RoundComplete) { DisableControls(); return; }
        var actions = _engine.GetValidActions(_engine.Players[0]);
        bool cf=false, cc=false, cl=false, cr=false;
        int ca=0, mr=0;
        foreach (var (t,a) in actions)
        {
            switch (t) { case ActionType.Fold:cf=true; break; case ActionType.Check:cc=true; break;
                case ActionType.Call:cl=true; ca=a; break; case ActionType.Raise:cr=true; mr=a; break; }
        }
        _foldBtn!.Visible=cf; _checkBtn!.Visible=cc;
        _callBtn!.Visible=cl; _callBtn.Text=cl?$"Call {ca}":"Call";
        _raiseBtn!.Visible=cr; _raiseInput!.Visible=cr;
        if (cr) { _raiseInput.MinValue=mr; _raiseInput.Value=mr; _raiseInput.Step=_engine.MinRaise; _raiseInput.MaxValue=_engine.Players[0].Chips; }
        _allInBtn!.Visible = _engine.Players[0].Chips > 0;
    }

    private void DisableControls()
    {
        _foldBtn!.Visible=_checkBtn!.Visible=_callBtn!.Visible=_raiseBtn!.Visible=_raiseInput!.Visible=_allInBtn!.Visible=false;
    }

    private void ShowWinner()
    {
        PlayChord([523f, 659f, 784f], 0.6f, 0.2f);
        
        if (_engine.Winners.Count>0)
        {
            _winnerLabel!.Text=$"{_engine.Winners[0].Name} Wins!";
            _winnerHandLabel!.Text=$"{_engine.WinReason}  ·  +${_engine.Pot}";
            _winnerOverlay!.Show();
        }
        DisableControls();
        _newGameBtn!.Visible=true;
    }

    private void AppendLog(string msg) => _logDisplay!.AppendText(msg+"\n");

    // ============ Card Factory ============

    private static Panel CardSlot()
    {
        var slot = new Panel { CustomMinimumSize = new Vector2(93, 135) };
        slot.AddThemeStyleboxOverride("panel", RoundedBox(
            new Color(0,0,0,0.12f), new Color(0.25f,0.25f,0.25f,0.25f), 6, 1));
        return slot;
    }

    private static Panel MakeCard(Card card)
    {
        var color = card.IsRed ? new Color(0.85f,0.12f,0.12f) : new Color(0.08f,0.08f,0.08f);
        var sym = card.SuitSymbol;
        var wrapper = new Panel { CustomMinimumSize = new Vector2(87, 126) };
        var style = new StyleBoxFlat {
            BgColor = Colors.White,
            BorderColor = new Color(0,0,0,0.12f),
            BorderWidthLeft=1, BorderWidthTop=1, BorderWidthRight=1, BorderWidthBottom=1,
            ShadowSize = 8, ShadowColor = new Color(0,0,0,0.35f), ShadowOffset = new Vector2(1, 3),
            CornerRadiusTopLeft=8, CornerRadiusTopRight=8, CornerRadiusBottomLeft=8, CornerRadiusBottomRight=8
        };
        wrapper.AddThemeStyleboxOverride("panel", style);
        var inner = new VBoxContainer();
        inner.OffsetLeft=10; inner.OffsetTop=5; inner.OffsetRight=-5; inner.OffsetBottom=-5;
        var top = new Label { Text = card.RankString+sym };
        top.AddThemeColorOverride("font_color", color);
        top.AddThemeFontSizeOverride("font_size", 20);
        inner.AddChild(top);
        var big = new Label { Text = sym, HorizontalAlignment = HorizontalAlignment.Center };
        big.AddThemeColorOverride("font_color", color);
        big.AddThemeFontSizeOverride("font_size", 42);
        big.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        inner.AddChild(big);
        wrapper.AddChild(inner);
        return wrapper;
    }

    private static Panel MakeCardBack()
    {
        var wrapper = new Panel { CustomMinimumSize = new Vector2(87, 126) };
        var style = new StyleBoxFlat {
            BgColor = new Color(0.05f, 0.20f, 0.52f),
            BorderColor = new Color(0.9f, 0.9f, 0.95f),
            BorderWidthLeft=2, BorderWidthTop=2, BorderWidthRight=2, BorderWidthBottom=2,
            ShadowSize = 8, ShadowColor = new Color(0,0,0,0.35f), ShadowOffset = new Vector2(1, 3),
            CornerRadiusTopLeft=8, CornerRadiusTopRight=8, CornerRadiusBottomLeft=8, CornerRadiusBottomRight=8
        };
        wrapper.AddThemeStyleboxOverride("panel", style);
        // Subtle diamond pattern
        var p = new Label { Text = "◆", HorizontalAlignment = HorizontalAlignment.Center };
        p.AddThemeColorOverride("font_color", new Color(1,1,1,0.08f));
        p.AddThemeFontSizeOverride("font_size", 48);
        wrapper.AddChild(p);
        return wrapper;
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
    public ColorRect Glow { get; }
    public Control DealerChip { get; }
    public bool HasCards => _cardsContainer.GetChildCount() > 0;
    public int CardCount => _cardsContainer.GetChildCount();
    private readonly HBoxContainer _cardsContainer;

    public PlayerSpotUI()
    {
        Container = new HBoxContainer { CustomMinimumSize = new Vector2(195, 0) };
        Container.AddThemeConstantOverride("separation", 6);

        var info = new VBoxContainer { CustomMinimumSize = new Vector2(120, 0) };

        // Dealer chip + name on same line
        var nameRow = new HBoxContainer();
        nameRow.AddThemeConstantOverride("separation", 4);
        DealerChip = new Panel { CustomMinimumSize = new Vector2(24, 24) };
        var dcStyle = new StyleBoxFlat { BgColor = Colors.White };
        dcStyle.SetCornerRadiusAll(8);
        DealerChip.AddThemeStyleboxOverride("panel", dcStyle);
        DealerChip.Visible = false;
        nameRow.AddChild(DealerChip);
        NameLabel = new Label();
        NameLabel.AddThemeFontSizeOverride("font_size", 18);
        nameRow.AddChild(NameLabel);
        info.AddChild(nameRow);

        ChipsLabel = new Label();
        ChipsLabel.AddThemeColorOverride("font_color", new Color(1f,0.84f,0.25f));
        ChipsLabel.AddThemeFontSizeOverride("font_size", 15);
        info.AddChild(ChipsLabel);
        BetLabel = new Label();
        BetLabel.AddThemeColorOverride("font_color", new Color(1f,0.55f,0.1f));
        BetLabel.AddThemeFontSizeOverride("font_size", 15);
        info.AddChild(BetLabel);
        StatusLabel = new Label();
        StatusLabel.AddThemeColorOverride("font_color", new Color(0.9f,0.9f,0.9f));
        StatusLabel.AddThemeFontSizeOverride("font_size", 15);
        info.AddChild(StatusLabel);
        Container.AddChild(info);

        _cardsContainer = new HBoxContainer();
        _cardsContainer.AddThemeConstantOverride("separation", 4);
        Container.AddChild(_cardsContainer);

        // Active player glow ring
        Glow = new ColorRect { Color = new Color(1f,0.84f,0f,0.2f) };
        Glow.OffsetLeft=-12; Glow.OffsetTop=-4;
        Glow.OffsetRight=12; Glow.OffsetBottom=4;
        Glow.Visible = false;
        Container.AddChild(Glow);
    }

    public void ClearCards() { foreach (var c in _cardsContainer.GetChildren()) c.QueueFree(); }
    public void AddCard(Node c) => _cardsContainer.AddChild(c);
    public List<Control> GetCardNodes() => _cardsContainer.GetChildren().Cast<Control>().ToList();
}
