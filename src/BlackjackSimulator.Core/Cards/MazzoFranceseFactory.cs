namespace BlackjackSimulator.Core.Cards;

internal static class MazzoFranceseFactory
{
    private static readonly Rango[] RanghiOrdinari =
    [
        Rango.Asso,
        Rango.Due,
        Rango.Tre,
        Rango.Quattro,
        Rango.Cinque,
        Rango.Sei,
        Rango.Sette,
        Rango.Otto,
        Rango.Nove,
        Rango.Dieci,
        Rango.Fante,
        Rango.Donna,
        Rango.Re
    ];

    public static List<Carta> Crea(ConfigurazioneSabot configurazione)
    {
        ArgumentNullException.ThrowIfNull(configurazione);
        configurazione.Valida();

        var carte = new List<Carta>(configurazione.CarteTotali);
        Seme[] semi = Enum.GetValues<Seme>();

        for (int numeroMazzo = 0; numeroMazzo < configurazione.NumeroMazzi; numeroMazzo++)
        {
            foreach (Seme seme in semi)
            {
                foreach (Rango rango in RanghiOrdinari)
                {
                    carte.Add(new Carta(rango, seme));
                }
            }

            for (int numeroJolly = 0; numeroJolly < configurazione.JollyPerMazzo; numeroJolly++)
            {
                carte.Add(Carta.CreaJolly());
            }
        }

        return carte;
    }
}
