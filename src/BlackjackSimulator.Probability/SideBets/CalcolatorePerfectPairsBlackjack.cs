using System.Numerics;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Casino;

namespace BlackjackSimulator.Probability.SideBets;

public static class CalcolatorePerfectPairsBlackjack
{
    public static RisultatoAnalisiPerfectPairsBlackjack Calcola(
        int numeroMazzi,
        PaytablePerfectPairsBlackjack? paytable = null) =>
        Calcola(
            ComposizionePerfectPairsBlackjack.DaNumeroMazzi(numeroMazzi),
            paytable ?? PaytablePerfectPairsBlackjack.DidatticaStandard());

    public static RisultatoAnalisiPerfectPairsBlackjack Calcola(
        ComposizionePerfectPairsBlackjack composizione,
        PaytablePerfectPairsBlackjack paytable)
    {
        ArgumentNullException.ThrowIfNull(composizione);
        ArgumentNullException.ThrowIfNull(paytable);

        if (composizione.CarteTotali < 2)
        {
            throw new ArgumentException(
                "Sono necessarie almeno due carte ordinarie per analizzare Perfect Pairs.",
                nameof(composizione));
        }

        BigInteger coppiePerfette = BigInteger.Zero;
        BigInteger coppieColorate = BigInteger.Zero;
        BigInteger coppieMiste = BigInteger.Zero;

        foreach (Rango rango in Enum.GetValues<Rango>().Where(valore => valore != Rango.Jolly))
        {
            int cuori = composizione.Conteggio(rango, Seme.Cuori);
            int quadri = composizione.Conteggio(rango, Seme.Quadri);
            int fiori = composizione.Conteggio(rango, Seme.Fiori);
            int picche = composizione.Conteggio(rango, Seme.Picche);

            coppiePerfette += ScegliDue(cuori) + ScegliDue(quadri) + ScegliDue(fiori) + ScegliDue(picche);
            coppieColorate += new BigInteger(cuori) * quadri + new BigInteger(fiori) * picche;
            coppieMiste += new BigInteger(cuori + quadri) * (fiori + picche);
        }

        BigInteger combinazioniTotali = ScegliDue(composizione.CarteTotali);
        BigInteger nessunaCoppia = combinazioniTotali - coppiePerfette - coppieColorate - coppieMiste;
        if (nessunaCoppia < 0)
        {
            throw new InvalidOperationException("La classificazione combinatoria Perfect Pairs e incoerente.");
        }

        var conteggi = new Dictionary<EsitoPerfectPairsBlackjack, BigInteger>
        {
            [EsitoPerfectPairsBlackjack.NessunaCoppia] = nessunaCoppia,
            [EsitoPerfectPairsBlackjack.CoppiaMista] = coppieMiste,
            [EsitoPerfectPairsBlackjack.CoppiaColorata] = coppieColorate,
            [EsitoPerfectPairsBlackjack.CoppiaPerfetta] = coppiePerfette
        };

        var esiti = new List<ProbabilitaEsitoPerfectPairsBlackjack>(conteggi.Count);
        double valoreAtteso = 0d;
        double secondoMomento = 0d;

        foreach (EsitoPerfectPairsBlackjack esito in Enum.GetValues<EsitoPerfectPairsBlackjack>())
        {
            BigInteger combinazioni = conteggi[esito];
            double probabilita = (double)combinazioni / (double)combinazioniTotali;
            double profitto = ProfittoNettoPerUnita(esito, paytable);
            valoreAtteso += probabilita * profitto;
            secondoMomento += probabilita * profitto * profitto;
            esiti.Add(new ProbabilitaEsitoPerfectPairsBlackjack(
                esito,
                combinazioni,
                probabilita,
                profitto));
        }

        double varianza = Math.Max(0d, secondoMomento - valoreAtteso * valoreAtteso);
        return new RisultatoAnalisiPerfectPairsBlackjack(
            composizione,
            paytable,
            combinazioniTotali,
            esiti,
            valoreAtteso,
            secondoMomento,
            varianza);
    }

    internal static double ProfittoNettoPerUnita(
        EsitoPerfectPairsBlackjack esito,
        PaytablePerfectPairsBlackjack paytable) => esito switch
        {
            EsitoPerfectPairsBlackjack.NessunaCoppia => -1d,
            _ => (double)paytable.MoltiplicatoreProfitto(esito)
        };

    private static BigInteger ScegliDue(int numeroElementi) => numeroElementi < 2
        ? BigInteger.Zero
        : new BigInteger(numeroElementi) * (numeroElementi - 1) / 2;
}
