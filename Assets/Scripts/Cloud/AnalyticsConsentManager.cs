using System;
using Unity.Services.Analytics;
using UnityEngine;
#if ENABLE_UNITY_CONSENT
using UnityEngine.UnityConsent;
#endif

// Consentimiento de Analytics. Sin respuesta del jugador no se envía nada.
// La elección se guarda en PlayerPrefs y se puede cambiar en cualquier momento con F6
// o en Pausa > Ajustes. El aviso para elegir lo muestra PauseMenuUI.
public class AnalyticsConsentManager : MonoBehaviour
{
    private const string PrefsKey = "HeistStoppers.AnalyticsConsent";
    private const int Unknown = -1;
    private const int Denied = 0;
    private const int Granted = 1;

    [SerializeField] private KeyCode toggleKey = KeyCode.F6;

    public static bool HasConsent => PlayerPrefs.GetInt(PrefsKey, Unknown) == Granted;
    public static bool HasAnswered => PlayerPrefs.GetInt(PrefsKey, Unknown) != Unknown;

    private bool servicesReady;

    private async void Start()
    {
        try
        {
            await UnityServicesInitializer.InitializeAsync();
            servicesReady = true;

            if (HasAnswered)
                Apply(HasConsent);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Analytics] Unity Services no disponible: " + e.Message);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(toggleKey))
            SetConsent(!HasConsent);
    }

    public void SetConsent(bool granted)
    {
        PlayerPrefs.SetInt(PrefsKey, granted ? Granted : Denied);
        PlayerPrefs.Save();

        if (servicesReady)
            Apply(granted);

        Debug.Log("[Analytics] Privacidad: " + (granted ? "aceptada" : "rechazada"));
    }

    private static void Apply(bool granted)
    {
#if ENABLE_UNITY_CONSENT
        ConsentState state = EndUserConsent.GetConsentState();
        state.AnalyticsIntent = granted ? ConsentStatus.Granted : ConsentStatus.Denied;
        EndUserConsent.SetConsentState(state);
#else
        if (granted)
            AnalyticsService.Instance.StartDataCollection();
        else
            AnalyticsService.Instance.StopDataCollection();
#endif
    }
}
