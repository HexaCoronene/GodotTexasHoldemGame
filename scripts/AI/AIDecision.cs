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
		double noise = (_rng.NextDouble() - 0.5) * 20;
		int adjusted = (int)Clamp(strength + noise, 0, 100);

		// No bet to call → check or bet
		if (callAmount <= 0)
		{
			bool bluff = _rng.NextDouble() < 0.15;
			if (bluff || adjusted > 45)
			{
				int raise = game.MinRaise * (1 + _rng.Next(4));
				return (ActionType.Raise, Max(game.MinRaise, Min(raise, player.Chips)));
			}
			return (ActionType.Check, 0);
		}

		// Facing a bet → fold, call, or raise
		if (adjusted < 15) return (ActionType.Fold, 0);
		if (adjusted < 35 && callAmount > player.Chips * 0.25) return (ActionType.Fold, 0);

		if (adjusted > 60 && _rng.NextDouble() < 0.35)
		{
			int raise = callAmount + game.MinRaise * (1 + _rng.Next(4));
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
			HandType.HighCard      => 8,
			HandType.OnePair       => 35,
			HandType.TwoPair       => 50,
			HandType.ThreeOfAKind  => 60,
			HandType.Straight      => 72,
			HandType.Flush         => 78,
			HandType.FullHouse     => 85,
			HandType.FourOfAKind   => 92,
			HandType.StraightFlush => 97,
			HandType.RoyalFlush    => 100,
			_ => 0
		};
	}

	private static int PreFlopStrength(IReadOnlyList<Card> hole)
	{
		var cards = hole.OrderByDescending(c => c.Value).ToList();
		var (a, b) = (cards[0], cards[1]);

		if (a.Value == b.Value)             return (int)Clamp(60 + (a.Value - 2) * 4, 0, 100);
		if (a.Value >= 12 && b.Value >= 10) return (int)Clamp(50 + (a.Value - 11) * 10, 0, 95);
		if (a.Suit == b.Suit && a.Value >= 10) return (int)Clamp(35 + (a.Value - 9) * 8, 0, 80);
		if (Abs(a.Value - b.Value) <= 2)    return (int)Clamp(20 + (a.Value - 2) * 2, 0, 60);
		return (int)Clamp((a.Value + b.Value) * 2, 0, 50);
	}
}
