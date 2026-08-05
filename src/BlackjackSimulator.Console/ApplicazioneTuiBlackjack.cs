using BlackjackSimulator.Coaching.Ev;
using BlackjackSimulator.Play;
using Terminal.Gui;

namespace BlackjackSimulator.ConsoleApp;

internal static class ApplicazioneTuiBlackjack
{
    public static SceltaAvvioTui Esegui(OpzioniConsole opzioni)
    {
        ArgumentNullException.ThrowIfNull(opzioni);
        if (!CompatibilitaTerminaleTui.PuoAvviare())
        {
            throw new InvalidOperationException(
                "La modalita --tui richiede un terminale interattivo con input e output non reindirizzati.");
        }

        if (CompatibilitaTerminaleTui.ProvaLeggereDimensioni(out int larghezza, out int altezza) &&
            CompatibilitaUxTuiBlackjack.ValutaDimensioni(larghezza, altezza) == ProfiloDimensioniTuiBlackjack.NonSupportato)
        {
            throw new InvalidOperationException(
                CompatibilitaUxTuiBlackjack.CreaMessaggioDimensioni(larghezza, altezza));
        }

        SceltaAvvioTui scelta = SceltaAvvioTui.Esci;
        Application.Init();

        try
        {
            Toplevel top = Application.Top;
            var menu = new MenuBar(
                new MenuBarItem[]
                {
                    new(
                        "_Applicazione",
                        new MenuItem[]
                        {
                            new(
                                "_Partita assistita",
                                "Configura e gioca nel tavolo Terminal.Gui",
                                AvviaPartita),
                            new(
                                "Dashboard _simulazioni",
                                "Sessioni, confronti, casino ed esportazione CSV",
                                ApriDashboard),
                            new(
                                "P_reset didattici",
                                "Scenari pronti modificabili prima dell'esecuzione",
                                ApriPreset),
                            new(
                                "_Dimostrazione rapida",
                                "Esegue il round dimostrativo della CLI",
                                () => Seleziona(SceltaAvvioTui.Dimostrazione)),
                            new(
                                "_Esci",
                                "Chiude Blackjack Probability Simulator",
                                () => Seleziona(SceltaAvvioTui.Esci))
                        }),
                    new(
                        "_Aiuto",
                        new MenuItem[]
                        {
                            new("_Comandi e preset", "Mostra modalita, preset e scorciatoie", MostraAiuto),
                            new("_Compatibilita", "Mostra requisiti terminale e matrice UX", MostraCompatibilita),
                            new("_Informazioni", "Informazioni sul tavolo TUI", MostraInformazioni)
                        })
                });

            var finestra = new Window("BLACKJACK PROBABILITY SIMULATOR - M17.4")
            {
                X = 0,
                Y = 1,
                Width = Dim.Fill(),
                Height = Dim.Fill() - 1
            };

            var introduzione = new Label(
                "Terminal.Gui ospita partita, preset e dashboard di simulazione native.\n" +
                "I motori deterministici, il sabot, il coaching e l'EV restano quelli gia validati.\n" +
                "I preset sono modificabili e le dashboard dichiarano prospettiva e carico di lavoro.")
            {
                X = 2,
                Y = 1,
                Width = Dim.Fill(2),
                Height = 4
            };

            var pulsantePartita = new Button("_Partita assistita")
            {
                X = 2,
                Y = 6,
                Width = 28
            };
            pulsantePartita.Clicked += AvviaPartita;

            var descrizionePartita = new Label(CatalogoNavigazioneTui.Tutte[0].Descrizione)
            {
                X = Pos.Right(pulsantePartita) + 2,
                Y = Pos.Top(pulsantePartita),
                Width = Dim.Fill(2),
                Height = 2
            };

            var pulsanteDashboard = new Button("Dashboard _simulazioni")
            {
                X = Pos.Left(pulsantePartita),
                Y = Pos.Bottom(pulsantePartita) + 3,
                Width = 28
            };
            pulsanteDashboard.Clicked += ApriDashboard;

            var descrizioneDashboard = new Label(CatalogoNavigazioneTui.Tutte[1].Descrizione)
            {
                X = Pos.Right(pulsanteDashboard) + 2,
                Y = Pos.Top(pulsanteDashboard),
                Width = Dim.Fill(2),
                Height = 2
            };

            var pulsantePreset = new Button("P_reset didattici")
            {
                X = Pos.Left(pulsantePartita),
                Y = Pos.Bottom(pulsanteDashboard) + 3,
                Width = 28
            };
            pulsantePreset.Clicked += ApriPreset;

            var descrizionePreset = new Label(CatalogoNavigazioneTui.Tutte[2].Descrizione)
            {
                X = Pos.Right(pulsantePreset) + 2,
                Y = Pos.Top(pulsantePreset),
                Width = Dim.Fill(2),
                Height = 2
            };

            var pulsanteDimostrazione = new Button("_Dimostrazione rapida")
            {
                X = Pos.Left(pulsantePartita),
                Y = Pos.Bottom(pulsantePreset) + 3,
                Width = 28
            };
            pulsanteDimostrazione.Clicked += () => Seleziona(SceltaAvvioTui.Dimostrazione);

            var descrizioneDimostrazione = new Label(CatalogoNavigazioneTui.Tutte[3].Descrizione)
            {
                X = Pos.Right(pulsanteDimostrazione) + 2,
                Y = Pos.Top(pulsanteDimostrazione),
                Width = Dim.Fill(2),
                Height = 2
            };

            var pulsanteAiuto = new Button("_Aiuto comandi")
            {
                X = Pos.Left(pulsantePartita),
                Y = Pos.Bottom(pulsanteDimostrazione) + 3,
                Width = 28
            };
            pulsanteAiuto.Clicked += MostraAiuto;

            var descrizioneAiuto = new Label(CatalogoNavigazioneTui.Tutte[4].Descrizione)
            {
                X = Pos.Right(pulsanteAiuto) + 2,
                Y = Pos.Top(pulsanteAiuto),
                Width = Dim.Fill(2),
                Height = 2
            };

            finestra.Add(
                introduzione,
                pulsantePartita,
                descrizionePartita,
                pulsanteDashboard,
                descrizioneDashboard,
                pulsantePreset,
                descrizionePreset,
                pulsanteDimostrazione,
                descrizioneDimostrazione,
                pulsanteAiuto,
                descrizioneAiuto);

            var barraStato = new StatusBar(
                new StatusItem[]
                {
                    new(Key.CtrlMask | Key.Q, "~^Q~ Esci", () => Seleziona(SceltaAvvioTui.Esci)),
                    new(Key.F1, "~F1~ Aiuto", MostraAiuto),
                    new(Key.CtrlMask | Key.P, "~^P~ Partita", AvviaPartita),
                    new(Key.CtrlMask | Key.S, "~^S~ Simulazioni", ApriDashboard),
                    new(Key.CtrlMask | Key.R, "~^R~ Preset", ApriPreset)
                });

            top.Add(menu, finestra, barraStato);
            pulsantePartita.SetFocus();
            Application.Run();
        }
        finally
        {
            Application.Shutdown();
        }

        return scelta;

        void AvviaPartita() => AvviaPartitaConOpzioni(opzioni);

        void AvviaPartitaConOpzioni(OpzioniConsole opzioniPartita)
        {
            try
            {
                int seed = opzioniPartita.Seed ?? Random.Shared.Next();
                ConfigurazionePartitaInterattivaBlackjack? configurazione =
                    ConfiguratorePartitaTui.Configura(opzioniPartita, seed);
                if (configurazione is null)
                {
                    return;
                }

                IProviderSupportoEvBlackjack? providerEv =
                    configurazione.Assistente.Profilo == ProfiloAssistenteBlackjack.ValoreAttesoEsatto
                        ? new ProviderSupportoEvOsservabileBlackjack()
                        : null;
                var interfaccia = new InterfacciaPartitaTerminalGuiBlackjack();
                _ = new SessioneInterattivaBlackjack().Esegui(configurazione, interfaccia, providerEv);
            }
            catch (Exception eccezione) when (
                eccezione is ArgumentException or InvalidOperationException or OverflowException)
            {
                MessageBox.Query("Errore partita TUI", eccezione.Message, "OK");
            }
        }

        void ApriDashboard() => DashboardTerminalGuiBlackjack.Apri(opzioni);

        void ApriPreset()
        {
            PresetBlackjack? preset = SelettorePresetTerminalGuiBlackjack.Seleziona();
            if (preset is null)
            {
                return;
            }

            OpzioniConsole opzioniPreset = CatalogoPresetBlackjack.CreaOpzioni(preset.Id);
            switch (preset.Destinazione)
            {
                case DestinazionePresetBlackjack.Partita:
                    AvviaPartitaConOpzioni(opzioniPreset);
                    break;
                case DestinazionePresetBlackjack.Dashboard:
                    DashboardTerminalGuiBlackjack.Apri(opzioniPreset);
                    break;
                case DestinazionePresetBlackjack.Report:
                    MessageBox.Query(
                        "Preset report",
                        "Il report completo resta un comando CLI. Usare: preset report-didattico",
                        "OK");
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(preset.Destinazione));
            }
        }

        void Seleziona(SceltaAvvioTui nuovaScelta)
        {
            scelta = nuovaScelta;
            Application.RequestStop();
        }
    }

    private static void MostraAiuto()
    {
        MessageBox.Query(
            "Aiuto M17.4",
            AiutoConsole.CreaRiepilogoTui(),
            "OK");
    }

    private static void MostraCompatibilita()
    {
        string matrice = string.Join(
            '\n',
            CompatibilitaUxTuiBlackjack.Matrice.Select(voce =>
                $"{voce.Ambiente}: {voce.Stato}; {voce.VerificaManuale}"));
        MessageBox.Query(
            "Compatibilita TUI",
            $"Dimensioni minime: {CompatibilitaUxTuiBlackjack.LarghezzaMinima}x{CompatibilitaUxTuiBlackjack.AltezzaMinima}\n\n{matrice}",
            "OK");
    }

    private static void MostraInformazioni()
    {
        MessageBox.Query(
            "Terminal.Gui",
            "Tavolo, preset e dashboard TUI native M17.4\n" +
            "Terminal.Gui 1.19.0\n" +
            ".NET 8\n\n" +
            "Le opzioni legacy restano disponibili; i nuovi sottocomandi vengono normalizzati sugli stessi contratti.",
            "OK");
    }
}
