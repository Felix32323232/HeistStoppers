using UnityEngine;

// Crea en tiempo de ejecución el objeto [UnityCloudServices] con los componentes
// de Cloud Save y Analytics, así no hace falta tocar ninguna escena.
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
        services.AddComponent<StatsPanelUI>();
    }
}
