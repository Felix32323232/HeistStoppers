using UnityEngine;

// Crea en tiempo de ejecución el objeto [UnityCloudServices] con los componentes
// de Cloud Save y Analytics, y la interfaz del juego, así no hace falta tocar ninguna escena.
public static class ServicesBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        var services = new GameObject("[UnityCloudServices]");
        Object.DontDestroyOnLoad(services);

        // AnalyticsConsentManager inicia Unity Services y el login anónimo en su Start.
        services.AddComponent<AnalyticsConsentManager>();
        services.AddComponent<ServerMatchTelemetry>();

        // Interfaz con el estilo del juego: retoca la UI de la escena y crea el menú de pausa
        // (estadísticas y privacidad incluidas). Vive con la escena, no entre escenas.
        // Si algo del retoque falla, el juego sigue con su interfaz de siempre y el menú y el audio se crean igual.
        try
        {
            HeistUISkin.Apply();
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
        }

        new GameObject("[HeistUI]").AddComponent<PauseMenuUI>();
        new GameObject("[HeistAudio]").AddComponent<GameAudio>();
    }
}
