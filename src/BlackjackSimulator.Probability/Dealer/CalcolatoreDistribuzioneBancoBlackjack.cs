namespace BlackjackSimulator.Probability.Dealer;

using BlackjackSimulator.Probability.Execution;

public sealed class CalcolatoreDistribuzioneBancoBlackjack
{
    public const double TolleranzaNormalizzazione = 1e-12;

    private static readonly CategoriaCartaBlackjack[] Categorie =
    [
        CategoriaCartaBlackjack.Asso,
        CategoriaCartaBlackjack.Due,
        CategoriaCartaBlackjack.Tre,
        CategoriaCartaBlackjack.Quattro,
        CategoriaCartaBlackjack.Cinque,
        CategoriaCartaBlackjack.Sei,
        CategoriaCartaBlackjack.Sette,
        CategoriaCartaBlackjack.Otto,
        CategoriaCartaBlackjack.Nove,
        CategoriaCartaBlackjack.Dieci
    ];

    public RisultatoCalcoloDistribuzioneBancoBlackjack Calcola(
        RichiestaDistribuzioneBancoBlackjack richiesta) =>
        Calcola(richiesta, VincoliCalcoloProbabilitaBlackjack.NessunLimite);

    public RisultatoCalcoloDistribuzioneBancoBlackjack Calcola(
        RichiestaDistribuzioneBancoBlackjack richiesta,
        VincoliCalcoloProbabilitaBlackjack vincoli)
    {
        ArgumentNullException.ThrowIfNull(richiesta);
        ArgumentNullException.ThrowIfNull(vincoli);

        var controllo = new ControlloCalcoloProbabilitaBlackjack(vincoli);
        return CalcolaInterno(richiesta, controllo);
    }

    internal RisultatoCalcoloDistribuzioneBancoBlackjack CalcolaInterno(
        RichiestaDistribuzioneBancoBlackjack richiesta,
        ControlloCalcoloProbabilitaBlackjack controllo)
    {
        ArgumentNullException.ThrowIfNull(richiesta);
        ArgumentNullException.ThrowIfNull(controllo);
        controllo.VerificaAnnullamento();

        ConteggiCategorieBlackjack conteggiIniziali = richiesta.ComposizioneResidua.CreaConteggiInterni();
        CategoriaCartaBlackjack? categoriaEsclusa = DeterminaCategoriaEsclusa(richiesta);
        int carteAmmesseComeCartaCoperta = conteggiIniziali.Totale -
            (categoriaEsclusa.HasValue ? conteggiIniziali.Leggi(categoriaEsclusa.Value) : 0);

        if (carteAmmesseComeCartaCoperta <= 0)
        {
            throw new InvalidOperationException(
                "Il condizionamento richiesto ha probabilita zero con la composizione residua fornita.");
        }

        var cache = new Dictionary<StatoRicorsioneBancoBlackjack, VettoreProbabilitaBancoBlackjack>();
        long cacheHit = 0;
        int ramiCartaCoperta = 0;
        VettoreProbabilitaBancoBlackjack totale = VettoreProbabilitaBancoBlackjack.Zero;

        foreach (CategoriaCartaBlackjack cartaCoperta in Categorie)
        {
            int copie = conteggiIniziali.Leggi(cartaCoperta);
            if (copie == 0 || cartaCoperta == categoriaEsclusa)
            {
                continue;
            }

            ramiCartaCoperta++;
            double probabilitaCartaCoperta = copie / (double)carteAmmesseComeCartaCoperta;
            ConteggiCategorieBlackjack dopoCartaCoperta = conteggiIniziali.Rimuovi(cartaCoperta);

            if (FormaBlackjackNaturale(richiesta.CartaScopertaBanco, cartaCoperta))
            {
                totale = totale.AggiungiPesato(
                    VettoreProbabilitaBancoBlackjack.Esito(EsitoFinaleBancoBlackjack.BlackjackNaturale),
                    probabilitaCartaCoperta);
                continue;
            }

            int totaleMinimo = (int)richiesta.CartaScopertaBanco + (int)cartaCoperta;
            bool contieneAsso =
                richiesta.CartaScopertaBanco == CategoriaCartaBlackjack.Asso ||
                cartaCoperta == CategoriaCartaBlackjack.Asso;

            var stato = new StatoRicorsioneBancoBlackjack(
                dopoCartaCoperta,
                totaleMinimo,
                contieneAsso);

            VettoreProbabilitaBancoBlackjack distribuzioneRamo = CalcolaStato(
                stato,
                richiesta.RegoleBanco.PescaSuSoft17,
                cache,
                controllo,
                ref cacheHit);

            totale = totale.AggiungiPesato(distribuzioneRamo, probabilitaCartaCoperta);
        }

        var distribuzione = new DistribuzioneEsitiBancoBlackjack(totale);
        if (Math.Abs(distribuzione.Totale - 1.0) > TolleranzaNormalizzazione)
        {
            throw new InvalidOperationException(
                $"La distribuzione calcolata non e normalizzata: totale={distribuzione.Totale:R}.");
        }

        return new RisultatoCalcoloDistribuzioneBancoBlackjack(
            distribuzione,
            cache.Count,
            cacheHit,
            ramiCartaCoperta);
    }

    private static VettoreProbabilitaBancoBlackjack CalcolaStato(
        StatoRicorsioneBancoBlackjack stato,
        bool pescaSuSoft17,
        Dictionary<StatoRicorsioneBancoBlackjack, VettoreProbabilitaBancoBlackjack> cache,
        ControlloCalcoloProbabilitaBlackjack controllo,
        ref long cacheHit)
    {
        controllo.VerificaAnnullamento();

        if (cache.TryGetValue(stato, out VettoreProbabilitaBancoBlackjack memorizzato))
        {
            cacheHit++;
            return memorizzato;
        }

        int totaleMigliore = CalcolaTotaleMigliore(stato.TotaleMinimo, stato.ContieneAsso);
        bool isSoft = stato.ContieneAsso && stato.TotaleMinimo <= 11;

        VettoreProbabilitaBancoBlackjack risultato;

        if (totaleMigliore > 21)
        {
            risultato = VettoreProbabilitaBancoBlackjack.Esito(EsitoFinaleBancoBlackjack.Sballamento);
        }
        else if (totaleMigliore >= 17 && !(totaleMigliore == 17 && isSoft && pescaSuSoft17))
        {
            risultato = VettoreProbabilitaBancoBlackjack.Esito(TotaleFinaleToEsito(totaleMigliore));
        }
        else if (stato.ConteggiResidui.Totale == 0)
        {
            risultato = VettoreProbabilitaBancoBlackjack.Esito(EsitoFinaleBancoBlackjack.SabotEsaurito);
        }
        else
        {
            risultato = VettoreProbabilitaBancoBlackjack.Zero;
            int totaleCarte = stato.ConteggiResidui.Totale;

            foreach (CategoriaCartaBlackjack cartaPescata in Categorie)
            {
                int copie = stato.ConteggiResidui.Leggi(cartaPescata);
                if (copie == 0)
                {
                    continue;
                }

                double probabilita = copie / (double)totaleCarte;
                var statoSuccessivo = new StatoRicorsioneBancoBlackjack(
                    stato.ConteggiResidui.Rimuovi(cartaPescata),
                    checked(stato.TotaleMinimo + (int)cartaPescata),
                    stato.ContieneAsso || cartaPescata == CategoriaCartaBlackjack.Asso);

                VettoreProbabilitaBancoBlackjack distribuzioneSuccessiva = CalcolaStato(
                    statoSuccessivo,
                    pescaSuSoft17,
                    cache,
                    controllo,
                    ref cacheHit);

                risultato = risultato.AggiungiPesato(distribuzioneSuccessiva, probabilita);
            }
        }

        controllo.RegistraNuovoStato();
        cache.Add(stato, risultato);
        return risultato;
    }

    private static CategoriaCartaBlackjack? DeterminaCategoriaEsclusa(
        RichiestaDistribuzioneBancoBlackjack richiesta)
    {
        if (richiesta.CondizionamentoPeek == CondizionamentoPeekBancoBlackjack.Nessuno)
        {
            return null;
        }

        return richiesta.CartaScopertaBanco switch
        {
            CategoriaCartaBlackjack.Asso => CategoriaCartaBlackjack.Dieci,
            CategoriaCartaBlackjack.Dieci => CategoriaCartaBlackjack.Asso,
            _ => throw new InvalidOperationException("Condizionamento peek non coerente con la carta scoperta.")
        };
    }

    private static bool FormaBlackjackNaturale(
        CategoriaCartaBlackjack cartaScoperta,
        CategoriaCartaBlackjack cartaCoperta) =>
        (cartaScoperta == CategoriaCartaBlackjack.Asso && cartaCoperta == CategoriaCartaBlackjack.Dieci) ||
        (cartaScoperta == CategoriaCartaBlackjack.Dieci && cartaCoperta == CategoriaCartaBlackjack.Asso);

    private static int CalcolaTotaleMigliore(int totaleMinimo, bool contieneAsso) =>
        contieneAsso && totaleMinimo + 10 <= 21
            ? totaleMinimo + 10
            : totaleMinimo;

    private static EsitoFinaleBancoBlackjack TotaleFinaleToEsito(int totale) => totale switch
    {
        17 => EsitoFinaleBancoBlackjack.Diciassette,
        18 => EsitoFinaleBancoBlackjack.Diciotto,
        19 => EsitoFinaleBancoBlackjack.Diciannove,
        20 => EsitoFinaleBancoBlackjack.Venti,
        21 => EsitoFinaleBancoBlackjack.VentunoNonNaturale,
        _ => throw new ArgumentOutOfRangeException(nameof(totale), totale, "Totale finale del banco non valido.")
    };
}
