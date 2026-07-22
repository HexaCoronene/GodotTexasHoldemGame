using TexasHoldem.Core;
using Xunit;

namespace TexasHoldem.Tests;

public class HandEvaluatorTests
{
    private static Card C(Suit s, Rank r) => new(s, r);

    [Fact]
    public void RoyalFlush_Detected()
    {
        var hole = new[] { C(Suit.Spades, Rank.Ace), C(Suit.Spades, Rank.King) };
        var community = new[] {
            C(Suit.Spades, Rank.Queen), C(Suit.Spades, Rank.Jack),
            C(Suit.Spades, Rank.Ten), C(Suit.Hearts, Rank.Two), C(Suit.Diamonds, Rank.Three)
        };
        var result = HandEvaluator.Evaluate(hole, community);
        Assert.Equal(HandType.RoyalFlush, result.Type);
    }

    [Fact]
    public void StraightFlush_Detected()
    {
        var hole = new[] { C(Suit.Hearts, Rank.Nine), C(Suit.Hearts, Rank.Eight) };
        var community = new[] {
            C(Suit.Hearts, Rank.Seven), C(Suit.Hearts, Rank.Six),
            C(Suit.Hearts, Rank.Five), C(Suit.Clubs, Rank.Ace), C(Suit.Diamonds, Rank.Two)
        };
        var result = HandEvaluator.Evaluate(hole, community);
        Assert.Equal(HandType.StraightFlush, result.Type);
        Assert.Equal(9, result.Ranks[0]); // 9-high
    }

    [Fact]
    public void FourOfAKind_Detected()
    {
        var hole = new[] { C(Suit.Spades, Rank.King), C(Suit.Hearts, Rank.King) };
        var community = new[] {
            C(Suit.Diamonds, Rank.King), C(Suit.Clubs, Rank.King),
            C(Suit.Spades, Rank.Ace), C(Suit.Hearts, Rank.Five), C(Suit.Diamonds, Rank.Three)
        };
        var result = HandEvaluator.Evaluate(hole, community);
        Assert.Equal(HandType.FourOfAKind, result.Type);
    }

    [Fact]
    public void FullHouse_Detected()
    {
        var hole = new[] { C(Suit.Spades, Rank.Ace), C(Suit.Hearts, Rank.Ace) };
        var community = new[] {
            C(Suit.Diamonds, Rank.Ace), C(Suit.Clubs, Rank.King),
            C(Suit.Spades, Rank.King), C(Suit.Hearts, Rank.Two), C(Suit.Diamonds, Rank.Three)
        };
        var result = HandEvaluator.Evaluate(hole, community);
        Assert.Equal(HandType.FullHouse, result.Type);
    }

    [Fact]
    public void Flush_Detected()
    {
        var hole = new[] { C(Suit.Clubs, Rank.Ace), C(Suit.Clubs, Rank.Ten) };
        var community = new[] {
            C(Suit.Clubs, Rank.Seven), C(Suit.Clubs, Rank.Four),
            C(Suit.Clubs, Rank.Two), C(Suit.Hearts, Rank.King), C(Suit.Spades, Rank.Queen)
        };
        var result = HandEvaluator.Evaluate(hole, community);
        Assert.Equal(HandType.Flush, result.Type);
    }

    [Fact]
    public void Straight_Detected()
    {
        var hole = new[] { C(Suit.Spades, Rank.Ten), C(Suit.Hearts, Rank.Nine) };
        var community = new[] {
            C(Suit.Diamonds, Rank.Eight), C(Suit.Clubs, Rank.Seven),
            C(Suit.Spades, Rank.Six), C(Suit.Hearts, Rank.Ace), C(Suit.Diamonds, Rank.Two)
        };
        var result = HandEvaluator.Evaluate(hole, community);
        Assert.Equal(HandType.Straight, result.Type);
        Assert.Equal(10, result.Ranks[0]); // 10-high
    }

    [Fact]
    public void Wheel_Straight_AceLow()
    {
        var hole = new[] { C(Suit.Spades, Rank.Ace), C(Suit.Hearts, Rank.Two) };
        var community = new[] {
            C(Suit.Diamonds, Rank.Three), C(Suit.Clubs, Rank.Four),
            C(Suit.Spades, Rank.Five), C(Suit.Hearts, Rank.Nine), C(Suit.Diamonds, Rank.King)
        };
        var result = HandEvaluator.Evaluate(hole, community);
        Assert.Equal(HandType.Straight, result.Type);
        Assert.Equal(5, result.Ranks[0]); // 5-high wheel
    }

    [Fact]
    public void ThreeOfAKind_Detected()
    {
        var hole = new[] { C(Suit.Spades, Rank.Queen), C(Suit.Hearts, Rank.Queen) };
        var community = new[] {
            C(Suit.Diamonds, Rank.Queen), C(Suit.Clubs, Rank.Nine),
            C(Suit.Spades, Rank.Five), C(Suit.Hearts, Rank.Two), C(Suit.Diamonds, Rank.Three)
        };
        var result = HandEvaluator.Evaluate(hole, community);
        Assert.Equal(HandType.ThreeOfAKind, result.Type);
    }

    [Fact]
    public void TwoPair_Detected()
    {
        var hole = new[] { C(Suit.Spades, Rank.King), C(Suit.Hearts, Rank.King) };
        var community = new[] {
            C(Suit.Diamonds, Rank.Queen), C(Suit.Clubs, Rank.Queen),
            C(Suit.Spades, Rank.Five), C(Suit.Hearts, Rank.Two), C(Suit.Diamonds, Rank.Three)
        };
        var result = HandEvaluator.Evaluate(hole, community);
        Assert.Equal(HandType.TwoPair, result.Type);
    }

    [Fact]
    public void OnePair_Detected()
    {
        var hole = new[] { C(Suit.Spades, Rank.Jack), C(Suit.Hearts, Rank.Jack) };
        var community = new[] {
            C(Suit.Diamonds, Rank.Ace), C(Suit.Clubs, Rank.Nine),
            C(Suit.Spades, Rank.Five), C(Suit.Hearts, Rank.Two), C(Suit.Diamonds, Rank.Three)
        };
        var result = HandEvaluator.Evaluate(hole, community);
        Assert.Equal(HandType.OnePair, result.Type);
    }

    [Fact]
    public void HighCard_Detected()
    {
        var hole = new[] { C(Suit.Spades, Rank.Ace), C(Suit.Hearts, Rank.Ten) };
        var community = new[] {
            C(Suit.Diamonds, Rank.Seven), C(Suit.Clubs, Rank.Four),
            C(Suit.Spades, Rank.Two), C(Suit.Hearts, Rank.Nine), C(Suit.Diamonds, Rank.Three)
        };
        var result = HandEvaluator.Evaluate(hole, community);
        Assert.Equal(HandType.HighCard, result.Type);
        Assert.Equal(14, result.Ranks[0]); // Ace high
    }

    [Fact]
    public void RoyalFlush_Beats_StraightFlush()
    {
        var royal = new HandResult(HandType.RoyalFlush, [14, 13, 12, 11, 10]);
        var straightFlush = new HandResult(HandType.StraightFlush, [9, 8, 7, 6, 5]);
        Assert.True(HandEvaluator.Compare(royal, straightFlush) > 0);
    }

    [Fact]
    public void FullHouse_Beats_Flush()
    {
        var fh = new HandResult(HandType.FullHouse, [14, 14, 14, 13, 13]);
        var flush = new HandResult(HandType.Flush, [14, 13, 10, 7, 2]);
        Assert.True(HandEvaluator.Compare(fh, flush) > 0);
    }

    [Fact]
    public void TwoPair_KickerDecides()
    {
        var a = new HandResult(HandType.TwoPair, [14, 14, 13, 13, 10]);
        var b = new HandResult(HandType.TwoPair, [14, 14, 13, 13, 5]);
        Assert.True(HandEvaluator.Compare(a, b) > 0);
    }
}
