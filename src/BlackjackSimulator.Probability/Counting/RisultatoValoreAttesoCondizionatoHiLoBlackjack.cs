using System.Collections.ObjectModel;
using System.Numerics;
using BlackjackSimulator.Core.Blackjack;

namespace BlackjackSimulator.Probability.Counting;

public sealed record StatisticaValoreAttesoCondizionatoHiLoBlackjack(
    AzioneGiocatoreBlackjack Azione,
    double Media,
    double DeviazioneStandardTraComposizioni,
    double Minimo,
    double Massimo,
    int NumeroOsservazioni,
    double? ErroreStandardStima,
    double? IntervalloConfidenza95Inferiore,
    double? IntervalloConfidenza95Superiore);

public sealed class RisultatoValoreAttesoCondizionatoHiLoBlackjack
{
    internal RisultatoValoreAttesoCondizionatoHiLoBlackjack(
        RichiestaValoreAttesoCondizionatoHiLoBlackjack richiesta,
        MetodoIntegrazioneEvCondizionatoHiLoBlackjack metodo,
        DistribuzionePosterioriRangoHiLoBlackjack posteriori,
        IDictionary<AzioneGiocatoreBlackjack, StatisticaValoreAttesoCondizionatoHiLoBlackjack> statistiche,
        IReadOnlyList<AzioneGiocatoreBlackjack> azioniOttimali,
        int numeroCampioni,
        int composizioniDistinteValutate,
        BigInteger numeroComposizioniPosteriori,
        double? massaPosterioreEnumerata)
    {
        Richiesta = richiesta;
        Metodo = metodo;
        Posteriori = posteriori;
        Statistiche = new ReadOnlyDictionary<AzioneGiocatoreBlackjack, StatisticaValoreAttesoCondizionatoHiLoBlackjack>(
            new Dictionary<AzioneGiocatoreBlackjack, StatisticaValoreAttesoCondizionatoHiLoBlackjack>(statistiche));
        AzioniOttimali = Array.AsReadOnly(azioniOttimali.ToArray());
        AzioneMigliore = AzioniOttimali[0];
        ValoreAttesoMigliore = Statistiche[AzioneMigliore].Media;
        NumeroCampioni = numeroCampioni;
        ComposizioniDistinteValutate = composizioniDistinteValutate;
        NumeroComposizioniPosteriori = numeroComposizioniPosteriori;
        MassaPosterioreEnumerata = massaPosterioreEnumerata;
    }

    public const string VersioneSchema = "blackjack-hilo-count-conditioned-ev-v1";

    public RichiestaValoreAttesoCondizionatoHiLoBlackjack Richiesta { get; }

    public MetodoIntegrazioneEvCondizionatoHiLoBlackjack Metodo { get; }

    public bool IsEsatto => Metodo == MetodoIntegrazioneEvCondizionatoHiLoBlackjack.Esatto;

    public DistribuzionePosterioriRangoHiLoBlackjack Posteriori { get; }

    public IReadOnlyDictionary<AzioneGiocatoreBlackjack, StatisticaValoreAttesoCondizionatoHiLoBlackjack>
        Statistiche { get; }

    public IReadOnlyList<AzioneGiocatoreBlackjack> AzioniOttimali { get; }

    public AzioneGiocatoreBlackjack AzioneMigliore { get; }

    public double ValoreAttesoMigliore { get; }

    public int NumeroCampioni { get; }

    public int ComposizioniDistinteValutate { get; }

    public BigInteger NumeroComposizioniPosteriori { get; }

    public double? MassaPosterioreEnumerata { get; }

    public StatisticaValoreAttesoCondizionatoHiLoBlackjack this[AzioneGiocatoreBlackjack azione] =>
        Statistiche[azione];
}
