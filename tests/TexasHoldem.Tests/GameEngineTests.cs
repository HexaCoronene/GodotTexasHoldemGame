using TexasHoldem.Core;
using Xunit;

namespace TexasHoldem.Tests;

public class GameEngineTests
{
    [Fact]
    public void NewGame_Has6Players()
    {
        var engine = new GameEngine();
        Assert.Equal(6, engine.Players.Count);
        Assert.Equal("You", engine.Players[0].Name);
        Assert.Equal(1000, engine.Players[0].Chips);
    }

    [Fact]
    public void CustomPlayerCount()
    {
        var engine = new GameEngine(4);
        Assert.Equal(4, engine.Players.Count);
    }

    [Fact]
    public void CustomPlayers()
    {
        var engine = new GameEngine(("Host", true), ("Alice", false), ("Bob", false));
        Assert.Equal(3, engine.Players.Count);
        Assert.True(engine.Players[0].IsHuman);
        Assert.False(engine.Players[1].IsHuman);
    }

    [Fact]
    public void StartHand_DealsCards_AndPostsBlinds()
    {
        var engine = new GameEngine(3);
        engine.StartHand();

        // Each player gets 2 cards
        foreach (var p in engine.Players)
            Assert.Equal(2, p.HoleCards.Count);

        // Pot should have blind amounts
        Assert.True(engine.Pot >= 20); // at least BB
        Assert.Equal(GamePhase.PreFlop, engine.Phase);
    }

    [Fact]
    public void HandleAction_Fold_RemovesPlayer()
    {
        var engine = new GameEngine(3);
        engine.StartHand();
        var player = engine.Players[2];
        engine.HandleAction(player, ActionType.Fold, 0);
        Assert.True(player.Folded);
    }

    [Fact]
    public void HandleAction_Call_MatchesBet()
    {
        var engine = new GameEngine(3);
        engine.StartHand();

        // Get a player who needs to call
        var player = engine.ActivePlayer;
        int callAmount = engine.CurrentBet - player.CurrentBet;
        int chipsBefore = player.Chips;

        engine.HandleAction(player, ActionType.Call, callAmount);
        Assert.Equal(chipsBefore - callAmount, player.Chips);
    }

    [Fact]
    public void HandleAction_Check_WhenNoBet()
    {
        var engine = new GameEngine(3);
        engine.StartHand();

        // Find a player who can check (no bet to call)
        var player = engine.Players.FirstOrDefault(p =>
            !p.Folded && !p.AllIn && engine.CurrentBet - p.CurrentBet <= 0);

        if (player != null)
        {
            int chipsBefore = player.Chips;
            engine.HandleAction(player, ActionType.Check, 0);
            Assert.Equal(chipsBefore, player.Chips); // chips unchanged
            Assert.Equal("Check", player.LastAction);
        }
    }

    [Fact]
    public void HandleAction_Raise_IncreasesBet()
    {
        var engine = new GameEngine(3);
        engine.StartHand();

        var player = engine.ActivePlayer;
        int oldBet = engine.CurrentBet;
        engine.HandleAction(player, ActionType.Raise, 40);
        Assert.True(engine.CurrentBet > oldBet);
    }

    [Fact]
    public void GameFlow_CompletesHand()
    {
        var engine = new GameEngine(3);
        engine.StartHand();

        int safety = 0;
        while (!engine.RoundComplete && safety < 200)
        {
            safety++;
            var active = engine.ActivePlayer;
            if (active.Folded || active.AllIn) continue;

            var actions = engine.GetValidActions(active);
            if (actions.Count == 0) break;

            var (type, amount) = actions[^1]; // pick last (most aggressive) action
            engine.HandleAction(active, type, amount);
        }

        // Should reach showdown or someone wins by folds
        Assert.True(engine.RoundComplete);
        Assert.True(engine.Phase == GamePhase.Showdown || engine.Winners.Count > 0);
    }

    [Fact]
    public void EmptySeats_WithZeroChips_Skipped()
    {
        var engine = new GameEngine(("You", true), ("AI-1", false), ("Empty", false));
        engine.Players[2].Chips = 0; // empty seat
        engine.StartHand();

        // Player 2 should not get cards
        Assert.Empty(engine.Players[2].HoleCards);
        // Only 2 active players
        var active = engine.Players.Count(p => p.Chips > 0);
        Assert.Equal(2, active);
    }
}
