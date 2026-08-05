namespace BlackjackSimulator.Core.Casino;

public sealed record RisultatoPuntataCasinoBlackjack
{
    private RisultatoPuntataCasinoBlackjack(
        CategoriaPuntataCasinoBlackjack categoria,
        string esito,
        decimal puntata,
        decimal restituzioneAlGiocatore)
    {
        Categoria = categoria;
        Esito = esito;
        Puntata = puntata;
        RestituzioneAlGiocatore = restituzioneAlGiocatore;
    }

    public CategoriaPuntataCasinoBlackjack Categoria { get; }

    public string Esito { get; }

    public decimal Puntata { get; }

    public decimal RestituzioneAlGiocatore { get; }

    public decimal VariazioneNettaGiocatore => RestituzioneAlGiocatore - Puntata;

    public decimal VariazioneNettaCasino => -VariazioneNettaGiocatore;

    public bool Vincente => RestituzioneAlGiocatore > 0m;

    public static RisultatoPuntataCasinoBlackjack RisolviPerfectPairs(
        decimal puntata,
        EsitoPerfectPairsBlackjack esito,
        PaytablePerfectPairsBlackjack paytable)
    {
        ArgumentNullException.ThrowIfNull(paytable);
        return Crea(
            CategoriaPuntataCasinoBlackjack.PerfectPairs,
            esito.ToString(),
            puntata,
            paytable.MoltiplicatoreProfitto(esito));
    }

    public static RisultatoPuntataCasinoBlackjack RisolviVentunoPiuTre(
        decimal puntata,
        EsitoVentunoPiuTreBlackjack esito,
        PaytableVentunoPiuTreBlackjack paytable)
    {
        ArgumentNullException.ThrowIfNull(paytable);
        return Crea(
            CategoriaPuntataCasinoBlackjack.VentunoPiuTre,
            esito.ToString(),
            puntata,
            paytable.MoltiplicatoreProfitto(esito));
    }

    public static RisultatoPuntataCasinoBlackjack RisolviAssicurazione(
        decimal puntata,
        bool bancoHaBlackjack,
        decimal moltiplicatoreProfitto)
    {
        if (moltiplicatoreProfitto <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(moltiplicatoreProfitto));
        }

        return Crea(
            CategoriaPuntataCasinoBlackjack.Assicurazione,
            bancoHaBlackjack ? "BlackjackBanco" : "Persa",
            puntata,
            bancoHaBlackjack ? moltiplicatoreProfitto : 0m);
    }

    public static RisultatoPuntataCasinoBlackjack NonPuntata(
        CategoriaPuntataCasinoBlackjack categoria) =>
        new(categoria, "NonPuntata", 0m, 0m);

    private static RisultatoPuntataCasinoBlackjack Crea(
        CategoriaPuntataCasinoBlackjack categoria,
        string esito,
        decimal puntata,
        decimal moltiplicatoreProfitto)
    {
        if (puntata < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(puntata));
        }

        decimal restituzione = puntata == 0m || moltiplicatoreProfitto == 0m
            ? 0m
            : checked(puntata * (1m + moltiplicatoreProfitto));
        return new RisultatoPuntataCasinoBlackjack(categoria, esito, puntata, restituzione);
    }
}
