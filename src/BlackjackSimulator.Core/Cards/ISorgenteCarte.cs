namespace BlackjackSimulator.Core.Cards;

public interface ISorgenteCarte
{
    int CarteRimanenti { get; }

    Carta Pesca();
}
