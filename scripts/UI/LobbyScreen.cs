using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using Godot;
using TexasHoldem.Core;
using TexasHoldem.Network;

namespace TexasHoldem.UI;

public partial class LobbyScreen : Control
{
    private NetworkManager _net = null!;
    private Label _statusLabel = null!, _yourSeatLabel = null!;
    private Button _hostBtn = null!, _joinBtn = null!, _startBtn = null!, _quickBtn = null!, _fillAiBtn = null!;
    private LineEdit _ipInput = null!, _nameInput = null!;
    private readonly Label[] _seatStatus = new Label[6];
    private readonly Button[] _seatBtns = new Button[6];
    private bool _everHostedOrJoined;
    private Control? _connPanel, _seatPanel;
    private ConfigFile _cfg = new();

    private static readonly string[] SeatNames = ["You (Bottom)", "Right", "Top-Right", "Top", "Top-Left", "Left"];
    private static readonly Color Gold = new(0.82f, 0.70f, 0.40f);
    private static readonly Color Navy = new(0.05f, 0.06f, 0.10f);
    private static readonly Color PanelDark = new(0.06f, 0.08f, 0.14f, 0.95f);
    private const string CfgPath = "user://lobby_settings.cfg";

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _net = GetNode<NetworkManager>("/root/NetworkManager");
        _net.LobbyChanged += RefreshLobby;
        LoadSettings();
        BuildUI();
        _everHostedOrJoined = false;
        RefreshLobby();
    }

    private void LoadSettings()
    {
        if (_cfg.Load(CfgPath) == Error.Ok)
            _net.LocalPlayerName = (string)_cfg.GetValue("player", "name", "You");
        else
            _net.LocalPlayerName = "You";
    }

    private void SaveSettings()
    {
        _cfg.SetValue("player", "name", _net.LocalPlayerName);
        _cfg.Save(CfgPath);
    }

    // ======== UI ========

    private void BuildUI()
    {
        var bg = new ColorRect { Color = Navy };
        bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(bg);
        var bgAccent = new ColorRect { Color = new Color(0.07f, 0.09f, 0.16f) };
        bgAccent.OffsetLeft = 0; bgAccent.OffsetTop = 0; bgAccent.OffsetRight = 1920; bgAccent.OffsetBottom = 400;
        AddChild(bgAccent);

        // Title
        var title = new Label { Text = "TEXAS HOLD'EM", HorizontalAlignment = HorizontalAlignment.Center };
        title.OffsetLeft = 500; title.OffsetTop = 50; title.OffsetRight = 1420; title.OffsetBottom = 110;
        title.AddThemeFontSizeOverride("font_size", 42);
        title.AddThemeColorOverride("font_color", Gold);
        AddChild(title);

        // === Connection Panel ===
        _connPanel = MakePanel(560, 155, 800, 140);
        AddChild(_connPanel);

        // Name input (always visible, persisted)
        var nameLabel = new Label { Text = "Player Name:" };
        nameLabel.OffsetLeft = 590; nameLabel.OffsetTop = 168; nameLabel.OffsetRight = 720; nameLabel.OffsetBottom = 190;
        nameLabel.AddThemeColorOverride("font_color", new Color(0.6f, 0.65f, 0.7f));
        nameLabel.AddThemeFontSizeOverride("font_size", 13);
        AddChild(nameLabel);

        _nameInput = new LineEdit { Text = _net.LocalPlayerName, PlaceholderText = "Your name..." };
        _nameInput.OffsetLeft = 730; _nameInput.OffsetTop = 165; _nameInput.OffsetRight = 920; _nameInput.OffsetBottom = 195;
        _nameInput.AddThemeColorOverride("font_color", Colors.White);
        StyleLineEdit(_nameInput);
        _nameInput.TextChanged += (s) => { _net.LocalPlayerName = s; SaveSettings(); };
        AddChild(_nameInput);

        // Quick Play button
        _quickBtn = MakeBtn("QUICK PLAY", new Color(0.65f, 0.45f, 0.10f), 180, 44);
        _quickBtn.OffsetLeft = 940; _quickBtn.OffsetTop = 163;
        _quickBtn.Pressed += () => {
            SaveSettings();
            _net.QuickPlay();
        };
        AddChild(_quickBtn);

        // Host button
        _hostBtn = MakeBtn("HOST GAME", new Color(0.14f, 0.50f, 0.16f), 170, 44);
        _hostBtn.OffsetLeft = 600; _hostBtn.OffsetTop = 215;
        _hostBtn.Pressed += () => {
            SaveSettings();
            _net.LocalPlayerName = _nameInput.Text;
            _net.HostGame();
            _everHostedOrJoined = true;
            RefreshLobby();
        };
        AddChild(_hostBtn);

        // IP input + Join
        _ipInput = new LineEdit { Text = "127.0.0.1", PlaceholderText = "Host IP..." };
        _ipInput.OffsetLeft = 785; _ipInput.OffsetTop = 215; _ipInput.OffsetRight = 980; _ipInput.OffsetBottom = 259;
        _ipInput.AddThemeColorOverride("font_color", Colors.White);
        StyleLineEdit(_ipInput);
        AddChild(_ipInput);

        _joinBtn = MakeBtn("JOIN", new Color(0.08f, 0.36f, 0.72f), 170, 44);
        _joinBtn.OffsetLeft = 995; _joinBtn.OffsetTop = 215;
        _joinBtn.Pressed += () => {
            SaveSettings();
            _net.JoinGame(_ipInput.Text);
            _everHostedOrJoined = true;
            _statusLabel!.Text = $"Connecting to {_ipInput.Text}...";
        };
        AddChild(_joinBtn);

        // Status
        _statusLabel = new Label { Text = "", HorizontalAlignment = HorizontalAlignment.Center };
        _statusLabel.OffsetLeft = 610; _statusLabel.OffsetTop = 275; _statusLabel.OffsetRight = 1310; _statusLabel.OffsetBottom = 295;
        _statusLabel.AddThemeColorOverride("font_color", new Color(0.6f, 0.65f, 0.7f));
        _statusLabel.AddThemeFontSizeOverride("font_size", 11);
        AddChild(_statusLabel);

        _yourSeatLabel = new Label { Text = "", HorizontalAlignment = HorizontalAlignment.Center };
        _yourSeatLabel.OffsetLeft = 610; _yourSeatLabel.OffsetTop = 295; _yourSeatLabel.OffsetRight = 1310; _yourSeatLabel.OffsetBottom = 310;
        _yourSeatLabel.AddThemeColorOverride("font_color", Gold);
        AddChild(_yourSeatLabel);

        // === Seats Panel ===
        _seatPanel = MakePanel(560, 325, 800, 310);
        AddChild(_seatPanel);

        var seatTitle = new Label { Text = "SEATS", HorizontalAlignment = HorizontalAlignment.Center };
        seatTitle.OffsetLeft = 600; seatTitle.OffsetTop = 335; seatTitle.OffsetRight = 1320; seatTitle.OffsetBottom = 355;
        seatTitle.AddThemeColorOverride("font_color", Gold);
        seatTitle.AddThemeFontSizeOverride("font_size", 14);
        AddChild(seatTitle);

        for (int i = 0; i < 6; i++)
        {
            int idx = i;
            float y = 368 + i * 40;

            var rowBg = new ColorRect { Color = i % 2 == 0 ? new Color(0, 0, 0, 0.1f) : new Color(0, 0, 0, 0) };
            rowBg.OffsetLeft = 580; rowBg.OffsetTop = y; rowBg.OffsetRight = 1340; rowBg.OffsetBottom = y + 36;
            AddChild(rowBg);

            var seatName = new Label { Text = SeatNames[i] };
            seatName.OffsetLeft = 600; seatName.OffsetTop = y + 6; seatName.OffsetRight = 730; seatName.OffsetBottom = y + 30;
            seatName.AddThemeColorOverride("font_color", new Color(0.75f, 0.78f, 0.82f));
            seatName.AddThemeFontSizeOverride("font_size", 13);
            AddChild(seatName);

            _seatStatus[i] = new Label { Text = "Empty" };
            _seatStatus[i].OffsetLeft = 740; _seatStatus[i].OffsetTop = y + 6; _seatStatus[i].OffsetRight = 1080; _seatStatus[i].OffsetBottom = y + 30;
            AddChild(_seatStatus[i]);

            var btn = new Button { Text = "Cycle" };
            btn.OffsetLeft = 1100; btn.OffsetTop = y + 4; btn.OffsetRight = 1220; btn.OffsetBottom = y + 32;
            StyleSmallBtn(btn);
            _seatBtns[i] = btn;
            btn.Pressed += () => CycleSeat(idx);
            AddChild(btn);
        }

        // Fill AI button
        _fillAiBtn = MakeBtn("FILL ALL AI", new Color(0.15f, 0.40f, 0.55f), 160, 38);
        _fillAiBtn.OffsetLeft = 880; _fillAiBtn.OffsetTop = 620;
        _fillAiBtn.Pressed += () => _net.FillWithAI();
        AddChild(_fillAiBtn);

        // Start Game
        _startBtn = MakeBtn("START GAME", new Color(0.85f, 0.18f, 0.18f), 200, 50);
        _startBtn.OffsetLeft = 870; _startBtn.OffsetTop = 670;
        _startBtn.Pressed += StartGame;
        AddChild(_startBtn);
    }

    // ======== Logic ========

    private void CycleSeat(int idx)
    {
        if (!_net.IsHost) return;
        var cur = _net.Slots[idx].Type;
        var next = cur switch
        {
            SeatType.Remote => SeatType.AI,
            SeatType.AI => SeatType.Empty,
            SeatType.Empty => SeatType.Remote,
            _ => SeatType.Remote
        };
        _net.SetSlot(idx, next);
    }

    private void RefreshLobby()
    {
        bool isHost = _net.IsHost;
        bool connected = _net.HasPeer;

        if (isHost) _statusLabel!.Text = $"Hosting — join at: {GetLocalIP()}";
        else if (connected) _statusLabel!.Text = $"Connected as Peer {_net.LocalPeerId}";
        else _statusLabel!.Text = "Enter host IP and click JOIN";

        int mySeat = -1;
        for (int i = 0; i < 6; i++)
            if (_net.Slots[i].PeerId == _net.LocalPeerId) { mySeat = i; break; }
        _yourSeatLabel!.Text = mySeat >= 0 ? $"Your seat: {SeatNames[mySeat]}" : "";

        for (int i = 0; i < 6; i++)
        {
            var slot = _net.Slots[i];
            string extra = slot.PeerId == _net.LocalPeerId ? " ← YOU" : "";
            string typeStr = slot.Type switch
            {
                SeatType.Human => "Human",
                SeatType.AI => "AI",
                SeatType.Remote when slot.PeerId > 0 => "Connected",
                SeatType.Remote => "Waiting...",
                _ => "Empty"
            };
            _seatStatus[i].Text = $"{typeStr}  {slot.PlayerName}{extra}";
            var color = slot.Type switch
            {
                SeatType.Human => Gold,
                SeatType.AI => new Color(0.45f, 0.75f, 0.45f),
                SeatType.Remote when slot.PeerId > 0 => new Color(0.4f, 0.55f, 1f),
                _ => new Color(0.45f, 0.45f, 0.5f)
            };
            _seatStatus[i].AddThemeColorOverride("font_color", color);
            _seatBtns[i].Visible = isHost;
        }

        if (!_everHostedOrJoined)
        {
            _hostBtn!.Visible = true; _ipInput!.Visible = true; _joinBtn!.Visible = true; _quickBtn!.Visible = true;
            _startBtn!.Visible = false; _fillAiBtn!.Visible = false;
            _nameInput!.Visible = true;
            for (int i = 0; i < 6; i++) _seatBtns[i].Visible = false;
            _connPanel!.Visible = true; _seatPanel!.Visible = true;
        }
        else
        {
            _hostBtn!.Visible = !connected; _ipInput!.Visible = !connected;
            _joinBtn!.Visible = !connected; _quickBtn!.Visible = !connected;
            _nameInput!.Visible = !connected;
            _startBtn!.Visible = isHost; _fillAiBtn!.Visible = isHost;
        }
    }

    private void StartGame()
    {
        if (!_net.IsHost) return;
        SaveSettings();
        var engine = new GameEngine();
        engine.Players.Clear();
        foreach (var slot in _net.Slots)
        {
            int chips = slot.Type == SeatType.Empty ? 0 : 1000;
            bool isHuman = slot.Type == SeatType.Human;
            engine.Players.Add(new PlayerData(slot.PlayerName, isHuman, chips));
        }
        _net.Engine = engine;
        _net.RpcStartGame(
            engine.Players.Select(p => p.Name).ToArray(),
            engine.Players.Select(p => p.IsHuman).ToArray(),
            engine.Players.Select(p => p.Chips).ToArray());
    }

    // ======== Helpers ========

    private static Control MakePanel(float x, float y, float w, float h)
    {
        var panel = new Panel();
        panel.OffsetLeft = x; panel.OffsetTop = y; panel.OffsetRight = x + w; panel.OffsetBottom = y + h;
        var s = new StyleBoxFlat { BgColor = PanelDark, BorderColor = new Color(0.18f, 0.19f, 0.25f), BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1 };
        s.SetCornerRadiusAll(16);
        panel.AddThemeStyleboxOverride("panel", s);
        return panel;
    }

    private static Button MakeBtn(string text, Color c, float w, float h)
    {
        var btn = new Button { Text = text, CustomMinimumSize = new Vector2(w, h) };
        btn.AddThemeColorOverride("font_color", Colors.White);
        btn.AddThemeFontSizeOverride("font_size", 14);
        var normal = new StyleBoxFlat { BgColor = c };
        normal.SetCornerRadiusAll(22);
        normal.ContentMarginLeft = 16; normal.ContentMarginRight = 16;
        btn.AddThemeStyleboxOverride("normal", normal);
        btn.AddThemeStyleboxOverride("hover", new StyleBoxFlat { BgColor = c.Lightened(0.12f) }.WithCornerRadius(22));
        return btn;
    }

    private static void StyleLineEdit(LineEdit le)
    {
        var s = new StyleBoxFlat { BgColor = new Color(0.08f, 0.10f, 0.18f), BorderColor = new Color(0.3f, 0.3f, 0.35f), BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1 };
        s.SetCornerRadiusAll(12);
        le.AddThemeStyleboxOverride("normal", s);
    }

    private static void StyleSmallBtn(Button btn)
    {
        btn.AddThemeColorOverride("font_color", new Color(0.7f, 0.7f, 0.75f));
        btn.AddThemeFontSizeOverride("font_size", 11);
        var s = new StyleBoxFlat { BgColor = new Color(0.10f, 0.12f, 0.20f), BorderColor = new Color(0.25f, 0.26f, 0.35f), BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1 };
        s.SetCornerRadiusAll(10);
        btn.AddThemeStyleboxOverride("normal", s);
    }

    private static string GetLocalIP()
    {
        try { using var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0); s.Connect("8.8.8.8", 65530); return ((IPEndPoint)s.LocalEndPoint!).Address.ToString(); }
        catch { return "127.0.0.1"; }
    }
}

// Extension helper for inline corner radius
public static class StyleBoxExtensions
{
    public static StyleBoxFlat WithCornerRadius(this StyleBoxFlat s, int r)
    {
        s.SetCornerRadiusAll(r);
        return s;
    }
}
