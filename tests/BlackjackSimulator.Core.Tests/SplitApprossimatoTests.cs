using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Strategies;
using BlackjackSimulator.Probability.Dealer;
using BlackjackSimulator.Probability.Execution;
using BlackjackSimulator.Probability.Player;

namespace BlackjackSimulator.Core.Tests;

public sealed class SplitApprossimatoTests
{
    [Theory]
    [InlineData(CategoriaCartaBlackjack.Otto, CategoriaCartaBlackjack.Sei)]
    [InlineData(CategoriaCartaBlackjack.Nove, CategoriaCartaBlackjack.Sette)]
    [InlineData(CategoriaCartaBlackjack.Otto, CategoriaCartaBlackjack.Dieci)]
    [InlineData(CategoriaCartaBlackjack.Asso, CategoriaCartaBlackjack.Sei)]
    public void DueMani_ELimiteInferioreVicinoAlValoreEsatto(
        CategoriaCartaBlackjack coppia, CategoriaCartaBlackjack banco)
    {
        // Un sabot piccolo e il caso peggiore: le carte delle altre mani contano di piu.
        var richiesta = Richiesta(new ComposizioneSabotBlackjack(1, 1, 1, 1, 1, 1, 2, 3, 3, 4), coppia, banco, 2);

        double esatto = new CalcolatoreValoreAttesoSplitBlackjack().Calcola(richiesta).ValoreAttesoSplit;
        double stima = Stima(richiesta, copie: 1);

        Assert.InRange(stima, esatto - 0.003, esatto + 1e-12);
    }

    [Fact]
    public void ConResplit_CoincideConIlMotoreDiGioco()
    {
        const int Round = 300_000;
        var sorgente = new SorgenteConCoppia(Rango.Otto, Rango.Sei, seed: 42);
        var regole = new RegoleRoundBlackjack(
            RegoleBancoBlackjack.StaSuSoft17(), raddoppioDopoSplitConsentito: true, numeroMassimoManiDopoSplit: 4);
        var strategia = new StrategiaBaseBlackjack();
        double somma = 0d;
        for (int indice = 0; indice < Round; indice++)
        {
            sorgente.Reset();
            var round = new RoundBlackjack(sorgente, new ContoGiocatoreBlackjack(100m), regole);
            round.Avvia(1m);
            EsecutoreStrategiaBlackjack.GiocaTurniGiocatore(round, strategia, () => null!);
            somma += (double)round.Risultato!.VariazioneNettaGiocatore;
        }

        ComposizioneSabotBlackjack residua = ComposizioneSabotBlackjack.DaCarte(sorgente.Residue);
        double quattroMani = Stima(Richiesta(
            residua, CategoriaCartaBlackjack.Otto, CategoriaCartaBlackjack.Sei, 4), copie: 22);
        double dueMani = Stima(Richiesta(
            residua, CategoriaCartaBlackjack.Otto, CategoriaCartaBlackjack.Sei, 2), copie: 22);

        // Errore standard della simulazione: circa 0,004.
        Assert.InRange(quattroMani - (somma / Round), -0.013, 0.013);
        Assert.True(quattroMani > dueMani + 0.02);
    }

    [Fact]
    public void CoppiaPocoConveniente_NonVieneRidivisa()
    {
        ComposizioneSabotBlackjack residua = ComposizioneSabotBlackjack.CreaStandard(6);
        double quattroMani = Stima(Richiesta(
            residua, CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei, 4), copie: 22);
        double dueMani = Stima(Richiesta(
            residua, CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei, 2), copie: 22);

        Assert.Equal(dueMani, quattroMani, 12);
    }

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(100, 1)]
    [InlineData(22, 0)]
    [InlineData(22, 4)]
    public void Richiesta_RifiutaParametriIncoerenti(int copie, int mani) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new CalcolatoreSplitApprossimatoBlackjack().Calcola(
            Richiesta(
                ComposizioneSabotBlackjack.CreaStandard(6),
                CategoriaCartaBlackjack.Otto,
                CategoriaCartaBlackjack.Sei,
                4),
            copie,
            mani,
            VincoliCalcoloProbabilitaBlackjack.NessunLimite));

    private static double Stima(RichiestaValoreAttesoSplitBlackjack richiesta, int copie) =>
        new CalcolatoreSplitApprossimatoBlackjack().Calcola(
            richiesta, copie, maniPresenti: 1, VincoliCalcoloProbabilitaBlackjack.NessunLimite).ValoreAttesoSplit;

    private static RichiestaValoreAttesoSplitBlackjack Richiesta(
        ComposizioneSabotBlackjack composizione,
        CategoriaCartaBlackjack coppia,
        CategoriaCartaBlackjack banco,
        int massimoMani) =>
        new(
            composizione,
            coppia,
            banco,
            RegoleBancoBlackjack.StaSuSoft17(),
            banco == CategoriaCartaBlackjack.Dieci
                ? CondizionamentoPeekBancoBlackjack.BlackjackEscluso
                : CondizionamentoPeekBancoBlackjack.Nessuno,
            doubleAfterSplitConsentito: true,
            massimoMani: massimoMani);

    /// <summary>Sei mazzi con coppia del giocatore e carta del banco fissate.</summary>
    private sealed class SorgenteConCoppia : ISorgenteCarte
    {
        private readonly List<Carta> _carte;
        private readonly Carta[] _iniziali;
        private readonly Random _random;
        private int _distribuite;

        public SorgenteConCoppia(Rango coppia, Rango banco, int seed)
        {
            _random = new Random(seed);
            _carte = [.. new Sabot(ConfigurazioneSabot.BlackjackStandard(6, 0.75)).CopiaOrdineCompleto()];
            _iniziali = new[] { coppia, banco, coppia }.Select(rango =>
            {
                int indice = _carte.FindIndex(carta => carta.Rango == rango);
                Carta trovata = _carte[indice];
                _carte.RemoveAt(indice);
                return trovata;
            }).ToArray();
        }

        public IReadOnlyList<Carta> Residue => _carte;

        public int CarteRimanenti => _carte.Count + _iniziali.Length - _distribuite;

        public void Reset() => _distribuite = 0;

        public Carta Pesca()
        {
            int indice = _distribuite++ - _iniziali.Length;
            if (indice < 0)
            {
                return _iniziali[indice + _iniziali.Length];
            }

            int altro = _random.Next(indice, _carte.Count);
            (_carte[indice], _carte[altro]) = (_carte[altro], _carte[indice]);
            return _carte[indice];
        }
    }
}
