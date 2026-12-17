using Unity.Netcode;
using UnityEngine;

// Evento global de la partida (MatchEnded). Solo lo envía el servidor/host,
// para que haya uno por partida y no uno por jugador.
public class ServerMatchTelemetry : MonoBehaviour
{
    private float matchStartTime = -1f;
    private int lastTeamScore;
    private int maxPlayers;

    private bool MatchRunning => matchStartTime >= 0f;

    private void Update()
    {
        NetworkManager network = NetworkManager.Singleton;
        bool isServer = network != null && network.IsServer;

        // El servidor se ha apagado (o el host ha salido): la partida ha terminado.
        if (!isServer)
        {
            if (MatchRunning)
                SendMatchEnded();

            return;
        }

        RoleManager roles = RoleManager.Instance;

        if (!MatchRunning && roles != null && roles.IsSpawned && roles.gameStarted.Value)
            matchStartTime = Time.time;

        if (!MatchRunning)
            return;

        if (ManagerPuntuacion.Instance != null && ManagerPuntuacion.Instance.IsSpawned)
            lastTeamScore = ManagerPuntuacion.Instance.puntuacion.Value;

        maxPlayers = Mathf.Max(maxPlayers, network.ConnectedClientsIds.Count);
    }

    private void OnApplicationQuit()
    {
        if (MatchRunning)
            SendMatchEnded();
    }

    private void SendMatchEnded()
    {
        int seconds = Mathf.RoundToInt(Time.time - matchStartTime);
        if (AnalyticsManager.Instance != null)
            AnalyticsManager.Instance.RecordMatchEnded(lastTeamScore, seconds, maxPlayers);

        matchStartTime = -1f;
        lastTeamScore = 0;
        maxPlayers = 0;
    }
}
