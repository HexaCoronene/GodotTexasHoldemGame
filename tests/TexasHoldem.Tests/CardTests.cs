using TexasHoldem.Core;
using Xunit;

namespace TexasHoldem.Tests;

public class CardTests
{
    [Fact]
    public void Card_Creation()
    {
        var c = new Card(Suit.Spades, Rank.Ace);
        Assert.Equal(Suit.Spades, c.Suit);
        Assert.Equal(Rank.Ace, c.Rank);
        Assert.Equal(14, c.Value);
    }

    [Fact]
    public void Card_Color()
    {
        Assert.False(new Card(Suit.Spades, Rank.Ace).IsRed);
        Assert.False(new Card(Suit.Clubs, Rank.King).IsRed);
        Assert.True(new Card(Suit.Hearts, Rank.Queen).IsRed);
        Assert.True(new Card(Suit.Diamonds, Rank.Jack).IsRed);
    }

    [Fact]
    public void Card_RankString_MapsCorrectly()
    {
        Assert.Equal("A", new Card(Suit.Spades, Rank.Ace).RankString);
        Assert.Equal("K", new Card(Suit.Hearts, Rank.King).RankString);
        Assert.Equal("Q", new Card(Suit.Diamonds, Rank.Queen).RankString);
        Assert.Equal("J", new Card(Suit.Clubs, Rank.Jack).RankString);
        Assert.Equal("10", new Card(Suit.Spades, Rank.Ten).RankString);
        Assert.Equal("2", new Card(Suit.Hearts, Rank.Two).RankString);
    }

    [Fact]
    public void Card_SuitSymbol_Correct()
    {
        Assert.Equal("♠", new Card(Suit.Spades, Rank.Ace).SuitSymbol);
        Assert.Equal("♥", new Card(Suit.Hearts, Rank.Ace).SuitSymbol);
        Assert.Equal("♦", new Card(Suit.Diamonds, Rank.Ace).SuitSymbol);
        Assert.Equal("♣", new Card(Suit.Clubs, Rank.Ace).SuitSymbol);
    }
}
