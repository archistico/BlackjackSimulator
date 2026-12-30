using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Counting;
using BlackjackSimulator.Core.Strategies;

namespace BlackjackSimulator.Core.Simulation;

public sealed class RunnerSessioneBlackjack
{
    public RisultatoSessioneBlackjack Esegui(
        ConfigurazioneSessioneBlackjack configurazione,
        IStrategiaGiocoBlackjack strategiaGioco,
        IStrategiaPuntataBlackjack strategiaPuntata) =>
        Esegui(configurazione, strategiaGioco, strategiaPuntata, osservatore: null);

    public RisultatoSessioneBlackjack Esegui(
        ConfigurazioneSessioneBlackjack configurazione,
        IStrategiaGiocoBlackjack strategiaGioco,
        IStrategiaPuntataBlackjack strategiaPuntata,
        IOsservatoreRoundBlackjack? osservatore)
    {
        ArgumentNullException.ThrowIfNull(configurazione);
        ArgumentNullException.ThrowIfNull(strategiaGioco);
        ArgumentNullException.ThrowIfNull(strategiaPuntata);

        var randomSabot = new Random(configurazione.Seed);
        var sabot = new Sabot(configurazione.ConfigurazioneSabot);
        var contatoreHiLo = new ContatoreHiLo();
        sabot.AlRimescolamentoScarti += contatoreHiLo.DimenticaScarti;
        sabot.Mescola(randomSabot);
        contatoreHiLo.Reset();

        int numeroMescolamenti = 1;
        int riserva = PoliticaMescolamentoBlackjack.Riserva(numeroPostazioni: 1);
        var penetrazione = new AccumulatorePenetrazione();
        int roundDallUltimoMescolamento = 0;
        int maniGiocate = 0;
        int vittorie = 0;
        int perdite = 0;
        int push = 0;
        int blackjack = 0;
        int doubleDown = 0;
        int split = 0;
        int surrender = 0;
        decimal totalePuntateIniziali = 0m;
        decimal totalePuntato = 0m;
        decimal restituzioneTotale = 0m;
        var statistiche = new StatisticheOnline();
        var statisticheTrueCountAllaPuntata = new StatisticheOnline();
        int trueCountMinimo = int.MaxValue;
        int trueCountMassimo = int.MinValue;
        int roundConTrueCountPositivo = 0;
        double quantile = DistribuzioneNormaleStandard.Quantile(
            0.5d + (configurazione.LivelloConfidenza / 2d));

        for (int indiceRound = 0; indiceRound < configurazione.NumeroRound; indiceRound++)
        {
            if (PoliticaMescolamentoBlackjack.DeveMescolare(sabot, riserva))
            {
                penetrazione.Registra(sabot);
                sabot.Mescola(randomSabot);
                contatoreHiLo.Reset();
                numeroMescolamenti++;
                roundDallUltimoMescolamento = 0;
            }

            StatoConteggioHiLo statoConteggioAllaPuntata = contatoreHiLo.CreaStato(
                sabot.CarteRimanenti,
                sabot.CarteTotali);
            statisticheTrueCountAllaPuntata.Aggiungi(statoConteggioAllaPuntata.TrueCount);
            trueCountMinimo = Math.Min(trueCountMinimo, statoConteggioAllaPuntata.TrueCountIntero);
            trueCountMassimo = Math.Max(trueCountMassimo, statoConteggioAllaPuntata.TrueCountIntero);
            if (statoConteggioAllaPuntata.TrueCountIntero > 0)
            {
                roundConTrueCountPositivo++;
            }

            decimal profittoCumulativo = checked(restituzioneTotale - totalePuntato);
            var contestoPuntata = new ContestoPuntataBlackjack(
                indiceRound,
                profittoCumulativo,
                totalePuntato,
                roundDallUltimoMescolamento,
                statoConteggioAllaPuntata);
            decimal puntata = strategiaPuntata.DeterminaPuntata(contestoPuntata);
            if (puntata <= 0)
            {
                throw new InvalidOperationException(
                    $"La strategia di puntata {strategiaPuntata.Nome} ha restituito una puntata non positiva.");
            }

            decimal esposizioneMassima = checked(
                puntata * configurazione.RegoleRound.NumeroMassimoManiDopoSplit * 2m);
            var contoRound = new ContoGiocatoreBlackjack(esposizioneMassima);
            var round = new RoundBlackjack(
                sabot,
                contoRound,
                configurazione.RegoleRound,
                contatoreHiLo);
            sabot.IniziaRound();
            contatoreHiLo.IniziaRound();
            round.Avvia(puntata);
            EsecutoreStrategiaBlackjack.GiocaTurniGiocatore(
                round,
                strategiaGioco,
                () => contatoreHiLo.CreaStato(sabot.CarteRimanenti, sabot.CarteTotali));

            RisultatoRoundBlackjack risultato = round.Risultato
                ?? throw new InvalidOperationException("Il round simulato non ha prodotto un risultato.");

            totalePuntateIniziali = checked(totalePuntateIniziali + puntata);
            totalePuntato = checked(totalePuntato + risultato.Puntata);
            restituzioneTotale = checked(restituzioneTotale + risultato.RestituzioneAlGiocatore);
            statistiche.Aggiungi((double)risultato.VariazioneNettaGiocatore);
            roundDallUltimoMescolamento++;

            maniGiocate = checked(maniGiocate + risultato.RisultatiMani.Count);
            doubleDown = checked(doubleDown + round.DecisioniGiocatore.Count(
                decisione => decisione.Azione == AzioneGiocatoreBlackjack.DoubleDown));
            split = checked(split + round.DecisioniGiocatore.Count(
                decisione => decisione.Azione == AzioneGiocatoreBlackjack.Split));
            surrender = checked(surrender + round.DecisioniGiocatore.Count(
                decisione => decisione.Azione == AzioneGiocatoreBlackjack.Surrender));

            foreach (RisultatoManoBlackjack risultatoMano in risultato.RisultatiMani)
            {
                switch (risultatoMano.Esito)
                {
                    case EsitoRoundBlackjack.VittoriaGiocatore:
                        vittorie++;
                        break;
                    case EsitoRoundBlackjack.VittoriaBanco:
                        perdite++;
                        break;
                    case EsitoRoundBlackjack.Push:
                        push++;
                        break;
                    default:
                        throw new InvalidOperationException(
                            $"Esito di mano non supportato: {risultatoMano.Esito}.");
                }

                if (risultatoMano.Causa == CausaEsitoRoundBlackjack.BlackjackGiocatore)
                {
                    blackjack++;
                }
            }

            if (osservatore is not null)
            {
                decimal profittoCumulativoAggiornato = checked(restituzioneTotale - totalePuntato);
                double semiAmpiezzaCorrente = quantile * statistiche.ErroreStandard;
                var intervalloCorrente = new IntervalloConfidenza(
                    configurazione.LivelloConfidenza,
                    statistiche.Media - semiAmpiezzaCorrente,
                    statistiche.Media + semiAmpiezzaCorrente);
                osservatore.Osserva(new CampioneRoundBlackjack(
                    indiceRound + 1,
                    risultato.Puntata,
                    risultato.VariazioneNettaGiocatore,
                    totalePuntato,
                    restituzioneTotale,
                    profittoCumulativoAggiornato,
                    totalePuntato == 0m ? 0d : (double)(restituzioneTotale / totalePuntato),
                    totalePuntato == 0m ? 0d : (double)(-profittoCumulativoAggiornato / totalePuntato),
                    statistiche.Media,
                    statistiche.ErroreStandard,
                    intervalloCorrente,
                    statoConteggioAllaPuntata,
                    sabot.CarteRimanenti));
            }
        }

        double semiAmpiezza = quantile * statistiche.ErroreStandard;
        var intervallo = new IntervalloConfidenza(
            configurazione.LivelloConfidenza,
            statistiche.Media - semiAmpiezza,
            statistiche.Media + semiAmpiezza);

        return new RisultatoSessioneBlackjack(
            strategiaGioco.Nome,
            strategiaPuntata.Nome,
            configurazione.Seed,
            configurazione.ConfigurazioneSabot.NumeroMazzi,
            configurazione.NumeroRound,
            maniGiocate,
            vittorie,
            perdite,
            push,
            blackjack,
            doubleDown,
            split,
            surrender,
            numeroMescolamenti,
            totalePuntato,
            restituzioneTotale,
            statistiche.Media,
            statistiche.VarianzaCampionaria,
            statistiche.DeviazioneStandard,
            statistiche.ErroreStandard,
            intervallo,
            statisticheTrueCountAllaPuntata.Media,
            trueCountMinimo,
            trueCountMassimo,
            roundConTrueCountPositivo,
            penetrazione.Media,
            penetrazione.Anticipati,
            sabot.NumeroRimescolamentiScarti,
            totalePuntateIniziali);
    }
}
