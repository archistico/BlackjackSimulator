namespace BlackjackSimulator.Core.Casino;

public sealed record PaytableVentunoPiuTreBlackjack
{
    public PaytableVentunoPiuTreBlackjack(
        decimal colore,
        decimal scala,
        decimal tris,
        decimal scalaColore,
        decimal trisDelloStessoSeme)
    {
        VerificaMoltiplicatore(colore, nameof(colore));
        VerificaMoltiplicatore(scala, nameof(scala));
        VerificaMoltiplicatore(tris, nameof(tris));
        VerificaMoltiplicatore(scalaColore, nameof(scalaColore));
        VerificaMoltiplicatore(trisDelloStessoSeme, nameof(trisDelloStessoSeme));

        Colore = colore;
        Scala = scala;
        Tris = tris;
        ScalaColore = scalaColore;
        TrisDelloStessoSeme = trisDelloStessoSeme;
    }

    public decimal Colore { get; }

    public decimal Scala { get; }

    public decimal Tris { get; }

    public decimal ScalaColore { get; }

    public decimal TrisDelloStessoSeme { get; }

    public decimal MoltiplicatoreProfitto(EsitoVentunoPiuTreBlackjack esito) => esito switch
    {
        EsitoVentunoPiuTreBlackjack.NessunaCombinazione => 0m,
        EsitoVentunoPiuTreBlackjack.Colore => Colore,
        EsitoVentunoPiuTreBlackjack.Scala => Scala,
        EsitoVentunoPiuTreBlackjack.Tris => Tris,
        EsitoVentunoPiuTreBlackjack.ScalaColore => ScalaColore,
        EsitoVentunoPiuTreBlackjack.TrisDelloStessoSeme => TrisDelloStessoSeme,
        _ => throw new ArgumentOutOfRangeException(nameof(esito), esito, "Esito 21+3 non riconosciuto.")
    };

    public static PaytableVentunoPiuTreBlackjack DidatticaStandard() => new(5m, 10m, 30m, 40m, 100m);

    private static void VerificaMoltiplicatore(decimal valore, string nome)
    {
        if (valore <= 0)
        {
            throw new ArgumentOutOfRangeException(nome, valore, "Il moltiplicatore deve essere positivo.");
        }
    }
}
