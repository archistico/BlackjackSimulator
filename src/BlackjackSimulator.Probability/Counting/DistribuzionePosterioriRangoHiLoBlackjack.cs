using System.Collections.ObjectModel;
using System.Numerics;
using BlackjackSimulator.Probability.Dealer;

namespace BlackjackSimulator.Probability.Counting;

public sealed record PuntoPosterioreConteggioRangoBlackjack(
    int ConteggioResiduo,
    BigInteger PesoCombinatorio,
    double Probabilita);

public sealed class DistribuzionePosterioreRangoBlackjack
{
    internal DistribuzionePosterioreRangoBlackjack(
        CategoriaCartaBlackjack categoria,
        IReadOnlyList<PuntoPosterioreConteggioRangoBlackjack> punti,
        double conteggioAtteso,
        double varianza)
    {
        Categoria = categoria;
        Punti = new ReadOnlyCollection<PuntoPosterioreConteggioRangoBlackjack>(punti.ToArray());
        ConteggioAtteso = conteggioAtteso;
        Varianza = varianza;
    }

    public CategoriaCartaBlackjack Categoria { get; }

    public IReadOnlyList<PuntoPosterioreConteggioRangoBlackjack> Punti { get; }

    public double ConteggioAtteso { get; }

    public double Varianza { get; }

    public double DeviazioneStandard => Math.Sqrt(Math.Max(0d, Varianza));

    public double SommaProbabilita => Punti.Sum(punto => punto.Probabilita);

    public double ProbabilitaConteggio(int conteggioResiduo) =>
        Punti.FirstOrDefault(punto => punto.ConteggioResiduo == conteggioResiduo)?.Probabilita ?? 0d;
}

public sealed class DistribuzionePosterioriRangoHiLoBlackjack
{
    private readonly IReadOnlyDictionary<CategoriaCartaBlackjack, DistribuzionePosterioreRangoBlackjack>
        _distribuzioni;

    internal DistribuzionePosterioriRangoHiLoBlackjack(
        RichiestaPosterioriRangoHiLoBlackjack richiesta,
        BigInteger pesoCondizionatoTotale,
        BigInteger sottoinsiemiStoriciTotali,
        BigInteger numeroComposizioniCongiunte,
        IReadOnlyDictionary<CategoriaCartaBlackjack, DistribuzionePosterioreRangoBlackjack> distribuzioni)
    {
        Richiesta = richiesta;
        PesoCondizionatoTotale = pesoCondizionatoTotale;
        SottoinsiemiStoriciTotali = sottoinsiemiStoriciTotali;
        NumeroComposizioniCongiunte = numeroComposizioniCongiunte;
        _distribuzioni = new ReadOnlyDictionary<CategoriaCartaBlackjack, DistribuzionePosterioreRangoBlackjack>(
            distribuzioni.ToDictionary(coppia => coppia.Key, coppia => coppia.Value));
    }

    public const string VersioneSchema = "blackjack-hilo-rank-posterior-v1";

    public RichiestaPosterioriRangoHiLoBlackjack Richiesta { get; }

    public BigInteger PesoCondizionatoTotale { get; }

    public BigInteger SottoinsiemiStoriciTotali { get; }

    public BigInteger NumeroComposizioniCongiunte { get; }

    public double ProbabilitaRunningCountStoriaCompressa =>
        Rapporto(PesoCondizionatoTotale, SottoinsiemiStoriciTotali);

    public IReadOnlyDictionary<CategoriaCartaBlackjack, DistribuzionePosterioreRangoBlackjack>
        DistribuzioniPerRango => _distribuzioni;

    public DistribuzionePosterioreRangoBlackjack this[CategoriaCartaBlackjack categoria] =>
        _distribuzioni[categoria];

    public double ConteggioAtteso(CategoriaCartaBlackjack categoria) =>
        _distribuzioni[categoria].ConteggioAtteso;

    public double ProbabilitaProssimaCarta(CategoriaCartaBlackjack categoria) =>
        ConteggioAtteso(categoria) / Richiesta.CarteRimanenti;

    public double SommaConteggiAttesi => _distribuzioni.Values.Sum(distribuzione => distribuzione.ConteggioAtteso);

    public double SommaProbabilitaProssimaCarta =>
        Enum.GetValues<CategoriaCartaBlackjack>().Sum(ProbabilitaProssimaCarta);

    private static double Rapporto(BigInteger numeratore, BigInteger denominatore)
    {
        if (denominatore <= BigInteger.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(denominatore));
        }

        return (double)numeratore / (double)denominatore;
    }
}
