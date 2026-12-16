using System;
using System.Threading.Tasks;
using Unity.Netcode;
using UnityEngine;

// Estadísticas del jugador local. Solo trabaja el dueño (IsOwner): son datos personales.
// Carga sus datos de Cloud Save al aparecer y los guarda con el patrón Dirty Flag:
// cada cambio marca "dirty" y solo se guarda cada 30 s, al acabar la partida,
// al pausar y al salir. El servidor le avisa con RPCs (SendTo.Owner) de lo que valida.
public class PlayerStatsTracker : NetworkBehaviour
{
    [SerializeField] private float autoSaveInterval = 30f;

    public static PlayerStatsTracker Local { get; private set; }

    public string Status { get; private set; } = "Cargando...";
    public bool InMatch => match != null;

    // Últimos datos confirmados en la nube y su write lock.
    private PlayerStats cloudStats;
    private string writeLock;
    // Lo jugado desde el último guardado correcto.
    private PlayerStats pending = new PlayerStats();

    private bool loadFinished;
    private bool dirty;
    private bool saving;
    private bool saveAgain;
    private float nextSaveTime;

    private MatchMetrics match;
    private RoleManager.Role lastRole;
    private int lastTeamScore;

    // Datos de la nube más lo que aún no se ha guardado.
    public PlayerStats Current
    {
        get
        {
            PlayerStats current = cloudStats != null ? cloudStats.Clone() : new PlayerStats();
            return current.Merge(pending);
        }
    }

    public override void OnNetworkSpawn()
    {
        if (!IsOwner)
        {
            enabled = false;
            return;
        }

        Local = this;
        _ = LoadAsync();
    }

    public override void OnNetworkDespawn()
    {
        if (Local != this)
            return;

        EndMatch();
        _ = SaveAsync();
        Local = null;
    }

    private void Update()
    {
        if (Local != this)
            return;

        RoleManager roles = RoleManager.Instance;

        if (roles != null && roles.IsSpawned)
            lastRole = roles.GetRole(OwnerClientId);

        if (ManagerPuntuacion.Instance != null && ManagerPuntuacion.Instance.IsSpawned)
            lastTeamScore = ManagerPuntuacion.Instance.puntuacion.Value;

        if (match == null && loadFinished && roles != null && roles.IsSpawned && roles.gameStarted.Value)
            StartMatch();

        if (match != null)
        {
            match.AddSeconds(lastRole, Time.deltaTime);
            pending.AddSeconds(lastRole, Time.deltaTime);
            dirty = true;
        }

        if (dirty && !saving && Time.unscaledTime >= nextSaveTime)
            _ = SaveAsync();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && Local == this)
            _ = SaveAsync();
    }

    private void OnApplicationQuit()
    {
        if (Local != this)
            return;

        EndMatch();
        _ = SaveAsync();
    }

    // ====================================
    // PARTIDA
    // ====================================

    private void StartMatch()
    {
        match = new MatchMetrics(lastRole);
        pending.AddMatch(lastRole);
        dirty = true;

        AnalyticsManager.MatchJoined(lastRole, IsServer, Current.matchesPlayed);
    }

    private void EndMatch()
    {
        if (match == null)
            return;

        bool newRecord = lastTeamScore > Current.bestScore;

        pending.bestScore = Mathf.Max(pending.bestScore, lastTeamScore);
        pending.totalScore += lastTeamScore;
        dirty = true;

        AnalyticsManager.MatchSummary(match, lastRole, lastTeamScore, newRecord);
        match = null;
    }

    // ====================================
    // AVISOS DEL SERVIDOR
    // ====================================

    [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
    public void NpcKickedRpc()
    {
        if (match == null)
            return;

        match.NpcsKicked++;
        pending.npcsKicked++;
        dirty = true;
    }

    // Lo llama el propio dueño desde PlayerPunch: golpear a otro jugador
    // no tiene efecto en el juego, solo se cuenta para las estadísticas.
    public void RegisterPlayerKick()
    {
        if (match == null)
            return;

        match.PlayersKicked++;
        pending.playersKicked++;
        dirty = true;
    }

    [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
    public void NpcServedRpc(Vector3 position)
    {
        if (match == null)
            return;

        match.NpcsInteracted++;
        pending.npcsInteracted++;
        dirty = true;

        AnalyticsManager.NpcServed(lastRole, position);
    }

    [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
    public void MissionCompletedRpc(Interactable.InteractionType missionType, Vector3 position)
    {
        if (match == null)
            return;

        match.MissionsCompleted++;
        pending.missionsCompleted++;
        dirty = true;

        AnalyticsManager.MissionCompleted(lastRole, missionType.ToString(), position);
    }

    // ====================================
    // CLOUD SAVE
    // ====================================

    // F5 en el panel: guarda lo pendiente y vuelve a leer la nube.
    public async void Sync()
    {
        if (saving)
            return;

        await SaveAsync();
        await LoadAsync();
    }

    private async Task<bool> LoadAsync()
    {
        Status = "Cargando...";

        var loaded = await CloudSaveManager.LoadStatsAsync();
        loadFinished = true;

        if (!loaded.HasValue)
        {
            Status = "Sin conexión con Cloud Save";
            return false;
        }

        cloudStats = loaded.Value.stats ?? new PlayerStats();
        writeLock = loaded.Value.writeLock;
        Status = "Sincronizado " + DateTime.Now.ToString("HH:mm:ss");
        return true;
    }

    private async Task SaveAsync()
    {
        if (!dirty)
            return;

        if (saving)
        {
            saveAgain = true;
            return;
        }

        saving = true;
        dirty = false;
        nextSaveTime = Time.unscaledTime + autoSaveInterval;

        PlayerStats delta = pending;
        pending = new PlayerStats();
        bool saved = false;

        // Sin datos de la nube no se guarda: escribiríamos encima de lo que haya.
        bool canSave = cloudStats != null || await LoadAsync();

        // Un intento y, si hay conflicto de write lock, se recarga y se reintenta una vez.
        for (int attempt = 0; canSave && attempt < 2 && !saved; attempt++)
        {
            PlayerStats merged = cloudStats.Clone().Merge(delta);
            var (result, newLock) = await CloudSaveManager.SaveStatsAsync(merged, writeLock);

            if (result == CloudSaveManager.SaveResult.Ok)
            {
                cloudStats = merged;
                writeLock = newLock;
                saved = true;
            }
            else if (result == CloudSaveManager.SaveResult.Conflict)
            {
                canSave = await LoadAsync();
            }
            else
            {
                canSave = false;
            }
        }

        if (saved)
        {
            Status = "Guardado " + DateTime.Now.ToString("HH:mm:ss");
        }
        else
        {
            // No se pierde nada: el delta vuelve a pendientes y se reintenta en el siguiente ciclo.
            pending = delta.Merge(pending);
            dirty = true;
            Status = "No se pudo guardar (se reintentará)";
        }

        saving = false;

        if (saveAgain)
        {
            saveAgain = false;
            await SaveAsync();
        }
    }
}
