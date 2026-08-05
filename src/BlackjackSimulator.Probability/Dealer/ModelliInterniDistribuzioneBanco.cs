namespace BlackjackSimulator.Probability.Dealer;

internal readonly record struct ConteggiCategorieBlackjack(
    int Assi,
    int Due,
    int Tre,
    int Quattro,
    int Cinque,
    int Sei,
    int Sette,
    int Otto,
    int Nove,
    int Dieci)
{
    public int Totale => Assi + Due + Tre + Quattro + Cinque + Sei + Sette + Otto + Nove + Dieci;

    public int Leggi(CategoriaCartaBlackjack categoria) => categoria switch
    {
        CategoriaCartaBlackjack.Asso => Assi,
        CategoriaCartaBlackjack.Due => Due,
        CategoriaCartaBlackjack.Tre => Tre,
        CategoriaCartaBlackjack.Quattro => Quattro,
        CategoriaCartaBlackjack.Cinque => Cinque,
        CategoriaCartaBlackjack.Sei => Sei,
        CategoriaCartaBlackjack.Sette => Sette,
        CategoriaCartaBlackjack.Otto => Otto,
        CategoriaCartaBlackjack.Nove => Nove,
        CategoriaCartaBlackjack.Dieci => Dieci,
        _ => throw new ArgumentOutOfRangeException(nameof(categoria), categoria, "Categoria non riconosciuta.")
    };

    public ConteggiCategorieBlackjack Rimuovi(CategoriaCartaBlackjack categoria) => categoria switch
    {
        CategoriaCartaBlackjack.Asso when Assi > 0 => this with { Assi = Assi - 1 },
        CategoriaCartaBlackjack.Due when Due > 0 => this with { Due = Due - 1 },
        CategoriaCartaBlackjack.Tre when Tre > 0 => this with { Tre = Tre - 1 },
        CategoriaCartaBlackjack.Quattro when Quattro > 0 => this with { Quattro = Quattro - 1 },
        CategoriaCartaBlackjack.Cinque when Cinque > 0 => this with { Cinque = Cinque - 1 },
        CategoriaCartaBlackjack.Sei when Sei > 0 => this with { Sei = Sei - 1 },
        CategoriaCartaBlackjack.Sette when Sette > 0 => this with { Sette = Sette - 1 },
        CategoriaCartaBlackjack.Otto when Otto > 0 => this with { Otto = Otto - 1 },
        CategoriaCartaBlackjack.Nove when Nove > 0 => this with { Nove = Nove - 1 },
        CategoriaCartaBlackjack.Dieci when Dieci > 0 => this with { Dieci = Dieci - 1 },
        _ => throw new InvalidOperationException($"Nessuna carta disponibile per la categoria {categoria}.")
    };
}

internal readonly record struct StatoRicorsioneBancoBlackjack(
    ConteggiCategorieBlackjack ConteggiResidui,
    int TotaleMinimo,
    bool ContieneAsso);

internal readonly record struct VettoreProbabilitaBancoBlackjack(
    double BlackjackNaturale,
    double Diciassette,
    double Diciotto,
    double Diciannove,
    double Venti,
    double VentunoNonNaturale,
    double Sballamento,
    double SabotEsaurito)
{
    public static VettoreProbabilitaBancoBlackjack Zero => default;

    public static VettoreProbabilitaBancoBlackjack Esito(EsitoFinaleBancoBlackjack esito) => esito switch
    {
        EsitoFinaleBancoBlackjack.BlackjackNaturale => new(1, 0, 0, 0, 0, 0, 0, 0),
        EsitoFinaleBancoBlackjack.Diciassette => new(0, 1, 0, 0, 0, 0, 0, 0),
        EsitoFinaleBancoBlackjack.Diciotto => new(0, 0, 1, 0, 0, 0, 0, 0),
        EsitoFinaleBancoBlackjack.Diciannove => new(0, 0, 0, 1, 0, 0, 0, 0),
        EsitoFinaleBancoBlackjack.Venti => new(0, 0, 0, 0, 1, 0, 0, 0),
        EsitoFinaleBancoBlackjack.VentunoNonNaturale => new(0, 0, 0, 0, 0, 1, 0, 0),
        EsitoFinaleBancoBlackjack.Sballamento => new(0, 0, 0, 0, 0, 0, 1, 0),
        EsitoFinaleBancoBlackjack.SabotEsaurito => new(0, 0, 0, 0, 0, 0, 0, 1),
        _ => throw new ArgumentOutOfRangeException(nameof(esito), esito, "Esito non riconosciuto.")
    };

    public VettoreProbabilitaBancoBlackjack AggiungiPesato(
        VettoreProbabilitaBancoBlackjack altro,
        double peso) => new(
            BlackjackNaturale + (altro.BlackjackNaturale * peso),
            Diciassette + (altro.Diciassette * peso),
            Diciotto + (altro.Diciotto * peso),
            Diciannove + (altro.Diciannove * peso),
            Venti + (altro.Venti * peso),
            VentunoNonNaturale + (altro.VentunoNonNaturale * peso),
            Sballamento + (altro.Sballamento * peso),
            SabotEsaurito + (altro.SabotEsaurito * peso));
}
