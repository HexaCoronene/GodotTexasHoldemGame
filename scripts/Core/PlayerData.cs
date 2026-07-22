using System.Collections.Generic;

namespace TexasHoldem.Core;

public enum ActionType { Fold, Check, Call, Raise }

public record PlayerAction(ActionType Type, int Amount = 0)
{
    public override string ToString() => Type switch
    {
        ActionType.Fold  => "Fold",
        ActionType.Check => "Check",
        ActionType.Call  => $"Call {Amount}",
        ActionType.Raise => $"Raise to {Amount}",
        _ => "?"
    };
}

public class PlayerData
{
    public string Name { get; }
    public bool IsHuman { get; }
    public int Chips { get; set; }
    public List<Card> HoleCards { get; } = new(2);
    public bool Folded { get; set; }
    public bool AllIn { get; set; }
    public int CurrentBet { get; set; }
    public int TotalHandBet { get; set; }
    public string LastAction { get; set; } = "";

    public PlayerData(string name, bool isHuman, int chips = 1000)
    {
        Name = name;
        IsHuman = isHuman;
        Chips = chips;
    }

    public void Reset()
    {
        HoleCards.Clear();
        Folded = false;
        AllIn = false;
        CurrentBet = 0;
        TotalHandBet = 0;
        LastAction = "";
    }

    public override string ToString() => $"{Name} ({Chips} chips)";
}
