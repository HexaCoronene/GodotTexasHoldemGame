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
    private VBoxContainer _mainBox = null!;
    private Label _title = null!, _statusLabel = null!;
    private Button _hostBtn = null!, _joinBtn = null!, _startBtn = null!;
    private LineEdit _ipInput = null!;
    private readonly Label[] _seatLabels = new Label[6];
    private readonly Button[] _seatBtns = new Button[6];
    private Label _yourSeatLabel = null!;

    private static readonly string[] SeatNames = ["Bottom (You)", "Right", "Top-Right", "Top-Center", "Top-Left", "Left"];

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        try
        {
            _net = GetNode<NetworkManager>("/root/NetworkManager");
            _net.LobbyChanged += RefreshLobby;
        }
        catch (Exception e)
        {
            GD.PrintErr($"NetworkManager not found: {e.Message}");
            _net = new NetworkManager();
            AddChild(_net);
        }
        BuildUI();
        RefreshLobby();
    }

    private void BuildUI()
    {
        var bg = new ColorRect { Color = new Color(0.04f, 0.05f, 0.08f) };
        bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(bg);

        _mainBox = new VBoxContainer();
        _mainBox.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _mainBox.OffsetLeft = 300; _mainBox.OffsetTop = 40;
        _mainBox.OffsetRight = -300; _mainBox.OffsetBottom = -40;
        _mainBox.AddThemeConstantOverride("separation", 14);
        AddChild(_mainBox);

        _title = new Label { Text = "Texas Hold'em Poker", HorizontalAlignment = HorizontalAlignment.Center };
        _title.AddThemeFontSizeOverride("font_size", 36);
        _title.AddThemeColorOverride("font_color", new Color(1f, 0.84f, 0f));
        _mainBox.AddChild(_title);

        // Instructions
        var instr = new Label {
            Text = "Host: click [Host Game] and share your IP.\nOthers: enter the Host's IP and click [Join].",
            HorizontalAlignment = HorizontalAlignment.Center
        };
        instr.AddThemeColorOverride("font_color", new Color(0.6f, 0.6f, 0.6f));
        _mainBox.AddChild(instr);

        // Connection bar
        var connRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        connRow.AddThemeConstantOverride("separation", 10);

        _hostBtn = MakeBtn("Host Game", new Color(0.12f, 0.48f, 0.14f), 160, 50);
        _hostBtn.Pressed += () => { _net.HostGame(); RefreshLobby(); };

        _ipInput = new LineEdit { Text = "127.0.0.1", PlaceholderText = "Host IP...", CustomMinimumSize = new Vector2(200, 50) };
        _joinBtn = MakeBtn("Join Game", new Color(0.06f, 0.34f, 0.70f), 160, 50);
        _joinBtn.Pressed += () => {
            _net.JoinGame(_ipInput.Text);
            _statusLabel!.Text = $"Connecting to {_ipInput.Text}...";
        };

        connRow.AddChild(_hostBtn);
        connRow.AddChild(_ipInput);
        connRow.AddChild(_joinBtn);
        _mainBox.AddChild(connRow);

        _statusLabel = new Label { Text = "", HorizontalAlignment = HorizontalAlignment.Center };
        _statusLabel.AddThemeColorOverride("font_color", new Color(0.7f, 0.7f, 0.7f));
        _mainBox.AddChild(_statusLabel);

        _yourSeatLabel = new Label { Text = "", HorizontalAlignment = HorizontalAlignment.Center };
        _mainBox.AddChild(_yourSeatLabel);

        // Seat list
        var seatTitle = new Label { Text = "Seats", HorizontalAlignment = HorizontalAlignment.Center };
        seatTitle.AddThemeFontSizeOverride("font_size", 20);
        _mainBox.AddChild(seatTitle);

        for (int i = 0; i < 6; i++)
        {
            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            row.AddThemeConstantOverride("separation", 10);
            int idx = i;

            var nameLabel = new Label { Text = SeatNames[i], CustomMinimumSize = new Vector2(130, 0) };
            _seatLabels[i] = new Label { Text = "Empty", CustomMinimumSize = new Vector2(180, 0) };

            var btn = new Button { Text = "Cycle", CustomMinimumSize = new Vector2(80, 30) };
            _seatBtns[i] = btn;
            btn.Pressed += () => CycleSeat(idx);

            row.AddChild(nameLabel);
            row.AddChild(_seatLabels[i]);
            row.AddChild(btn);
            _mainBox.AddChild(row);
        }

        _startBtn = MakeBtn("Start Game", new Color(0.85f, 0.15f, 0.15f), 200, 50);
        _startBtn.Pressed += StartGame;
        _mainBox.AddChild(_startBtn);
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
        bool connected = _net.LocalPeerId > 1 || isHost; // peer 1 = server, >1 = client

        // Show local IP for host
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

        // Button visibility
        _hostBtn!.Visible = !connected;
        _ipInput!.Visible = !connected;
        _joinBtn!.Visible = !connected;
        _startBtn!.Visible = isHost;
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
