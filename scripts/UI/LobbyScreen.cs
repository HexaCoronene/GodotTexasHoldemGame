using System;
using System.Collections.Generic;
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
    private Label _title = null!, _statusLabel = null!;
    private Button _hostBtn = null!, _joinBtn = null!, _startBtn = null!;
    private LineEdit _ipInput = null!;
    private readonly Label[] _seatLabels = new Label[6];
    private readonly Button[] _seatBtns = new Button[6];
    private Label _yourSeatLabel = null!;

    private static readonly string[] SeatNames = ["Bottom (You)", "Right", "Top-Right", "Top-Center", "Top-Left", "Left"];

    private bool _everHostedOrJoined;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _net = GetNode<NetworkManager>("/root/NetworkManager");
        _net.LobbyChanged += RefreshLobby;
        BuildUI();
        _everHostedOrJoined = false;
        RefreshLobby();
    }

    private void BuildUI()
    {
        var bg = new ColorRect { Color = new Color(0.04f, 0.05f, 0.08f) };
        bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(bg);

        // Use absolute positioning to avoid layout issues
        _title = new Label { Text = "Texas Hold'em Poker", HorizontalAlignment = HorizontalAlignment.Center };
        _title.OffsetLeft = 400; _title.OffsetTop = 30;
        _title.OffsetRight = 1520; _title.OffsetBottom = 80;
        _title.AddThemeFontSizeOverride("font_size", 36);
        _title.AddThemeColorOverride("font_color", new Color(1f, 0.84f, 0f));
        AddChild(_title);

        // Instructions
        var instr = new Label {
            Text = "Host: click [Host Game] and share your IP.\nOthers: enter the Host's IP and click [Join].",
            HorizontalAlignment = HorizontalAlignment.Center
        };
        instr.OffsetLeft = 400; instr.OffsetTop = 85;
        instr.OffsetRight = 1520; instr.OffsetBottom = 120;
        instr.AddThemeColorOverride("font_color", new Color(0.6f, 0.6f, 0.6f));
        AddChild(instr);

        // Connection bar — absolute positions
        _hostBtn = MakeBtn("Host Game", new Color(0.12f, 0.48f, 0.14f), 180, 52);
        _hostBtn.OffsetLeft = 560; _hostBtn.OffsetTop = 130;
        _hostBtn.Pressed += () => { _net.HostGame(); _everHostedOrJoined = true; RefreshLobby(); };
        AddChild(_hostBtn);

        _ipInput = new LineEdit { Text = "127.0.0.1", PlaceholderText = "Host IP..." };
        _ipInput.OffsetLeft = 760; _ipInput.OffsetTop = 130;
        _ipInput.OffsetRight = 960; _ipInput.OffsetBottom = 182;
        AddChild(_ipInput);

        _joinBtn = MakeBtn("Join Game", new Color(0.06f, 0.34f, 0.70f), 180, 52);
        _joinBtn.OffsetLeft = 980; _joinBtn.OffsetTop = 130;
        _joinBtn.Pressed += () => {
            _net.JoinGame(_ipInput.Text);
            _everHostedOrJoined = true;
            _statusLabel!.Text = $"Connecting to {_ipInput.Text}...";
        };
        AddChild(_joinBtn);

        // Status
        _statusLabel = new Label { Text = "", HorizontalAlignment = HorizontalAlignment.Center };
        _statusLabel.OffsetLeft = 400; _statusLabel.OffsetTop = 190;
        _statusLabel.OffsetRight = 1520; _statusLabel.OffsetBottom = 215;
        _statusLabel.AddThemeColorOverride("font_color", new Color(0.7f, 0.7f, 0.7f));
        AddChild(_statusLabel);

        _yourSeatLabel = new Label { Text = "", HorizontalAlignment = HorizontalAlignment.Center };
        _yourSeatLabel.OffsetLeft = 400; _yourSeatLabel.OffsetTop = 215;
        _yourSeatLabel.OffsetRight = 1520; _yourSeatLabel.OffsetBottom = 235;
        AddChild(_yourSeatLabel);

        // Seat title
        var seatTitle = new Label { Text = "Seats", HorizontalAlignment = HorizontalAlignment.Center };
        seatTitle.OffsetLeft = 400; seatTitle.OffsetTop = 250;
        seatTitle.OffsetRight = 1520; seatTitle.OffsetBottom = 280;
        seatTitle.AddThemeFontSizeOverride("font_size", 20);
        AddChild(seatTitle);

        // Seat list — absolute rows
        for (int i = 0; i < 6; i++)
        {
            int idx = i;
            float y = 290 + i * 40;

            var nameLabel = new Label { Text = SeatNames[i] };
            nameLabel.OffsetLeft = 500; nameLabel.OffsetTop = y;
            nameLabel.OffsetRight = 630; nameLabel.OffsetBottom = y + 30;
            AddChild(nameLabel);

            _seatLabels[i] = new Label { Text = "Empty" };
            _seatLabels[i].OffsetLeft = 640; _seatLabels[i].OffsetTop = y;
            _seatLabels[i].OffsetRight = 850; _seatLabels[i].OffsetBottom = y + 30;
            AddChild(_seatLabels[i]);

            var btn = new Button { Text = "Cycle", CustomMinimumSize = new Vector2(80, 30) };
            btn.OffsetLeft = 860; btn.OffsetTop = y;
            _seatBtns[i] = btn;
            btn.Pressed += () => CycleSeat(idx);
            AddChild(btn);
        }

        _startBtn = MakeBtn("Start Game", new Color(0.85f, 0.15f, 0.15f), 200, 50);
        _startBtn.OffsetLeft = 840; _startBtn.OffsetTop = 540;
        _startBtn.Pressed += StartGame;
        AddChild(_startBtn);
    }

    private void CycleSeat(int idx)
    {
        if (!_net.IsHost) return;
        var cur = _net.Slots[idx].Type;
        var next = cur switch
        {
            SeatType.Empty => SeatType.AI,
            SeatType.AI => SeatType.Remote,
            SeatType.Remote => SeatType.Empty,
            _ => SeatType.Empty
        };
        _net.SetSlot(idx, next);
    }

    private void RefreshLobby()
    {
        bool isHost = _net.IsHost;
        bool connected = _net.HasPeer;

        if (isHost)
        {
            string localIP = GetLocalIP();
            _statusLabel!.Text = $"Hosting — others join at: {localIP}";
        }
        else if (connected)
        {
            _statusLabel!.Text = $"Connected as Peer {_net.LocalPeerId}";
        }
        else
        {
            _statusLabel!.Text = "Enter the host's IP and click Join";
        }

        // Show which seat is yours
        int mySeat = -1;
        for (int i = 0; i < 6; i++)
            if (_net.Slots[i].PeerId == _net.LocalPeerId) { mySeat = i; break; }
        _yourSeatLabel!.Text = mySeat >= 0
            ? $"Your seat: {SeatNames[mySeat]}"
            : "";

        // Update seat display
        for (int i = 0; i < 6; i++)
        {
            var slot = _net.Slots[i];
            string extra = slot.PeerId == _net.LocalPeerId ? " ← YOU" : "";
            _seatLabels[i].Text = $"{slot.Type} - {slot.PlayerName}{extra}";
            var color = slot.Type switch
            {
                SeatType.Human => new Color(1f, 0.84f, 0f),
                SeatType.AI => new Color(0.5f, 0.8f, 0.5f),
                SeatType.Remote when slot.PeerId > 0 => new Color(0.4f, 0.6f, 1f),
                SeatType.Remote => new Color(0.6f, 0.6f, 0.6f),
                _ => new Color(0.4f, 0.4f, 0.4f)
            };
            _seatLabels[i].AddThemeColorOverride("font_color", color);
            _seatBtns[i].Visible = isHost && i != 0;
        }

        // Button visibility: always show Host/Join/IP until user acts
        if (!_everHostedOrJoined)
        {
            _hostBtn!.Visible = true;
            _ipInput!.Visible = true;
            _joinBtn!.Visible = true;
            _startBtn!.Visible = false;
            _seatBtns[0].Visible = false; // hide cycle buttons until hosting
        }
        else
        {
            _hostBtn!.Visible = !connected;
            _ipInput!.Visible = !connected;
            _joinBtn!.Visible = !connected;
            _startBtn!.Visible = isHost;
        }
    }

    private void StartGame()
    {
        if (!_net.IsHost) return;

        var engine = new GameEngine();
        engine.Players.Clear();
        foreach (var slot in _net.Slots)
        {
            int chips = slot.Type == SeatType.Empty ? 0 : 1000;
            bool isHuman = slot.Type == SeatType.Human;
            engine.Players.Add(new PlayerData(slot.PlayerName, isHuman, chips));
        }

        _net.Engine = engine;
        var names = engine.Players.Select(p => p.Name).ToArray();
        var humans = engine.Players.Select(p => p.IsHuman).ToArray();
        var chipsArr = engine.Players.Select(p => p.Chips).ToArray();
        _net.RpcStartGame(names, humans, chipsArr);
    }

    private static string GetLocalIP()
    {
        try
        {
            using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0);
            socket.Connect("8.8.8.8", 65530);
            var ip = ((IPEndPoint)socket.LocalEndPoint!).Address.ToString();
            return ip;
        }
        catch { return "127.0.0.1"; }
    }

    private static Button MakeBtn(string text, Color c, float w = 120, float h = 40)
    {
        var btn = new Button { Text = text, CustomMinimumSize = new Vector2(w, h) };
        btn.AddThemeColorOverride("font_color", Colors.White);
        btn.AddThemeFontSizeOverride("font_size", 16);
        var s = new StyleBoxFlat { BgColor = c };
        s.SetCornerRadiusAll(25);
        s.ContentMarginLeft = 16; s.ContentMarginRight = 16;
        btn.AddThemeStyleboxOverride("normal", s);
        return btn;
    }
}
