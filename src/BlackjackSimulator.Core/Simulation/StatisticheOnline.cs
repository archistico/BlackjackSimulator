namespace BlackjackSimulator.Core.Simulation;

internal sealed class StatisticheOnline
{
    private double _sommaQuadratiScarti;

    public int NumeroOsservazioni { get; private set; }

    public double Media { get; private set; }

    public double VarianzaCampionaria => NumeroOsservazioni > 1
        ? _sommaQuadratiScarti / (NumeroOsservazioni - 1)
        : 0d;

    public double DeviazioneStandard => Math.Sqrt(VarianzaCampionaria);

    public double ErroreStandard => NumeroOsservazioni > 0
        ? DeviazioneStandard / Math.Sqrt(NumeroOsservazioni)
        : 0d;

    public void Aggiungi(double valore)
    {
        if (!double.IsFinite(valore))
        {
            throw new ArgumentOutOfRangeException(nameof(valore));
        }

        NumeroOsservazioni++;
        double scarto = valore - Media;
        Media += scarto / NumeroOsservazioni;
        double nuovoScarto = valore - Media;
        _sommaQuadratiScarti += scarto * nuovoScarto;
    }
}
