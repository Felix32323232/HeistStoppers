using System;
using Unity.Services.Analytics;
using UnityEngine;
#if ENABLE_UNITY_CONSENT
using UnityEngine.UnityConsent;
#endif

// Consentimiento de Analytics. Sin respuesta del jugador no se envía nada.
// La elección se guarda en PlayerPrefs y se puede cambiar en cualquier momento con F6.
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

    private void OnGUI()
    {
        if (HasAnswered)
            return;

        const float width = 460f;
        const float height = 150f;
        Rect box = new Rect((Screen.width - width) / 2f, Screen.height - height - 20f, width, height);

        GUI.Box(box, "Privacidad");
        GUI.Label(
            new Rect(box.x + 15f, box.y + 25f, width - 30f, 70f),
            "HeistStoppers usa Unity Analytics para recoger datos anónimos de juego " +
            "(rol, misiones, tiempo de partida) y mejorar el juego. " +
            "Puedes cambiar tu elección cuando quieras con " + toggleKey + ".");

        if (GUI.Button(new Rect(box.x + 15f, box.y + 105f, 200f, 30f), "Aceptar"))
            SetConsent(true);

        if (GUI.Button(new Rect(box.x + width - 215f, box.y + 105f, 200f, 30f), "Rechazar"))
            SetConsent(false);
    }
}
