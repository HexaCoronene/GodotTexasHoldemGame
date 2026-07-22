namespace TexasHoldem.Core;

public enum Suit { Spades, Hearts, Diamonds, Clubs }

public enum Rank { Two = 2, Three, Four, Five, Six, Seven, Eight, Nine, Ten, Jack, Queen, King, Ace }

public record struct Card(Suit Suit, Rank Rank)
{
    public int Value => (int)Rank;
    public bool IsRed => Suit is Suit.Hearts or Suit.Diamonds;

    public string SuitSymbol => Suit switch
    {
        Suit.Spades   => "♠",
        Suit.Hearts   => "♥",
        Suit.Diamonds => "♦",
        Suit.Clubs    => "♣",
        _ => "?"
    };

    public string RankString => Rank switch
    {
        Rank.Two   => "2",  Rank.Three => "3", Rank.Four => "4",
        Rank.Five  => "5",  Rank.Six   => "6", Rank.Seven => "7",
        Rank.Eight => "8",  Rank.Nine  => "9", Rank.Ten   => "10",
        Rank.Jack  => "J",  Rank.Queen => "Q", Rank.King  => "K",
        Rank.Ace   => "A",
        _ => "?"
    };

    public override string ToString() => $"{RankString}{SuitSymbol}";
}
