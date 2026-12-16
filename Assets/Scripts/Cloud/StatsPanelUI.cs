using UnityEngine;

// Panel de estadísticas en partida (IMGUI).
// TAB lo muestra u oculta, F5 sincroniza con Cloud Save y F6 cambia la privacidad.
public class StatsPanelUI : MonoBehaviour
{
    [SerializeField] private KeyCode toggleKey = KeyCode.Tab;
    [SerializeField] private KeyCode syncKey = KeyCode.F5;

    private bool visible;

    private void Update()
    {
        if (Input.GetKeyDown(toggleKey))
            visible = !visible;

        if (Input.GetKeyDown(syncKey) && PlayerStatsTracker.Local != null)
            PlayerStatsTracker.Local.Sync();
    }

    private void OnGUI()
    {
        if (!visible)
            return;

        GUILayout.BeginArea(new Rect(20f, 20f, 360f, 360f), GUI.skin.box);
        GUILayout.Label("<b>ESTADÍSTICAS</b>", RichLabel());

        PlayerStatsTracker tracker = PlayerStatsTracker.Local;

        GUILayout.Label("PlayerId: " + (UnityServicesInitializer.PlayerId ?? "sin sesión"));

        if (tracker == null)
        {
            GUILayout.Label("Entra en una partida para ver tus estadísticas.");
        }
        else
        {
            PlayerStats s = tracker.Current;

            GUILayout.Label("Estado: " + tracker.Status + (tracker.InMatch ? " (en partida)" : ""));
            GUILayout.Space(6f);
            GUILayout.Label($"Partidas jugadas: {s.matchesPlayed}");
            GUILayout.Label($"   Rojo {s.matchesRed} · Azul {s.matchesBlue} · Verde {s.matchesGreen} · Amarillo {s.matchesYellow}");
            GUILayout.Label($"NPCs pateados: {s.npcsKicked}");
            GUILayout.Label($"Jugadores pateados: {s.playersKicked}");
            GUILayout.Label($"Récord de puntuación: {s.bestScore}");
            GUILayout.Label($"Puntos históricos: {s.totalScore}");
            GUILayout.Label($"Tiempo total: {FormatTime(s.secondsPlayed)}");
            GUILayout.Label($"   Rojo {FormatTime(s.secondsRed)} · Azul {FormatTime(s.secondsBlue)}");
            GUILayout.Label($"   Verde {FormatTime(s.secondsGreen)} · Amarillo {FormatTime(s.secondsYellow)}");
            GUILayout.Label($"NPCs atendidos: {s.npcsInteracted}");
            GUILayout.Label($"Misiones completadas: {s.missionsCompleted}");
        }

        GUILayout.Space(6f);
        GUILayout.Label("Analytics: " + (AnalyticsConsentManager.HasConsent ? "activado" : "desactivado"));
        GUILayout.Label($"[{toggleKey}] cerrar · [{syncKey}] sincronizar · [F6] privacidad");
        GUILayout.EndArea();
    }

    private static string FormatTime(float seconds)
    {
        int total = Mathf.FloorToInt(seconds);
        return $"{total / 3600}h {total / 60 % 60:00}m {total % 60:00}s";
    }

    private static GUIStyle RichLabel()
    {
        return new GUIStyle(GUI.skin.label) { richText = true };
    }
}
