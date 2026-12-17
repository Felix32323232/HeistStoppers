using Unity.Services.Analytics;
using UnityEngine;

// Todos los eventos de Analytics pasan por aquí, como en el ejercicio 10. Cada evento debe
// existir (y estar activado) en el Event Manager del Dashboard con los mismos parámetros
// y tipos, o Analytics lo descarta sin avisar.
public class AnalyticsManager : MonoBehaviour
{
    public static AnalyticsManager Instance { get; private set; }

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

    private bool CanRecord()
    {
        return AnalyticsConsentManager.Instance != null &&
               AnalyticsConsentManager.Instance.IsCollectionEnabled;
    }

    // Lo envía el dueño de cada jugador al empezar la partida.
    public void RecordMatchJoined(RoleManager.Role role, bool isHost, int matchNumber)
    {
        if (!CanRecord()) return;

        CustomEvent matchJoinedEvent = new CustomEvent("MatchJoined")
        {
            { "role", role.ToString() },
            { "isHost", isHost },
            { "matchNumber", matchNumber }
        };

        AnalyticsService.Instance.RecordEvent(matchJoinedEvent);
        Debug.Log($"[Analytics] MatchJoined (rol: {role}, host: {isHost})");
    }

    public void RecordMissionCompleted(RoleManager.Role role, string missionType, Vector3 position)
    {
        if (!CanRecord()) return;

        CustomEvent missionEvent = new CustomEvent("MissionCompleted")
        {
            { "role", role.ToString() },
            { "missionType", missionType },
            { "posX", position.x },
            { "posY", position.y },
            { "posZ", position.z }
        };

        AnalyticsService.Instance.RecordEvent(missionEvent);
        Debug.Log($"[Analytics] MissionCompleted: {missionType} en {position}");
    }

    public void RecordNpcServed(RoleManager.Role role, Vector3 position)
    {
        if (!CanRecord()) return;

        CustomEvent npcEvent = new CustomEvent("NpcServed")
        {
            { "role", role.ToString() },
            { "posX", position.x },
            { "posY", position.y },
            { "posZ", position.z }
        };

        AnalyticsService.Instance.RecordEvent(npcEvent);
        Debug.Log($"[Analytics] NpcServed en {position}");
    }

    // Lo envía el dueño de cada jugador: un resumen por jugador y partida con los
    // contadores acumulados en local (MatchMetrics), en vez de un evento por acción.
    public void RecordMatchSummary(MatchMetrics match, RoleManager.Role role, int teamScore, bool newRecord)
    {
        if (!CanRecord()) return;

        CustomEvent summaryEvent = new CustomEvent("MatchSummary")
        {
            { "role", role.ToString() },
            { "startRole", match.StartRole.ToString() },
            { "matchSeconds", Mathf.RoundToInt(match.MatchSeconds) },
            { "secondsRed", Mathf.RoundToInt(match.SecondsByRole[(int)RoleManager.Role.Red]) },
            { "secondsBlue", Mathf.RoundToInt(match.SecondsByRole[(int)RoleManager.Role.Blue]) },
            { "secondsGreen", Mathf.RoundToInt(match.SecondsByRole[(int)RoleManager.Role.Green]) },
            { "secondsYellow", Mathf.RoundToInt(match.SecondsByRole[(int)RoleManager.Role.Yellow]) },
            { "npcsKicked", match.NpcsKicked },
            { "playersKicked", match.PlayersKicked },
            { "npcsInteracted", match.NpcsInteracted },
            { "missionsCompleted", match.MissionsCompleted },
            { "teamScore", teamScore },
            { "newRecord", newRecord }
        };

        AnalyticsService.Instance.RecordEvent(summaryEvent);
        FlushEvents(); // Fin de partida: no esperar al envío por lotes (~60 s).
        Debug.Log($"[Analytics] MatchSummary (puntuación {teamScore})");
    }

    // Lo envía solo el servidor/host: un evento global por partida.
    public void RecordMatchEnded(int teamScore, int matchSeconds, int playerCount)
    {
        if (!CanRecord()) return;

        CustomEvent endedEvent = new CustomEvent("MatchEnded")
        {
            { "teamScore", teamScore },
            { "matchSeconds", matchSeconds },
            { "playerCount", playerCount }
        };

        AnalyticsService.Instance.RecordEvent(endedEvent);
        FlushEvents();
        Debug.Log($"[Analytics] MatchEnded (puntuación {teamScore}, {matchSeconds} s, {playerCount} jugadores)");
    }

    public void FlushEvents()
    {
        if (!CanRecord()) return;
        AnalyticsService.Instance.Flush();
    }

    // Tema 4: si el juego se minimiza o se cierra antes del envío por lotes, se manda ya.
    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
            FlushEvents();
    }

    private void OnApplicationQuit()
    {
        FlushEvents();
    }
}
