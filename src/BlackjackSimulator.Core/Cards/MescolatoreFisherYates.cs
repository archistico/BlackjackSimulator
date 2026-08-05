namespace BlackjackSimulator.Core.Cards;

public sealed class MescolatoreFisherYates
{
    public void Mescola<T>(IList<T> elementi, Random random)
    {
        ArgumentNullException.ThrowIfNull(elementi);
        ArgumentNullException.ThrowIfNull(random);

        for (int indice = elementi.Count - 1; indice > 0; indice--)
        {
            int altroIndice = random.Next(indice + 1);
            (elementi[indice], elementi[altroIndice]) = (elementi[altroIndice], elementi[indice]);
        }
    }
}
