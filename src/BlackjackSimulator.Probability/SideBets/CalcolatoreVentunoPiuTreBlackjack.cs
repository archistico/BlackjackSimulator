using System.Numerics;
using BlackjackSimulator.Core.Casino;

namespace BlackjackSimulator.Probability.SideBets;

public static class CalcolatoreVentunoPiuTreBlackjack
{
    public static RisultatoAnalisiVentunoPiuTreBlackjack Calcola(
        int numeroMazzi,
        PaytableVentunoPiuTreBlackjack? paytable = null) =>
        Calcola(
            ComposizioneVentunoPiuTreBlackjack.DaNumeroMazzi(numeroMazzi),
            paytable ?? PaytableVentunoPiuTreBlackjack.DidatticaStandard());

    public static RisultatoAnalisiVentunoPiuTreBlackjack Calcola(
        ComposizioneVentunoPiuTreBlackjack composizione,
        PaytableVentunoPiuTreBlackjack paytable)
    {
        ArgumentNullException.ThrowIfNull(composizione);
        ArgumentNullException.ThrowIfNull(paytable);

        if (composizione.CarteTotali < 3)
        {
            throw new ArgumentException(
                "Sono necessarie almeno tre carte ordinarie per analizzare 21+3.",
                nameof(composizione));
        }

        int[] conteggiCarte = composizione.CreaVettoreConteggi();
        var conteggiEsiti = Enum.GetValues<EsitoVentunoPiuTreBlackjack>()
            .ToDictionary(esito => esito, _ => BigInteger.Zero);

        for (int primo = 0; primo < ComposizioneVentunoPiuTreBlackjack.NumeroIdentitaCarte; primo++)
        {
            int quantitaPrimo = conteggiCarte[primo];
            if (quantitaPrimo == 0)
            {
                continue;
            }

            for (int secondo = primo; secondo < ComposizioneVentunoPiuTreBlackjack.NumeroIdentitaCarte; secondo++)
            {
                int quantitaSecondo = conteggiCarte[secondo];
                if (quantitaSecondo == 0)
                {
                    continue;
                }

                for (int terzo = secondo; terzo < ComposizioneVentunoPiuTreBlackjack.NumeroIdentitaCarte; terzo++)
                {
                    int quantitaTerzo = conteggiCarte[terzo];
                    if (quantitaTerzo == 0)
                    {
                        continue;
                    }

                    BigInteger combinazioni = CalcolaMolteplicita(
                        primo,
                        secondo,
                        terzo,
                        quantitaPrimo,
                        quantitaSecondo,
                        quantitaTerzo);
                    if (combinazioni.IsZero)
                    {
                        continue;
                    }

                    EsitoVentunoPiuTreBlackjack esito =
                        ValutatorePuntateAggiuntiveBlackjack.ValutaVentunoPiuTre(
                            ComposizioneVentunoPiuTreBlackjack.CartaDaIndice(primo),
                            ComposizioneVentunoPiuTreBlackjack.CartaDaIndice(secondo),
                            ComposizioneVentunoPiuTreBlackjack.CartaDaIndice(terzo));
                    conteggiEsiti[esito] += combinazioni;
                }
            }
        }

        BigInteger combinazioniTotali = ScegliTre(composizione.CarteTotali);
        BigInteger sommaClassificata = conteggiEsiti.Values.Aggregate(BigInteger.Zero, (somma, valore) => somma + valore);
        if (sommaClassificata != combinazioniTotali)
        {
            throw new InvalidOperationException(
                $"La classificazione combinatoria 21+3 e incoerente: {sommaClassificata} su {combinazioniTotali}.");
        }

        var esiti = new List<ProbabilitaEsitoVentunoPiuTreBlackjack>(conteggiEsiti.Count);
        double valoreAtteso = 0d;
        double secondoMomento = 0d;

        foreach (EsitoVentunoPiuTreBlackjack esito in Enum.GetValues<EsitoVentunoPiuTreBlackjack>())
        {
            BigInteger combinazioni = conteggiEsiti[esito];
            double probabilita = (double)combinazioni / (double)combinazioniTotali;
            double profitto = ProfittoNettoPerUnita(esito, paytable);
            valoreAtteso += probabilita * profitto;
            secondoMomento += probabilita * profitto * profitto;
            esiti.Add(new ProbabilitaEsitoVentunoPiuTreBlackjack(
                esito,
                combinazioni,
                probabilita,
                profitto));
        }

        double varianza = Math.Max(0d, secondoMomento - valoreAtteso * valoreAtteso);
        return new RisultatoAnalisiVentunoPiuTreBlackjack(
            composizione,
            paytable,
            combinazioniTotali,
            esiti,
            valoreAtteso,
            secondoMomento,
            varianza);
    }

    internal static double ProfittoNettoPerUnita(
        EsitoVentunoPiuTreBlackjack esito,
        PaytableVentunoPiuTreBlackjack paytable) => esito switch
        {
            EsitoVentunoPiuTreBlackjack.NessunaCombinazione => -1d,
            _ => (double)paytable.MoltiplicatoreProfitto(esito)
        };

    private static BigInteger CalcolaMolteplicita(
        int primo,
        int secondo,
        int terzo,
        int quantitaPrimo,
        int quantitaSecondo,
        int quantitaTerzo)
    {
        if (primo == terzo)
        {
            return ScegliTre(quantitaPrimo);
        }

        if (primo == secondo)
        {
            return ScegliDue(quantitaPrimo) * quantitaTerzo;
        }

        if (secondo == terzo)
        {
            return new BigInteger(quantitaPrimo) * ScegliDue(quantitaSecondo);
        }

        return new BigInteger(quantitaPrimo) * quantitaSecondo * quantitaTerzo;
    }

    private static BigInteger ScegliDue(int numeroElementi) => numeroElementi < 2
        ? BigInteger.Zero
        : new BigInteger(numeroElementi) * (numeroElementi - 1) / 2;

    private static BigInteger ScegliTre(int numeroElementi) => numeroElementi < 3
        ? BigInteger.Zero
        : new BigInteger(numeroElementi) * (numeroElementi - 1) * (numeroElementi - 2) / 6;
}
