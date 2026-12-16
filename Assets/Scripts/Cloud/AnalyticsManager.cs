using Unity.Services.Analytics;
using UnityEngine;

// Todos los eventos de Analytics pasan por aquí. Cada evento debe existir (y estar
// activado) en el Event Manager del Dashboard con los mismos parámetros y tipos,
// o Analytics lo descarta sin avisar.
public static class AnalyticsManager
{
    public static bool CanRecord()
    {
        return AnalyticsConsentManager.HasConsent && UnityServicesInitializer.IsReady;
    }

    public static void MatchJoined(RoleManager.Role role, bool isHost, int matchNumber)
    {
        Record(new CustomEvent("MatchJoined")
        {
            { "role", role.ToString() },
            { "isHost", isHost },
            { "matchNumber", matchNumber }
        });
    }

    public static void MissionCompleted(RoleManager.Role role, string missionType, Vector3 position)
    {
        Record(new CustomEvent("MissionCompleted")
        {
            { "role", role.ToString() },
            { "missionType", missionType },
            { "posX", position.x },
            { "posY", position.y },
            { "posZ", position.z }
        });
    }

    public static void NpcServed(RoleManager.Role role, Vector3 position)
    {
        Record(new CustomEvent("NpcServed")
        {
            { "role", role.ToString() },
            { "posX", position.x },
            { "posY", position.y },
            { "posZ", position.z }
        });
    }

    // Lo envía el dueño de cada jugador: un resumen por jugador y partida.
    public static void MatchSummary(MatchMetrics match, RoleManager.Role role, int teamScore, bool newRecord)
    {
        Record(new CustomEvent("MatchSummary")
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
        }, flush: true);
    }

    // Lo envía solo el servidor/host: un evento global por partida.
    public static void MatchEnded(int teamScore, int matchSeconds, int playerCount)
    {
        Record(new CustomEvent("MatchEnded")
        {
            { "teamScore", teamScore },
            { "matchSeconds", matchSeconds },
            { "playerCount", playerCount }
        }, flush: true);
    }

    private static void Record(CustomEvent analyticsEvent, bool flush = false)
    {
        if (!CanRecord())
            return;

        AnalyticsService.Instance.RecordEvent(analyticsEvent);

        // Los eventos de fin de partida no esperan al envío por lotes (~60 s):
        // el juego puede cerrarse justo después.
        if (flush)
            AnalyticsService.Instance.Flush();
    }
}
