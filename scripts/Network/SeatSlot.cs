namespace TexasHoldem.Network;

public enum SeatType { Empty, Human, AI, Remote }

public class SeatSlot
{
    public SeatType Type { get; set; } = SeatType.Empty;
    public string PlayerName { get; set; } = "";
    public int PeerId { get; set; } = -1;
    public bool Ready { get; set; }

    public bool IsOccupied => Type != SeatType.Empty;
    public bool NeedsAI => Type == SeatType.AI;
    public bool IsRemote => Type == SeatType.Remote;
}
