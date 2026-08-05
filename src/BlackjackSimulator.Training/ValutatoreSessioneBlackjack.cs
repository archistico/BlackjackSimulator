using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Play;

namespace BlackjackSimulator.Training;

public sealed class ValutatoreSessioneBlackjack
{
    private const decimal PuntiDecisioneCorrettaAutonoma = 1m;
    private const decimal PuntiDecisioneCorrettaAssistita = 0.6m;
    private const double TolleranzaNumericaZero = 1e-12;

    public const double TolleranzaEvQuasiEquivalentePredefinita = 0.005d;

    public ValutazioneSessioneBlackjack Valuta(
        TrascrizioneSessioneBlackjack trascrizione,
        int massimoSituazioniAllenamento = 10,
        double tolleranzaEvQuasiEquivalente = TolleranzaEvQuasiEquivalentePredefinita)
    {
        ArgumentNullException.ThrowIfNull(trascrizione);
        if (massimoSituazioniAllenamento is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(massimoSituazioniAllenamento));
        }

        if (!double.IsFinite(tolleranzaEvQuasiEquivalente) || tolleranzaEvQuasiEquivalente is < 0d or > 1d)
        {
            throw new ArgumentOutOfRangeException(nameof(tolleranzaEvQuasiEquivalente));
        }

        var decisioni = new List<ValutazioneDecisioneBlackjack>();
        foreach (TrascrizioneRoundBlackjack round in trascrizione.Round)
        {
            if (round.DecisioneAssicurazione is not null)
            {
                decisioni.Add(ValutaAssicurazione(
                    round,
                    round.DecisioneAssicurazione,
                    tolleranzaEvQuasiEquivalente));
            }

            decisioni.AddRange(round.Decisioni.Select(decisione => ValutaAzione(
                round,
                decisione,
                tolleranzaEvQuasiEquivalente)));
        }

        int totali = decisioni.Count;
        int corrette = decisioni.Count(decisione => decisione.SceltaConforme);
        int assistite = decisioni.Count(decisione => decisione.SuggerimentoMostratoPrimaDellaScelta);
        int autonome = totali - assistite;
        int corretteAutonome = decisioni.Count(decisione =>
            decisione.SceltaConforme && !decisione.SuggerimentoMostratoPrimaDellaScelta);
        int conformiBase = decisioni.Count(decisione => decisione.SceltaConformeStrategiaBase);
        decimal punti = decisioni.Sum(decisione => decisione.PuntiAutonomia);
        double indiceAutonomia = totali == 0 ? 0d : (double)(punti / totali * 100m);
        double aderenza = totali == 0 ? 0d : corrette * 100d / totali;
        double aderenzaBase = totali == 0 ? 0d : conformiBase * 100d / totali;
        double? aderenzaAutonoma = autonome == 0 ? null : corretteAutonome * 100d / autonome;
        double percentualeAssistite = totali == 0 ? 0d : assistite * 100d / totali;

        IReadOnlyList<RiepilogoGruppoValutazioneBlackjack> perCategoria = CreaRiepilogo(
            decisioni,
            decisione => DescriviCategoria(decisione.Categoria));
        IReadOnlyList<RiepilogoGruppoValutazioneBlackjack> perAzione = CreaRiepilogo(
            decisioni,
            DescriviRiferimento);
        IReadOnlyList<RiepilogoGruppoValutazioneBlackjack> perAzioneScelta = CreaRiepilogo(
            decisioni,
            DescriviScelta);
        IReadOnlyList<RiepilogoGruppoValutazioneBlackjack> perCartaBanco = CreaRiepilogo(
            decisioni.Where(decisione => decisione.CartaScopertaBanco is not null),
            decisione => DescriviCartaBanco(decisione.CartaScopertaBanco!));
        IReadOnlyList<ErroreRicorrenteBlackjack> errori = CreaErroriRicorrenti(decisioni);
        IReadOnlyList<SituazioneAllenamentoBlackjack> esercizi = CreaSituazioniAllenamento(
            decisioni,
            massimoSituazioniAllenamento);
        RiepilogoValoreAttesoValutazioneBlackjack riepilogoEv = CreaRiepilogoValoreAtteso(
            decisioni,
            tolleranzaEvQuasiEquivalente);

        return new ValutazioneSessioneBlackjack(
            ValutazioneSessioneBlackjack.VersioneSchemaCorrente,
            trascrizione.NomeGiocatore,
            trascrizione.Seed,
            trascrizione.Round.Count,
            totali,
            corrette,
            totali - corrette,
            autonome,
            assistite,
            corretteAutonome,
            conformiBase,
            aderenza,
            aderenzaBase,
            aderenzaAutonoma,
            percentualeAssistite,
            indiceAutonomia,
            Classifica(indiceAutonomia, totali),
            trascrizione.SaldoIniziale,
            trascrizione.SaldoFinale,
            trascrizione.VariazioneNetta,
            "Il risultato economico descrive la fortuna e la varianza della sessione, non determina il voto didattico.",
            "Il costo EV e la somma dei regret locali sulle decisioni osservate rispetto alla migliore azione calcolabile, non la perdita reale ne una ricostruzione ex ante dell'intera sessione. Sono sommate soltanto decisioni con EV esatto disponibile.",
            Array.AsReadOnly(decisioni.ToArray()),
            perCategoria,
            perAzione,
            perAzioneScelta,
            perCartaBanco,
            errori,
            CreaRiepilogoConteggio(decisioni),
            CreaRiepilogoPuntate(trascrizione),
            esercizi,
            riepilogoEv);
    }

    private static ValutazioneDecisioneBlackjack ValutaAzione(
        TrascrizioneRoundBlackjack round,
        TrascrizioneDecisioneBlackjack decisione,
        double tolleranzaEv)
    {
        CategoriaDecisioneBlackjack categoria = ClassificaMano(decisione);
        bool conforme = decisione.AzioneScelta == decisione.AzioneConsigliata;
        SupportoEvDecisioneBlackjack? supporto = decisione.SupportoEv;
        double? perditaUnitaria = null;
        decimal? perditaStimata = null;
        double? valoreScelta = null;
        double? valoreMigliore = null;

        if (supporto is { EvDisponibile: true } &&
            decisione.PerditaEvScelta is double perdita &&
            double.IsFinite(perdita) &&
            perdita >= 0d &&
            supporto.ValoriAttesi.TryGetValue(decisione.AzioneScelta, out double evScelta) &&
            supporto.ValoreAttesoMigliore is double evMigliore &&
            double.IsFinite(evScelta) &&
            double.IsFinite(evMigliore))
        {
            perditaUnitaria = Math.Max(0d, perdita);
            perditaStimata = MoltiplicaEv(perditaUnitaria.Value, decisione.PuntataMano);
            valoreScelta = evScelta;
            valoreMigliore = evMigliore;
        }

        return new ValutazioneDecisioneBlackjack(
            round.NumeroRound,
            decisione.NumeroDecisione,
            decisione.IndiceMano,
            TipoDecisioneValutataBlackjack.Azione,
            categoria,
            CreaDescrizioneSituazione(decisione, categoria),
            decisione.CarteGiocatore,
            decisione.CartaScopertaBanco,
            decisione.AzioniConsentite,
            decisione.AzioneScelta,
            decisione.AzioneStrategiaBase,
            decisione.AzioneConsigliata,
            null,
            null,
            conforme,
            decisione.AzioneScelta == decisione.AzioneStrategiaBase,
            decisione.SuggerimentoMostratoPrimaDellaScelta,
            decisione.SuggerimentoRichiesto,
            decisione.DeviazioneHiLoApplicata,
            CalcolaPunti(conforme, decisione.SuggerimentoMostratoPrimaDellaScelta),
            decisione.Motivazione,
            decisione.RunningCount,
            decisione.TrueCount,
            decisione.TrueCountIntero,
            supporto?.Origine,
            ClassificaCostoEv(perditaUnitaria, tolleranzaEv),
            valoreScelta,
            valoreMigliore,
            perditaUnitaria,
            perditaStimata);
    }

    private static ValutazioneDecisioneBlackjack ValutaAssicurazione(
        TrascrizioneRoundBlackjack round,
        TrascrizioneDecisioneAssicurazioneBlackjack decisione,
        double tolleranzaEv)
    {
        bool assicurazioneScelta = decisione.ImportoScelto > 0m;
        Carta? cartaBanco = round.CarteBancoFinali.Count == 0 ? null : round.CarteBancoFinali[0];
        SupportoEvAssicurazioneBlackjack? supporto = decisione.SupportoEv;
        double? perditaUnitaria = null;
        decimal? perditaStimata = null;
        double? valoreScelta = null;
        double? valoreMigliore = null;

        if (supporto is
            {
                EvDisponibile: true,
                EvPerUnitaAssicurata: double evPerUnita
            } &&
            double.IsFinite(evPerUnita) &&
            round.PuntataIniziale > 0m)
        {
            decimal importoScelto = Math.Clamp(decisione.ImportoScelto, 0m, decisione.PuntataMassima);
            decimal importoOttimale = evPerUnita > 0d ? decisione.PuntataMassima : 0m;
            decimal differenzaImporto = Math.Abs(importoOttimale - importoScelto);
            perditaStimata = MoltiplicaEv(Math.Abs(evPerUnita), differenzaImporto);
            if (perditaStimata.HasValue)
            {
                perditaUnitaria = (double)(perditaStimata.Value / round.PuntataIniziale);
                valoreScelta = (double)(importoScelto / round.PuntataIniziale) * evPerUnita;
                valoreMigliore = (double)(importoOttimale / round.PuntataIniziale) * evPerUnita;
            }
        }

        return new ValutazioneDecisioneBlackjack(
            round.NumeroRound,
            0,
            0,
            TipoDecisioneValutataBlackjack.Assicurazione,
            CategoriaDecisioneBlackjack.Assicurazione,
            "Assicurazione contro Asso del banco",
            Array.Empty<Carta>(),
            cartaBanco,
            Array.Empty<AzioneGiocatoreBlackjack>(),
            null,
            null,
            null,
            assicurazioneScelta,
            decisione.AssicurazioneConsigliata,
            decisione.SceltaConformeAlConsiglio,
            !assicurazioneScelta,
            decisione.SuggerimentoMostratoPrimaDellaScelta,
            decisione.SuggerimentoRichiesto,
            decisione.AssicurazioneConsigliata && decisione.TrueCountIntero.HasValue,
            CalcolaPunti(decisione.SceltaConformeAlConsiglio, decisione.SuggerimentoMostratoPrimaDellaScelta),
            decisione.Motivazione,
            decisione.RunningCount,
            decisione.TrueCount,
            decisione.TrueCountIntero,
            supporto?.Origine,
            ClassificaCostoEv(perditaUnitaria, tolleranzaEv),
            valoreScelta,
            valoreMigliore,
            perditaUnitaria,
            perditaStimata);
    }

    private static decimal? MoltiplicaEv(double perditaPerUnita, decimal importo)
    {
        if (!double.IsFinite(perditaPerUnita) || perditaPerUnita < 0d || importo < 0m)
        {
            return null;
        }

        try
        {
            return checked((decimal)perditaPerUnita * importo);
        }
        catch (OverflowException)
        {
            return null;
        }
    }

    private static ClassificazioneCostoEvBlackjack ClassificaCostoEv(double? perdita, double tolleranza)
    {
        if (!perdita.HasValue)
        {
            return ClassificazioneCostoEvBlackjack.NonValutabile;
        }

        if (perdita.Value <= TolleranzaNumericaZero)
        {
            return ClassificazioneCostoEvBlackjack.Ottimale;
        }

        return perdita.Value <= tolleranza + TolleranzaNumericaZero
            ? ClassificazioneCostoEvBlackjack.QuasiEquivalente
            : ClassificazioneCostoEvBlackjack.ErroreRilevante;
    }

    private static decimal CalcolaPunti(bool conforme, bool assistita) =>
        conforme
            ? assistita ? PuntiDecisioneCorrettaAssistita : PuntiDecisioneCorrettaAutonoma
            : 0m;

    private static CategoriaDecisioneBlackjack ClassificaMano(TrascrizioneDecisioneBlackjack decisione)
    {
        bool coppia = decisione.CarteGiocatore.Count == 2 &&
                      decisione.CarteGiocatore[0].Rango == decisione.CarteGiocatore[1].Rango;
        if (coppia)
        {
            return CategoriaDecisioneBlackjack.Coppia;
        }

        return decisione.ManoSoft
            ? CategoriaDecisioneBlackjack.ManoSoft
            : CategoriaDecisioneBlackjack.ManoHard;
    }

    private static string CreaDescrizioneSituazione(
        TrascrizioneDecisioneBlackjack decisione,
        CategoriaDecisioneBlackjack categoria)
    {
        string mano = categoria switch
        {
            CategoriaDecisioneBlackjack.Coppia => $"Coppia di {DescriviRango(decisione.CarteGiocatore[0].Rango)}",
            CategoriaDecisioneBlackjack.ManoSoft => $"Soft {decisione.TotaleGiocatore}",
            CategoriaDecisioneBlackjack.ManoHard => $"Hard {decisione.TotaleGiocatore}",
            _ => throw new ArgumentOutOfRangeException(nameof(categoria))
        };

        return $"{mano} contro {DescriviCartaBanco(decisione.CartaScopertaBanco)}";
    }

    private static IReadOnlyList<RiepilogoGruppoValutazioneBlackjack> CreaRiepilogo(
        IEnumerable<ValutazioneDecisioneBlackjack> decisioni,
        Func<ValutazioneDecisioneBlackjack, string> chiave)
    {
        return Array.AsReadOnly(decisioni
            .GroupBy(chiave, StringComparer.Ordinal)
            .Select(gruppo => new RiepilogoGruppoValutazioneBlackjack(
                gruppo.Key,
                gruppo.Count(),
                gruppo.Count(decisione => decisione.SceltaConforme),
                gruppo.Count(decisione => !decisione.SceltaConforme)))
            .OrderBy(gruppo => gruppo.Chiave, StringComparer.Ordinal)
            .ToArray());
    }

    private static IReadOnlyList<ErroreRicorrenteBlackjack> CreaErroriRicorrenti(
        IEnumerable<ValutazioneDecisioneBlackjack> decisioni)
    {
        return Array.AsReadOnly(decisioni
            .Where(decisione => !decisione.SceltaConforme)
            .GroupBy(decisione => new
            {
                decisione.Tipo,
                decisione.Categoria,
                decisione.Situazione,
                Scelta = DescriviScelta(decisione),
                Riferimento = DescriviRiferimento(decisione)
            })
            .Select(gruppo =>
            {
                ValutazioneDecisioneBlackjack prima = gruppo
                    .OrderBy(decisione => decisione.NumeroRound)
                    .ThenBy(decisione => decisione.NumeroDecisione)
                    .First();
                ValutazioneDecisioneBlackjack[] valutate = gruppo
                    .Where(decisione => decisione.PerditaEvStimata.HasValue)
                    .ToArray();
                decimal perdita = valutate.Sum(decisione => decisione.PerditaEvStimata.GetValueOrDefault());
                return new ErroreRicorrenteBlackjack(
                    gruppo.Key.Situazione,
                    prima.Categoria,
                    gruppo.Count(),
                    gruppo.Key.Scelta,
                    gruppo.Key.Riferimento,
                    prima.Motivazione,
                    valutate.Length,
                    perdita,
                    valutate.Length == 0 ? 0m : perdita / valutate.Length);
            })
            .OrderByDescending(errore => errore.PerditaEvCumulativa)
            .ThenByDescending(errore => errore.Occorrenze)
            .ThenBy(errore => errore.Situazione, StringComparer.Ordinal)
            .ToArray());
    }

    private static IReadOnlyList<SituazioneAllenamentoBlackjack> CreaSituazioniAllenamento(
        IEnumerable<ValutazioneDecisioneBlackjack> decisioni,
        int massimo)
    {
        if (massimo == 0)
        {
            return Array.Empty<SituazioneAllenamentoBlackjack>();
        }

        return Array.AsReadOnly(decisioni
            .Where(decisione => !decisione.SceltaConforme)
            .GroupBy(decisione => new
            {
                decisione.Tipo,
                decisione.Categoria,
                decisione.Situazione,
                Riferimento = DescriviRiferimento(decisione),
                AzioniConsentite = string.Join(
                    ",",
                    decisione.AzioniConsentite
                        .OrderBy(azione => azione)
                        .Select(azione => azione.ToString())),
                decisione.DeviazioneHiLoApplicata,
                decisione.TrueCountIntero
            })
            .Select(gruppo =>
            {
                ValutazioneDecisioneBlackjack prima = gruppo
                    .OrderBy(decisione => decisione.NumeroRound)
                    .ThenBy(decisione => decisione.NumeroDecisione)
                    .First();
                decimal perditaCumulativa = gruppo.Sum(decisione => decisione.PerditaEvStimata.GetValueOrDefault());
                return new SituazioneAllenamentoBlackjack(
                    $"R{prima.NumeroRound}-D{prima.NumeroDecisione}-{prima.Tipo}",
                    prima.NumeroRound,
                    prima.NumeroDecisione,
                    prima.Tipo,
                    prima.Categoria,
                    prima.Situazione,
                    prima.CarteGiocatore,
                    prima.CartaScopertaBanco,
                    prima.AzioniConsentite,
                    prima.AzioneConsigliata,
                    prima.AssicurazioneConsigliata,
                    prima.DeviazioneHiLoApplicata,
                    prima.RunningCount,
                    prima.TrueCount,
                    prima.TrueCountIntero,
                    gruppo.Count(),
                    prima.Motivazione,
                    prima.ClassificazioneEv,
                    prima.PerditaEvPerUnitaPuntata,
                    prima.PerditaEvStimata,
                    perditaCumulativa);
            })
            .OrderByDescending(situazione => situazione.PerditaEvCumulativa)
            .ThenByDescending(situazione => situazione.Occorrenze)
            .ThenBy(situazione => situazione.Descrizione, StringComparer.Ordinal)
            .Take(massimo)
            .ToArray());
    }

    private static RiepilogoValoreAttesoValutazioneBlackjack CreaRiepilogoValoreAtteso(
        IReadOnlyCollection<ValutazioneDecisioneBlackjack> decisioni,
        double tolleranza)
    {
        ValutazioneDecisioneBlackjack[] valutate = decisioni
            .Where(decisione => decisione.PerditaEvStimata.HasValue)
            .ToArray();
        decimal perdita = valutate.Sum(decisione => decisione.PerditaEvStimata.GetValueOrDefault());
        decimal massima = valutate.Length == 0
            ? 0m
            : valutate.Max(decisione => decisione.PerditaEvStimata.GetValueOrDefault());

        return new RiepilogoValoreAttesoValutazioneBlackjack(
            valutate.Length,
            decisioni.Count - valutate.Length,
            valutate.Count(decisione => decisione.ClassificazioneEv == ClassificazioneCostoEvBlackjack.Ottimale),
            valutate.Count(decisione => decisione.ClassificazioneEv == ClassificazioneCostoEvBlackjack.QuasiEquivalente),
            valutate.Count(decisione => decisione.ClassificazioneEv == ClassificazioneCostoEvBlackjack.ErroreRilevante),
            decisioni.Count == 0 ? 0d : valutate.Length * 100d / decisioni.Count,
            tolleranza,
            perdita,
            valutate.Length == 0 ? 0m : perdita / valutate.Length,
            massima,
            "Il costo EV e aggregato soltanto quando M12 ha prodotto valori esatti completi. Fallback e decisioni non calcolabili non ricevono penalizzazioni numeriche.");
    }

    private static RiepilogoConteggioValutazioneBlackjack CreaRiepilogoConteggio(
        IReadOnlyCollection<ValutazioneDecisioneBlackjack> decisioni)
    {
        ValutazioneDecisioneBlackjack[] conConteggio = decisioni
            .Where(decisione => decisione.TrueCountIntero.HasValue)
            .ToArray();
        ValutazioneDecisioneBlackjack[] deviazioni = decisioni
            .Where(decisione => decisione.DeviazioneHiLoApplicata)
            .ToArray();

        return new RiepilogoConteggioValutazioneBlackjack(
            conConteggio.Length,
            deviazioni.Length,
            deviazioni.Count(decisione => decisione.SceltaConforme),
            deviazioni.Count(decisione => !decisione.SceltaConforme),
            conConteggio.Length == 0 ? null : conConteggio.Average(decisione => decisione.TrueCount.GetValueOrDefault()),
            conConteggio.Length == 0 ? null : conConteggio.Min(decisione => decisione.TrueCountIntero.GetValueOrDefault()),
            conConteggio.Length == 0 ? null : conConteggio.Max(decisione => decisione.TrueCountIntero.GetValueOrDefault()));
    }

    private static RiepilogoPuntateValutazioneBlackjack CreaRiepilogoPuntate(
        TrascrizioneSessioneBlackjack trascrizione)
    {
        decimal[] puntate = trascrizione.Round.Select(round => round.PuntataIniziale).ToArray();
        if (puntate.Length == 0)
        {
            return new RiepilogoPuntateValutazioneBlackjack(
                0,
                0m,
                0m,
                0m,
                false,
                "Nessun round con puntata registrato.");
        }

        return new RiepilogoPuntateValutazioneBlackjack(
            puntate.Length,
            puntate.Min(),
            puntate.Max(),
            puntate.Average(),
            puntate.Distinct().Skip(1).Any(),
            "La variabilita delle puntate e descritta ma non valutata: blackjack-session-v3 non registra il conteggio prima della puntata.");
    }

    private static LivelloValutazioneBlackjack Classifica(double indice, int decisioni) =>
        decisioni == 0 ? LivelloValutazioneBlackjack.NessunaDecisione : indice switch
        {
            >= 90d => LivelloValutazioneBlackjack.Eccellente,
            >= 75d => LivelloValutazioneBlackjack.Solida,
            >= 60d => LivelloValutazioneBlackjack.InCrescita,
            _ => LivelloValutazioneBlackjack.DaRivedere
        };

    private static string DescriviCategoria(CategoriaDecisioneBlackjack categoria) => categoria switch
    {
        CategoriaDecisioneBlackjack.ManoHard => "Mani hard",
        CategoriaDecisioneBlackjack.ManoSoft => "Mani soft",
        CategoriaDecisioneBlackjack.Coppia => "Coppie",
        CategoriaDecisioneBlackjack.Assicurazione => "Assicurazione",
        _ => throw new ArgumentOutOfRangeException(nameof(categoria))
    };

    private static string DescriviRiferimento(ValutazioneDecisioneBlackjack decisione)
    {
        if (decisione.Tipo == TipoDecisioneValutataBlackjack.Assicurazione)
        {
            return decisione.AssicurazioneConsigliata == true
                ? "Prendere assicurazione"
                : "Rifiutare assicurazione";
        }

        return decisione.AzioneConsigliata?.ToString() ?? "Non disponibile";
    }

    private static string DescriviScelta(ValutazioneDecisioneBlackjack decisione)
    {
        if (decisione.Tipo == TipoDecisioneValutataBlackjack.Assicurazione)
        {
            return decisione.AssicurazioneScelta == true
                ? "Assicurazione presa"
                : "Assicurazione rifiutata";
        }

        return decisione.AzioneScelta?.ToString() ?? "Non disponibile";
    }

    private static string DescriviCartaBanco(Carta carta) => carta.Rango switch
    {
        Rango.Asso => "Asso",
        Rango.Fante or Rango.Donna or Rango.Re => "10",
        _ => ((int)carta.Rango).ToString(System.Globalization.CultureInfo.InvariantCulture)
    };

    private static string DescriviRango(Rango rango) => rango switch
    {
        Rango.Asso => "Assi",
        Rango.Due => "2",
        Rango.Tre => "3",
        Rango.Quattro => "4",
        Rango.Cinque => "5",
        Rango.Sei => "6",
        Rango.Sette => "7",
        Rango.Otto => "8",
        Rango.Nove => "9",
        Rango.Dieci => "10",
        Rango.Fante => "Fanti",
        Rango.Donna => "Donne",
        Rango.Re => "Re",
        Rango.Jolly => "Jolly",
        _ => throw new ArgumentOutOfRangeException(nameof(rango))
    };
}
