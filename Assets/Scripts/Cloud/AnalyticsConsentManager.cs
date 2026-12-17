using System;
using System.Threading.Tasks;
using Unity.Services.Analytics;
using UnityEngine;
#if ENABLE_UNITY_CONSENT
using UnityEngine.UnityConsent;
#endif

// Consentimiento de Analytics (RGPD), como en el ejercicio 10: sin respuesta del jugador
// no se envía nada. La elección se guarda en PlayerPrefs y se puede revocar en cualquier
// momento con F6 o en Pausa > Ajustes. El aviso con Aceptar/Rechazar lo crea PauseMenuUI.
public class AnalyticsConsentManager : MonoBehaviour
{
    public static AnalyticsConsentManager Instance { get; private set; }

    [SerializeField] private KeyCode toggleKey = KeyCode.F6;

    private const string ConsentPrefKey = "HeistStoppers.AnalyticsConsent"; // -1 = sin responder, 0 = rechazado, 1 = aceptado
    public bool IsCollectionEnabled { get; private set; } = false;

    public bool HasAnswered => PlayerPrefs.GetInt(ConsentPrefKey, -1) != -1;
    public bool HasConsent => PlayerPrefs.GetInt(ConsentPrefKey, -1) == 1;

    private bool servicesReady;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private async void Start()
    {
        await InitializeAnalyticsAsync();
    }

    private async Task InitializeAnalyticsAsync()
    {
        try
        {
            // Unity Services y el login anónimo, una sola vez para Relay, Cloud Save y Analytics.
            await UnityServicesInitializer.InitializeAsync();
            servicesReady = true;

            int savedConsent = PlayerPrefs.GetInt(ConsentPrefKey, -1);

            if (savedConsent == 1)
                EnableDataCollection();
            else if (savedConsent == 0)
                DisableDataCollection();
            // -1: primera vez, PauseMenuUI enseña el aviso para elegir.
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[AnalyticsConsent] No se pudo iniciar Unity Services: {ex.Message}");
        }
    }

    private void Update()
    {
        if (!Input.GetKeyDown(toggleKey))
            return;

        if (HasConsent)
            RevokeConsent();
        else
            OnAcceptConsent();
    }

    public void OnAcceptConsent()
    {
        PlayerPrefs.SetInt(ConsentPrefKey, 1);
        PlayerPrefs.Save();
        EnableDataCollection();
    }

    public void OnDeclineConsent()
    {
        PlayerPrefs.SetInt(ConsentPrefKey, 0);
        PlayerPrefs.Save();
        DisableDataCollection();
    }

    public void RevokeConsent()
    {
        OnDeclineConsent();
        Debug.Log("[AnalyticsConsent] El jugador ha retirado el consentimiento.");
    }

    // Si Unity Services aún no está listo, InitializeAnalyticsAsync lo aplica al terminar.
    private void EnableDataCollection()
    {
        if (!servicesReady)
            return;

#if ENABLE_UNITY_CONSENT
        // En Unity 6.3 StartDataCollection está obsoleto: se usa EndUserConsent (tema 4).
        ConsentState state = EndUserConsent.GetConsentState();
        state.AnalyticsIntent = ConsentStatus.Granted;
        EndUserConsent.SetConsentState(state);
#else
        AnalyticsService.Instance.StartDataCollection();
#endif
        IsCollectionEnabled = true;
        Debug.Log("[AnalyticsConsent] Recogida de datos activada.");
    }

    private void DisableDataCollection()
    {
        IsCollectionEnabled = false;

        if (!servicesReady)
            return;

#if ENABLE_UNITY_CONSENT
        ConsentState state = EndUserConsent.GetConsentState();
        state.AnalyticsIntent = ConsentStatus.Denied;
        EndUserConsent.SetConsentState(state);
#else
        AnalyticsService.Instance.StopDataCollection();
#endif
        Debug.Log("[AnalyticsConsent] Recogida de datos desactivada.");
    }
}
