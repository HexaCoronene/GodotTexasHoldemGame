using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using TexasHoldem.Core;
using ActionType = TexasHoldem.Core.ActionType;

namespace TexasHoldem.Network;

public partial class NetworkManager : Node
{
    public const int Port = 9999;
    public const int MaxPlayers = 6;

    public bool IsHost { get; private set; }
    public bool HasPeer
    {
        get { try { return Multiplayer.MultiplayerPeer != null; } catch { return false; } }
    }
    public int LocalPeerId => HasPeer ? Multiplayer.GetUniqueId() : -1;

    public GameEngine? Engine { get; set; }

    public SeatSlot[] Slots { get; } = Enumerable.Range(0, MaxPlayers).Select(_ => new SeatSlot()).ToArray();

    public event Action? LobbyChanged;
    public event Action<GameState>? StateReceived;
    public event Action<int, string, string>? HoleCardsReceived; // peerId, card1, card2
    public event Action<int>? YourTurnReceived; // seatIndex
    public event Action<int, string, string>? ShowdownReceived; // winnerIdx, name, reason

    public override void _Ready()
    {
        Multiplayer.PeerConnected += OnPeerConnected;
        Multiplayer.PeerDisconnected += OnPeerDisconnected;
    }

    // ---- Host ----

    public string LocalPlayerName { get; set; } = "You";

    public void HostGame()
    {
        var peer = new ENetMultiplayerPeer();
        var err = peer.CreateServer(Port, MaxPlayers);
        if (err != Error.Ok) { GD.PrintErr("Failed to host"); return; }
        Multiplayer.MultiplayerPeer = peer;
        IsHost = true;
        GD.Print($"Hosting on port {Port}, peerId={LocalPeerId}");

        // Assign host to slot 0
        Slots[0].Type = SeatType.Human;
        Slots[0].PlayerName = LocalPlayerName;
        Slots[0].PeerId = LocalPeerId;
        Slots[0].Ready = true;

        // Default: all other seats wait for remote players
        for (int i = 1; i < MaxPlayers; i++)
            SetSlot(i, SeatType.Remote);

        LobbyChanged?.Invoke();
    }

    public void SetSlot(int slotIndex, SeatType type)
    {
        if (!IsHost || slotIndex == 0) return;
        Slots[slotIndex].Type = type;
        Slots[slotIndex].PlayerName = type switch
        {
            SeatType.AI => $"AI-{slotIndex}",
            SeatType.Remote => "Waiting...",
            _ => ""
        };
        Slots[slotIndex].PeerId = -1;
        Slots[slotIndex].Ready = type != SeatType.Remote;
        LobbyChanged?.Invoke();
    }

    public void FillWithAI()
    {
        if (!IsHost) return;
        for (int i = 0; i < MaxPlayers; i++)
        {
            if (Slots[i].Type != SeatType.Human)
                SetSlot(i, SeatType.AI);
        }
        LobbyChanged?.Invoke();
    }

    public bool IsQuickPlay { get; private set; }

    public void QuickPlay()
    {
        IsQuickPlay = true;
        // Build engine: 1 human + 5 AI
        var engine = new GameEngine();
        engine.Players.Clear();
        engine.Players.Add(new PlayerData(LocalPlayerName, true, 1000));
        for (int i = 1; i < 6; i++)
            engine.Players.Add(new PlayerData($"AI-{i}", false, 1000));
        Engine = engine;
        IsHost = true; // so TableController enters host mode
        GetTree().CreateTimer(0.1f).Timeout += () => GetTree().ChangeSceneToFile("res://scenes/table.tscn");
    }

    // ---- Client ----

    public void JoinGame(string ip)
    {
        var peer = new ENetMultiplayerPeer();
        var err = peer.CreateClient(ip, Port);
        if (err != Error.Ok) { GD.PrintErr("Failed to join"); return; }
        Multiplayer.MultiplayerPeer = peer;
        GD.Print($"Connecting to {ip}:{Port}...");
    }

    // ---- Callbacks ----

    private void OnPeerConnected(long id)
    {
        GD.Print($"Peer connected: {id}");
        if (IsHost)
        {
            for (int i = 1; i < MaxPlayers; i++)
            {
                if (Slots[i].Type == SeatType.Remote && Slots[i].PeerId == -1)
                {
                    Slots[i].PeerId = (int)id;
                    Slots[i].PlayerName = $"Player {id}";
                    Slots[i].Ready = true;
                    RpcId(id, nameof(RpcAssignSlot), i);
                    SyncLobbyToAll();
                    LobbyChanged?.Invoke();
                    return;
                }
            }
        }
    }

    private void OnPeerDisconnected(long id)
    {
        GD.Print($"Peer disconnected: {id}");
        for (int i = 0; i < MaxPlayers; i++)
        {
            if (Slots[i].PeerId == (int)id)
            {
                Slots[i].PeerId = -1;
                Slots[i].PlayerName = "Waiting...";
                Slots[i].Ready = false;
                SyncLobbyToAll();
                LobbyChanged?.Invoke();
            }
        }
    }

    // ---- RPC: Lobby ----

    [Rpc(MultiplayerApi.RpcMode.Authority)]
    private void RpcAssignSlot(int slotIndex)
    {
        GD.Print($"Assigned to slot {slotIndex}");
    }

    private void SyncLobbyToAll()
    {
        if (!IsHost) return;
        var types = Slots.Select(s => (int)s.Type).ToArray();
        var names = Slots.Select(s => s.PlayerName).ToArray();
        var peers = Slots.Select(s => s.PeerId).ToArray();
        Rpc(nameof(RpcSyncLobby), types, names, peers);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
    private void RpcSyncLobby(int[] types, string[] names, int[] peers)
    {
        for (int i = 0; i < MaxPlayers && i < types.Length; i++)
        {
            Slots[i].Type = (SeatType)types[i];
            Slots[i].PlayerName = names[i];
            Slots[i].PeerId = peers[i];
        }
        LobbyChanged?.Invoke();
    }

    // ---- RPC: Game by Host ----

    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
    public void RpcStartGame(string[] names, bool[] isHuman, int[] chips)
    {
        if (!IsHost)
        {
            Engine = new GameEngine();
            Engine.Players.Clear();
            for (int i = 0; i < names.Length; i++)
                Engine.Players.Add(new PlayerData(names[i], isHuman[i], chips[i]));
        }
        GetTree().ChangeSceneToFile("res://scenes/table.tscn");
    }

    [Rpc(MultiplayerApi.RpcMode.Authority)]
    public void RpcSetHoleCards(string c1, string c2)
    {
        HoleCardsReceived?.Invoke(LocalPeerId, c1, c2);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority)]
    public void RpcYourTurn() => YourTurnReceived?.Invoke(0);

    // Sent by server to all
    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
    public void RpcSyncState(
        int[] chips, int[] folded, int[] allIn, int[] currentBet,
        string[] lastAction, string communityCards,
        int pot, int currentBetAmount, int activeIdx, int dealerIdx,
        int phase, bool roundComplete, string winInfo)
    {
        var cards = communityCards.Split('|', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => ParseCard(s)).Where(c => c.HasValue).Select(c => c!.Value).ToList();

        var state = new GameState
        {
            Chips = chips, Folded = folded.Select(f => f != 0).ToArray(),
            AllIn = allIn.Select(a => a != 0).ToArray(), CurrentBet = currentBet,
            LastAction = lastAction, CommunityCards = cards,
            Pot = pot, CurrentBetAmount = currentBetAmount,
            ActiveIndex = activeIdx, DealerIndex = dealerIdx,
            Phase = phase, RoundComplete = roundComplete, WinInfo = winInfo
        };
        StateReceived?.Invoke(state);
    }

    // Sent by clients to host
    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    public void RpcAction(int actionType, int amount)
    {
        if (!IsHost || Engine == null) return;
        int sender = Multiplayer.GetRemoteSenderId();
        // Find which seat this peer occupies
        int seatIdx = -1;
        for (int i = 0; i < MaxPlayers; i++)
            if (Slots[i].PeerId == sender) { seatIdx = i; break; }
        if (seatIdx < 0 || seatIdx >= Engine.Players.Count) return;

        Engine.HandleAction(Engine.Players[seatIdx], (ActionType)actionType, amount);
        BroadcastState();
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    public void RpcReady() { }

    // ---- Host Sync ----

    public void BroadcastState()
    {
        if (!IsHost || Engine == null) return;

        var pl = Engine.Players;
        var cc = string.Join("|", Engine.CommunityCards.Select(c => $"{c.RankString}{c.SuitSymbol}"));
        var winInfo = "";
        if (Engine.RoundComplete && Engine.Winners.Count > 0)
            winInfo = $"{Engine.Winners[0].Name}|{Engine.WinReason}";

        Rpc(nameof(RpcSyncState),
            pl.Select(p => p.Chips).ToArray(),
            pl.Select(p => p.Folded ? 1 : 0).ToArray(),
            pl.Select(p => p.AllIn ? 1 : 0).ToArray(),
            pl.Select(p => p.CurrentBet).ToArray(),
            pl.Select(p => p.LastAction).ToArray(),
            cc,
            Engine.Pot,
            Engine.CurrentBet,
            Engine.ActiveIndex,
            Engine.DealerIndex,
            (int)Engine.Phase,
            Engine.RoundComplete,
            winInfo);

        // Send hole cards privately to each peer
        for (int i = 0; i < MaxPlayers; i++)
        {
            if (Slots[i].PeerId > 0 && Slots[i].PeerId != LocalPeerId
                && Engine.Players[i].HoleCards.Count == 2)
            {
                var hc = Engine.Players[i].HoleCards;
                RpcId(Slots[i].PeerId, nameof(RpcSetHoleCards),
                    $"{hc[0].RankString}{hc[0].SuitSymbol}",
                    $"{hc[1].RankString}{hc[1].SuitSymbol}");
            }
        }

        // Notify current player if remote
        if (!Engine.RoundComplete && Engine.ActivePlayer != null)
        {
            int activeSeat = Engine.ActiveIndex;
            if (Slots[activeSeat].PeerId > 0 && Slots[activeSeat].PeerId != LocalPeerId)
                RpcId(Slots[activeSeat].PeerId, nameof(RpcYourTurn));
        }
    }

    // ---- Helpers ----

    public static Card? ParseCard(string s)
    {
        if (string.IsNullOrEmpty(s) || s.Length < 2) return null;
        string rankStr = s[..^1], suitChar = s[^1..];
        Core.Suit? suit = suitChar switch { "♠" => Core.Suit.Spades, "♥" => Core.Suit.Hearts, "♦" => Core.Suit.Diamonds, "♣" => Core.Suit.Clubs, _ => null };
        if (suit == null) return null;
        Core.Rank? rank = rankStr switch { "2" => Core.Rank.Two, "3" => Core.Rank.Three, "4" => Core.Rank.Four, "5" => Core.Rank.Five, "6" => Core.Rank.Six, "7" => Core.Rank.Seven, "8" => Core.Rank.Eight, "9" => Core.Rank.Nine, "10" => Core.Rank.Ten, "J" => Core.Rank.Jack, "Q" => Core.Rank.Queen, "K" => Core.Rank.King, "A" => Core.Rank.Ace, _ => null };
        if (rank == null) return null;
        return new Card(suit.Value, rank.Value);
    }
}

// Lightweight game state for network sync
public class GameState
{
    public int[] Chips = [], CurrentBet = [];
    public bool[] Folded = [], AllIn = [];
    public string[] LastAction = [];
    public List<Card> CommunityCards = new();
    public int Pot, CurrentBetAmount, ActiveIndex, DealerIndex, Phase;
    public bool RoundComplete;
    public string WinInfo = "";
}
