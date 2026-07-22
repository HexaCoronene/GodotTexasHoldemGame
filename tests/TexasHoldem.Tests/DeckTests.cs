using TexasHoldem.Core;
using Xunit;

namespace TexasHoldem.Tests;

public class DeckTests
{
    [Fact]
    public void Deck_Has52Cards()
    {
        var deck = new Deck();
        Assert.Equal(52, deck.Remaining);
    }

    [Fact]
    public void Deck_Deal_DecrementsRemaining()
    {
        var deck = new Deck();
        deck.Deal();
        Assert.Equal(51, deck.Remaining);
    }

    [Fact]
    public void Deck_DealAll_ThenThrows()
    {
        var deck = new Deck();
        for (int i = 0; i < 52; i++) deck.Deal();
        Assert.Equal(0, deck.Remaining);
        Assert.Throws<InvalidOperationException>(() => deck.Deal());
    }

    [Fact]
    public void Deck_Reset_RestoresDeck()
    {
        var deck = new Deck();
        for (int i = 0; i < 10; i++) deck.Deal();
        deck.Reset();
        Assert.Equal(52, deck.Remaining);
    }

    [Fact]
    public void Deck_Shuffle_Randomizes()
    {
        var deck1 = new Deck();
        var cards1 = new List<Card>();
        for (int i = 0; i < 10; i++) cards1.Add(deck1.Deal());

        var deck2 = new Deck();
        var cards2 = new List<Card>();
        for (int i = 0; i < 10; i++) cards2.Add(deck2.Deal());

        // Extremely unlikely two shuffles produce identical first 10 cards
        bool allSame = true;
        for (int i = 0; i < 10; i++)
            if (cards1[i] != cards2[i]) allSame = false;
        Assert.False(allSame);
    }
}
