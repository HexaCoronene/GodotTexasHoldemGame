using System;
using System.Collections.Generic;
using System.Linq;

namespace TexasHoldem.Core;

public enum GamePhase { Idle, PreFlop, Flop, Turn, River, Showdown }

public class GameEngine
{
    public const int SmallBlind = 10;
    public const int BigBlind = 20;
    public const int StartingChips = 1000;

    public List<PlayerData> Players { get; } = new();
    public List<Card> CommunityCards { get; } = new(5);
    public Deck Deck { get; } = new();
    public int Pot { get; set; }
    public int CurrentBet { get; set; }
    public int DealerIndex { get; set; }
    public int ActiveIndex { get; set; }
    public int MinRaise { get; set; } = BigBlind;
    public GamePhase Phase { get; set; } = GamePhase.Idle;
    public bool RoundComplete { get; set; }
    public HandResult? WinningHand { get; set; }
    public List<PlayerData> Winners { get; } = new();
    public string WinReason { get; set; } = "";

    // Events for Godot UI
    public event Action? StateChanged;
    public event Action<string>? MessageLogged;

    public GameEngine()
    {
        string[] names = ["You", "Alice", "Bob", "Carol", "Dave", "Eve"];
        for (int i = 0; i < 6; i++)
            Players.Add(new PlayerData(names[i], i == 0, StartingChips));
    }

    public PlayerData ActivePlayer => Players[ActiveIndex];

    public void StartHand()
    {
        Deck.Reset();
        CommunityCards.Clear();
        Pot = 0;
        CurrentBet = BigBlind;
        MinRaise = BigBlind;
        RoundComplete = false;
        WinningHand = null;
        Winners.Clear();
        WinReason = "";

        foreach (var p in Players) p.Reset();

        // Deal 2 cards to each active player
        foreach (var p in Players.Where(p => p.Chips > 0))
        {
            p.HoleCards.Add(Deck.Deal());
            p.HoleCards.Add(Deck.Deal());
        }

        // Post blinds
        var sb = GetNextActive(DealerIndex);
        if (sb != null)
        {
            int amount = Math.Min(SmallBlind, sb.Chips);
            sb.Chips -= amount;
            sb.CurrentBet = amount;
            Pot += amount;
            if (sb.Chips == 0) sb.AllIn = true;
        }

        var bb = sb != null ? GetNextActive(Players.IndexOf(sb)) : null;
        if (bb != null)
        {
            int amount = Math.Min(BigBlind, bb.Chips);
            bb.Chips -= amount;
            bb.CurrentBet = amount;
            Pot += amount;
            if (bb.Chips == 0) bb.AllIn = true;
        }

        Phase = GamePhase.PreFlop;
        ActiveIndex = bb != null ? GetNextActiveIndex(Players.IndexOf(bb)) : 0;
        CheckEarlyEnd();
        NotifyStateChanged();
    }

    public List<(ActionType Type, int Amount)> GetValidActions(PlayerData player)
    {
        var actions = new List<(ActionType, int)>();
        if (player.Folded || player.AllIn) return actions;

        int callAmount = CurrentBet - player.CurrentBet;

        if (callAmount <= 0)
        {
            actions.Add((ActionType.Check, 0));
            if (player.Chips > MinRaise)
                actions.Add((ActionType.Raise, MinRaise));
        }
        else
        {
            actions.Add((ActionType.Fold, 0));
            int actualCall = Math.Min(callAmount, player.Chips);
            actions.Add((ActionType.Call, actualCall));
            if (player.Chips > callAmount + MinRaise)
                actions.Add((ActionType.Raise, MinRaise));
            else if (player.Chips > callAmount)
                actions.Add((ActionType.Raise, player.Chips));
        }

        return actions;
    }

    public void HandleAction(PlayerData player, ActionType action, int amount = 0)
    {
        if (player.Folded || player.AllIn || RoundComplete) return;

        switch (action)
        {
            case ActionType.Fold:
                player.Folded = true;
                player.LastAction = "Fold";
                Log($"{player.Name} folds");
                CheckEarlyEnd();
                if (!RoundComplete) AdvanceToNextPlayer();
                break;

            case ActionType.Check:
                player.LastAction = "Check";
                Log($"{player.Name} checks");
                AdvanceToNextPlayer();
                break;

            case ActionType.Call:
                int callAmt = Math.Min(CurrentBet - player.CurrentBet, player.Chips);
                player.Chips -= callAmt;
                player.CurrentBet += callAmt;
                Pot += callAmt;
                player.LastAction = $"Call {callAmt}";
                if (player.Chips == 0) player.AllIn = true;
                Log($"{player.Name} calls {callAmt}{(player.AllIn ? " (ALL IN)" : "")}");
                AdvanceToNextPlayer();
                break;

            case ActionType.Raise:
                // amount is the raise increment over current bet
                int totalNeeded = CurrentBet + amount - player.CurrentBet;
                int actual = Math.Min(totalNeeded, player.Chips);
                player.Chips -= actual;
                player.CurrentBet += actual;
                Pot += actual;
                CurrentBet = player.CurrentBet;
                MinRaise = amount;
                player.LastAction = $"Raise to {player.CurrentBet}";
                if (player.Chips == 0) player.AllIn = true;
                Log($"{player.Name} raises to {player.CurrentBet}{(player.AllIn ? " (ALL IN)" : "")}");
                AdvanceToNextPlayer();
                break;
        }

        NotifyStateChanged();
    }

    public void StartIdle()
    {
        Phase = GamePhase.Idle;
        RoundComplete = true;
        NotifyStateChanged();
    }

    // ---- Internal ----

    private void AdvanceToNextPlayer()
    {
        var playersToAct = Players.Where(p => !p.Folded && p.Chips > 0 && !p.AllIn).ToList();
        if (playersToAct.Count == 0)
        {
            RunShowdown();
            return;
        }

        // Check if betting round complete
        bool allMatched = playersToAct.All(p => p.CurrentBet == CurrentBet);
        bool allActed = playersToAct.All(p => p.LastAction != "");

        if (allMatched && allActed)
        {
            AdvancePhase();
            return;
        }

        int nextIdx = GetNextActiveIndex(ActiveIndex);
        if (nextIdx == -1)
        {
            AdvancePhase();
            return;
        }
        ActiveIndex = nextIdx;
    }

    private void AdvancePhase()
    {
        foreach (var p in Players)
        {
            p.CurrentBet = 0;
            p.LastAction = "";
        }
        CurrentBet = 0;
        MinRaise = BigBlind;

        switch (Phase)
        {
            case GamePhase.PreFlop:
                CommunityCards.Add(Deck.Deal());
                CommunityCards.Add(Deck.Deal());
                CommunityCards.Add(Deck.Deal());
                Phase = GamePhase.Flop;
                Log("--- Flop ---");
                break;
            case GamePhase.Flop:
                CommunityCards.Add(Deck.Deal());
                Phase = GamePhase.Turn;
                Log("--- Turn ---");
                break;
            case GamePhase.Turn:
                CommunityCards.Add(Deck.Deal());
                Phase = GamePhase.River;
                Log("--- River ---");
                break;
            case GamePhase.River:
                RunShowdown();
                return;
        }

        int firstToAct = GetNextActiveIndex(DealerIndex);
        if (firstToAct == -1) { RunShowdown(); return; }
        ActiveIndex = firstToAct;
    }

    private void CheckEarlyEnd()
    {
        var live = Players.Where(p => !p.Folded).ToList();
        if (live.Count > 1) return;

        var winner = live.FirstOrDefault();
        if (winner != null)
        {
            winner.Chips += Pot;
            Winners.Add(winner);
            WinReason = "All others folded";
            Phase = GamePhase.Showdown;
            RoundComplete = true;
        }
    }

    private void RunShowdown()
    {
        var remaining = Players.Where(p => !p.Folded).ToList();

        // Deal remaining cards
        while (CommunityCards.Count < 5)
            CommunityCards.Add(Deck.Deal());

        var results = remaining
            .Select(p => (Player: p, Hand: HandEvaluator.Evaluate(p.HoleCards, CommunityCards)))
            .OrderByDescending(r => r.Hand, Comparer<HandResult>.Create((a, b) => HandEvaluator.Compare(a, b)))
            .ToList();

        var best = results.First();
        best.Player.Chips += Pot;
        Winners.Add(best.Player);
        WinningHand = best.Hand;
        WinReason = best.Hand.Name;
        Phase = GamePhase.Showdown;
        RoundComplete = true;

        Log($"Winner: {best.Player.Name} with {best.Hand.Name}!");
    }

    // ---- Helpers ----

    private PlayerData? GetNextActive(int fromIndex)
    {
        for (int i = 1; i <= Players.Count; i++)
        {
            var p = Players[(fromIndex + i) % Players.Count];
            if (p.Chips > 0 && !p.Folded) return p;
        }
        return null;
    }

    private int GetNextActiveIndex(int fromIndex)
    {
        for (int i = 1; i <= Players.Count; i++)
        {
            int idx = (fromIndex + i) % Players.Count;
            if (Players[idx].Chips > 0 && !Players[idx].Folded) return idx;
        }
        return -1;
    }

    private void Log(string msg) => MessageLogged?.Invoke(msg);
    private void NotifyStateChanged() => StateChanged?.Invoke();
}
