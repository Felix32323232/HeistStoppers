using UnityEngine;

// Crea al arrancar los objetos persistentes de los ejercicios 9 y 10 (CloudSaveManager,
// y AnalyticsConsentManager + AnalyticsManager), y la interfaz del juego. Es lo mismo que
// ponerlos a mano en la escena de inicio: cada uno se marca con DontDestroyOnLoad en su Awake.
public static class ServicesBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        new GameObject("CloudSaveManager").AddComponent<CloudSaveManager>();

        // AnalyticsConsentManager inicia Unity Services y el login anónimo en su Start.
        var analytics = new GameObject("AnalyticsManager");
        analytics.AddComponent<AnalyticsConsentManager>();
        analytics.AddComponent<AnalyticsManager>();
        analytics.AddComponent<ServerMatchTelemetry>();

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
