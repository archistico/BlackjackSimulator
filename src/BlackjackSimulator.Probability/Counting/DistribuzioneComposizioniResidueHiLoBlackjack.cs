using System.Collections.ObjectModel;
using System.Numerics;
using BlackjackSimulator.Probability.Dealer;

namespace BlackjackSimulator.Probability.Counting;

public sealed class DistribuzioneComposizioniResidueHiLoBlackjack
{
    private readonly double[] _probabilitaCategorie;
    private readonly double[] _conteggiAttesiCategorie;

    internal DistribuzioneComposizioniResidueHiLoBlackjack(
        RichiestaDistribuzioneComposizioniHiLoBlackjack richiesta,
        IReadOnlyList<StatoComposizioneResiduaHiLoBlackjack> stati,
        BigInteger pesoCondizionatoTotale,
        BigInteger sottoinsiemiOsservabiliTotali,
        double probabilitaRunningCount,
        double conteggioAttesoBasse,
        double conteggioAttesoNeutre,
        double conteggioAttesoAlte,
        double varianzaBasse,
        double varianzaNeutre,
        double varianzaAlte,
        double covarianzaBasseAlte,
        double[] probabilitaCategorie,
        double[] conteggiAttesiCategorie)
    {
        ArgumentNullException.ThrowIfNull(richiesta);
        ArgumentNullException.ThrowIfNull(stati);
        ArgumentNullException.ThrowIfNull(probabilitaCategorie);
        ArgumentNullException.ThrowIfNull(conteggiAttesiCategorie);

        Richiesta = richiesta;
        Stati = new ReadOnlyCollection<StatoComposizioneResiduaHiLoBlackjack>(stati.ToArray());
        PesoCondizionatoTotale = pesoCondizionatoTotale;
        SottoinsiemiOsservabiliTotali = sottoinsiemiOsservabiliTotali;
        ProbabilitaRunningCount = probabilitaRunningCount;
        ConteggioAttesoBasse = conteggioAttesoBasse;
        ConteggioAttesoNeutre = conteggioAttesoNeutre;
        ConteggioAttesoAlte = conteggioAttesoAlte;
        VarianzaBasse = varianzaBasse;
        VarianzaNeutre = varianzaNeutre;
        VarianzaAlte = varianzaAlte;
        CovarianzaBasseAlte = covarianzaBasseAlte;
        _probabilitaCategorie = (double[])probabilitaCategorie.Clone();
        _conteggiAttesiCategorie = (double[])conteggiAttesiCategorie.Clone();
    }

    public const string VersioneSchema = "blackjack-hilo-conditioned-composition-v1";

    public RichiestaDistribuzioneComposizioniHiLoBlackjack Richiesta { get; }

    public IReadOnlyList<StatoComposizioneResiduaHiLoBlackjack> Stati { get; }

    public int NumeroStati => Stati.Count;

    public BigInteger PesoCondizionatoTotale { get; }

    public BigInteger SottoinsiemiOsservabiliTotali { get; }

    /// <summary>
    /// Probabilita di osservare esattamente il running count richiesto dopo
    /// il numero specificato di carte osservate.
    /// </summary>
    public double ProbabilitaRunningCount { get; }

    public double ConteggioAttesoBasse { get; }

    public double ConteggioAttesoNeutre { get; }

    public double ConteggioAttesoAlte { get; }

    public double VarianzaBasse { get; }

    public double VarianzaNeutre { get; }

    public double VarianzaAlte { get; }

    public double CovarianzaBasseAlte { get; }

    public double DeviazioneStandardBasse => Math.Sqrt(Math.Max(0d, VarianzaBasse));

    public double DeviazioneStandardNeutre => Math.Sqrt(Math.Max(0d, VarianzaNeutre));

    public double DeviazioneStandardAlte => Math.Sqrt(Math.Max(0d, VarianzaAlte));

    public double ProbabilitaProssimaCartaBassa =>
        ConteggioAttesoBasse / Richiesta.CarteRimanenti;

    public double ProbabilitaProssimaCartaNeutra =>
        ConteggioAttesoNeutre / Richiesta.CarteRimanenti;

    public double ProbabilitaProssimaCartaAlta =>
        ConteggioAttesoAlte / Richiesta.CarteRimanenti;

    public double ProbabilitaTotaleProssimaCarta =>
        ProbabilitaProssimaCartaBassa +
        ProbabilitaProssimaCartaNeutra +
        ProbabilitaProssimaCartaAlta;

    public double ProbabilitaProssimaCategoria(CategoriaCartaBlackjack categoria) =>
        _probabilitaCategorie[categoria.Indice()];

    public double ConteggioAttesoCategoria(CategoriaCartaBlackjack categoria) =>
        _conteggiAttesiCategorie[categoria.Indice()];

    public double ProbabilitaProssimoAsso =>
        ProbabilitaProssimaCategoria(CategoriaCartaBlackjack.Asso);

    public double ProbabilitaProssimaCartaValoreDieci =>
        ProbabilitaProssimaCategoria(CategoriaCartaBlackjack.Dieci);

    public double SommaProbabilitaStati => Stati.Sum(stato => stato.Probabilita);
}
