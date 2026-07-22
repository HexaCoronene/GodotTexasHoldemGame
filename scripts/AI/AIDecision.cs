using System;
using System.Collections.Generic;
using System.Linq;
using TexasHoldem.Core;
using static System.Math;

namespace TexasHoldem.AI;

public static class AIDecision
{
    private static readonly Random _rng = new();

    public static (ActionType Type, int Amount) Decide(PlayerData player, GameEngine game)
    {
        int strength = EvaluateStrength(player.HoleCards, game.CommunityCards);
        int callAmount = game.CurrentBet - player.CurrentBet;
        double noise = (_rng.NextDouble() - 0.5) * 15;
        int adjusted = (int)Clamp(strength + noise, 0, 100);

        // No bet to call
        if (callAmount <= 0)
        {
            if (adjusted > 70 && _rng.NextDouble() < 0.6)
            {
                int raise = game.MinRaise * (1 + _rng.Next(3));
                return (ActionType.Raise, Max(game.MinRaise, Min(raise, player.Chips)));
            }
            return (ActionType.Check, 0);
        }

        // Must call or fold
        if (adjusted < 20) return (ActionType.Fold, 0);
        if (adjusted < 45 && callAmount > player.Chips * 0.3) return (ActionType.Fold, 0);

        if (adjusted > 75 && _rng.NextDouble() < 0.4)
        {
            int raise = callAmount + game.MinRaise * (1 + _rng.Next(3));
            return (ActionType.Raise, Min(raise, player.Chips));
        }

        return callAmount >= player.Chips
            ? (ActionType.Call, player.Chips)
            : (ActionType.Call, callAmount);
    }

    public static int EvaluateStrength(IReadOnlyList<Card> hole, IReadOnlyList<Card> community)
    {
        if (community.Count == 0)
            return PreFlopStrength(hole);

        var result = HandEvaluator.Evaluate(hole, community);
        return result.Type switch
        {
            HandType.HighCard      => 5,
            HandType.OnePair       => 25,
            HandType.TwoPair       => 40,
            HandType.ThreeOfAKind  => 55,
            HandType.Straight      => 65,
            HandType.Flush         => 70,
            HandType.FullHouse     => 80,
            HandType.FourOfAKind   => 90,
            HandType.StraightFlush => 95,
            HandType.RoyalFlush    => 100,
            _ => 0
        };
    }

    private static int PreFlopStrength(IReadOnlyList<Card> hole)
    {
        var cards = hole.OrderByDescending(c => c.Value).ToList();
        var (a, b) = (cards[0], cards[1]);

        if (a.Value == b.Value)             return (int)Clamp(60 + (a.Value - 2) * 4, 0, 100);  // pair
        if (a.Value >= 12 && b.Value >= 10) return (int)Clamp(50 + (a.Value - 11) * 10, 0, 95);  // premium
        if (a.Suit == b.Suit && a.Value >= 10) return (int)Clamp(35 + (a.Value - 9) * 8, 0, 80);  // suited
        if (Abs(a.Value - b.Value) <= 2)    return (int)Clamp(20 + (a.Value - 2) * 2, 0, 60);     // connectors
        return (int)Clamp((a.Value + b.Value) * 2, 0, 50);
    }
}
