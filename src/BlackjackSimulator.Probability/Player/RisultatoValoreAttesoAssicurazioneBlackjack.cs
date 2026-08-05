namespace BlackjackSimulator.Probability.Player;

public sealed record RisultatoValoreAttesoAssicurazioneBlackjack
{
    internal RisultatoValoreAttesoAssicurazioneBlackjack(
        double probabilitaBlackjackBanco,
        double frazionePuntataAssicurazione,
        double moltiplicatoreVincitaAssicurazione,
        double valoreAttesoPerUnitaAssicurazione,
        double valoreAttesoPerUnitaPuntataPrincipale)
    {
        ProbabilitaBlackjackBanco = probabilitaBlackjackBanco;
        FrazionePuntataAssicurazione = frazionePuntataAssicurazione;
        MoltiplicatoreVincitaAssicurazione = moltiplicatoreVincitaAssicurazione;
        ValoreAttesoPerUnitaAssicurazione = valoreAttesoPerUnitaAssicurazione;
        ValoreAttesoPerUnitaPuntataPrincipale = valoreAttesoPerUnitaPuntataPrincipale;
    }

    public double ProbabilitaBlackjackBanco { get; }

    public double FrazionePuntataAssicurazione { get; }

    /// <summary>Profitto per unita di assicurazione; il valore standard e 2.</summary>
    public double MoltiplicatoreVincitaAssicurazione { get; }

    public double ValoreAttesoPerUnitaAssicurazione { get; }

    public double ValoreAttesoPerUnitaPuntataPrincipale { get; }

    public bool IsFavorevole => ValoreAttesoPerUnitaAssicurazione > 0;
}
