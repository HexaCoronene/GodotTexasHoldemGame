using System;
using System.Collections.Generic;
using System.Linq;

namespace TexasHoldem.Core;

public enum HandType
{
    HighCard = 0,
    OnePair = 1,
    TwoPair = 2,
    ThreeOfAKind = 3,
    Straight = 4,
    Flush = 5,
    FullHouse = 6,
    FourOfAKind = 7,
    StraightFlush = 8,
    RoyalFlush = 9
}

public record HandResult(HandType Type, int[] Ranks)
{
    public string Name => Type switch
    {
        HandType.HighCard => "High Card",
        HandType.OnePair => "One Pair",
        HandType.TwoPair => "Two Pair",
        HandType.ThreeOfAKind => "Three of a Kind",
        HandType.Straight => "Straight",
        HandType.Flush => "Flush",
        HandType.FullHouse => "Full House",
        HandType.FourOfAKind => "Four of a Kind",
        HandType.StraightFlush => "Straight Flush",
        HandType.RoyalFlush => "Royal Flush",
        _ => "?"
    };
}

public static class HandEvaluator
{
    public static HandResult Evaluate(IReadOnlyList<Card> holeCards, IReadOnlyList<Card> communityCards)
    {
        var allCards = new List<Card>(holeCards.Count + communityCards.Count);
        allCards.AddRange(holeCards);
        allCards.AddRange(communityCards);

        var combos = Combinations(allCards, 5);
        HandResult? best = null;

        foreach (var combo in combos)
        {
            var result = EvaluateFive(combo);
            if (best is null || Compare(result, best) > 0)
                best = result;
        }

        return best!;
    }

    private static HandResult EvaluateFive(Card[] cards)
    {
        var sorted = cards.OrderByDescending(c => c.Value).ToArray();
        bool flush = sorted.All(c => c.Suit == sorted[0].Suit);
        bool straight = false;
        int straightHigh = 0;

        var vals = sorted.Select(c => c.Value).Distinct().OrderByDescending(v => v).ToArray();
        for (int i = 0; i <= vals.Length - 5; i++)
        {
            if (vals[i] - vals[i + 4] == 4) { straight = true; straightHigh = vals[i]; break; }
        }
        // Wheel: A-2-3-4-5
        if (!straight && vals.Contains(14) && vals.Contains(2) && vals.Contains(3) && vals.Contains(4) && vals.Contains(5))
        {
            straight = true; straightHigh = 5;
        }

        var groups = sorted.GroupBy(c => c.Value)
            .Select(g => (Count: g.Count(), Value: g.Key))
            .OrderByDescending(g => g.Count)
            .ThenByDescending(g => g.Value)
            .ToArray();
        var typeCounts = groups.Select(g => g.Count).ToArray();

        // Royal Flush
        if (flush && straight && straightHigh == 14)
            return new HandResult(HandType.RoyalFlush, [14, 13, 12, 11, 10]);

        // Straight Flush
        if (flush && straight)
            return new HandResult(HandType.StraightFlush, Range(straightHigh, 5));

        // Four of a Kind
        if (typeCounts[0] == 4)
        {
            int quad = groups[0].Value, kicker = groups[1].Value;
            return new HandResult(HandType.FourOfAKind, [quad, quad, quad, quad, kicker]);
        }

        // Full House
        if (typeCounts is [3, 2, ..])
        {
            int trip = groups[0].Value, pair = groups[1].Value;
            return new HandResult(HandType.FullHouse, [trip, trip, trip, pair, pair]);
        }

        // Flush
        if (flush)
            return new HandResult(HandType.Flush, sorted.Take(5).Select(c => c.Value).ToArray());

        // Straight
        if (straight)
            return new HandResult(HandType.Straight, Range(straightHigh, 5));

        // Three of a Kind
        if (typeCounts[0] == 3)
        {
            int trip = groups[0].Value;
            var kickers = groups.Skip(1).Select(g => g.Value).OrderByDescending(v => v).ToArray();
            return new HandResult(HandType.ThreeOfAKind, [trip, trip, trip, .. kickers.Take(2)]);
        }

        // Two Pair
        if (typeCounts is [2, 2, ..])
        {
            var pairs = groups.Take(2).Select(g => g.Value).OrderByDescending(v => v).ToArray();
            int kicker = groups[2].Value;
            return new HandResult(HandType.TwoPair, [pairs[0], pairs[0], pairs[1], pairs[1], kicker]);
        }

        // One Pair
        if (typeCounts[0] == 2)
        {
            int pair = groups[0].Value;
            var kickers = groups.Skip(1).Select(g => g.Value).OrderByDescending(v => v).ToArray();
            return new HandResult(HandType.OnePair, [pair, pair, .. kickers.Take(3)]);
        }

        // High Card
        return new HandResult(HandType.HighCard, sorted.Take(5).Select(c => c.Value).ToArray());
    }

    public static int Compare(HandResult a, HandResult b)
    {
        if (a.Type != b.Type) return a.Type.CompareTo(b.Type);
        for (int i = 0; i < 5; i++)
            if (a.Ranks[i] != b.Ranks[i]) return a.Ranks[i].CompareTo(b.Ranks[i]);
        return 0;
    }

    private static int[] Range(int high, int count)
    {
        var result = new int[count];
        for (int i = 0; i < count; i++) result[i] = high - i;
        return result;
    }

    private static List<Card[]> Combinations(List<Card> cards, int k)
    {
        var result = new List<Card[]>();
        var chosen = new Card[k];
        void Combine(int start, int depth)
        {
            if (depth == k) { result.Add([.. chosen]); return; }
            for (int i = start; i < cards.Count; i++) { chosen[depth] = cards[i]; Combine(i + 1, depth + 1); }
        }
        Combine(0, 0);
        return result;
    }
}
