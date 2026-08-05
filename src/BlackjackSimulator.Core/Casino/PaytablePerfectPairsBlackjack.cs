namespace BlackjackSimulator.Core.Casino;

public sealed record PaytablePerfectPairsBlackjack
{
    public PaytablePerfectPairsBlackjack(
        decimal coppiaMista,
        decimal coppiaColorata,
        decimal coppiaPerfetta)
    {
        VerificaMoltiplicatore(coppiaMista, nameof(coppiaMista));
        VerificaMoltiplicatore(coppiaColorata, nameof(coppiaColorata));
        VerificaMoltiplicatore(coppiaPerfetta, nameof(coppiaPerfetta));

        CoppiaMista = coppiaMista;
        CoppiaColorata = coppiaColorata;
        CoppiaPerfetta = coppiaPerfetta;
    }

    public decimal CoppiaMista { get; }

    public decimal CoppiaColorata { get; }

    public decimal CoppiaPerfetta { get; }

    public decimal MoltiplicatoreProfitto(EsitoPerfectPairsBlackjack esito) => esito switch
    {
        EsitoPerfectPairsBlackjack.NessunaCoppia => 0m,
        EsitoPerfectPairsBlackjack.CoppiaMista => CoppiaMista,
        EsitoPerfectPairsBlackjack.CoppiaColorata => CoppiaColorata,
        EsitoPerfectPairsBlackjack.CoppiaPerfetta => CoppiaPerfetta,
        _ => throw new ArgumentOutOfRangeException(nameof(esito), esito, "Esito Perfect Pairs non riconosciuto.")
    };

    public static PaytablePerfectPairsBlackjack DidatticaStandard() => new(5m, 10m, 25m);

    private static void VerificaMoltiplicatore(decimal valore, string nome)
    {
        if (valore <= 0)
        {
            throw new ArgumentOutOfRangeException(nome, valore, "Il moltiplicatore deve essere positivo.");
        }
    }
}
