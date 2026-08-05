namespace BlackjackSimulator.ConsoleApp;

internal static class CompatibilitaTerminaleTui
{
    public static bool PuoAvviare() => PuoAvviare(
        Console.IsInputRedirected,
        Console.IsOutputRedirected,
        Environment.UserInteractive);

    public static bool PuoAvviare(
        bool inputReindirizzato,
        bool outputReindirizzato,
        bool ambienteInterattivo) =>
        !inputReindirizzato && !outputReindirizzato && ambienteInterattivo;

    public static bool ProvaLeggereDimensioni(out int larghezza, out int altezza)
    {
        try
        {
            larghezza = Console.WindowWidth;
            altezza = Console.WindowHeight;
            return larghezza > 0 && altezza > 0;
        }
        catch (Exception eccezione) when (
            eccezione is IOException or PlatformNotSupportedException or InvalidOperationException)
        {
            larghezza = 0;
            altezza = 0;
            return false;
        }
    }
}
