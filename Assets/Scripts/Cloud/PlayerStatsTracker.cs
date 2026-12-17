using System;
using System.Collections;
using System.Threading.Tasks;
using Unity.Netcode;
using UnityEngine;

// Estadísticas del jugador local, como el PlayerInventory del ejercicio 9.
// Solo trabaja el dueño (IsOwner): CloudSaveService.Instance.Data.Player guarda los datos del
// jugador con sesión en esta máquina, así que el host no debe guardar por los demás.
// Carga sus datos al aparecer y los guarda con el patrón Dirty Flag: cada cambio marca isDirty
// y una corrutina guarda cada 30 s; también al acabar la partida, al pausar y al salir.
// El servidor le avisa con RPCs (SendTo.Owner) de lo que valida.
public class PlayerStatsTracker : NetworkBehaviour
{
    public static PlayerStatsTracker Local { get; private set; }

    public string Status { get; private set; } = "Cargando...";
    public bool InMatch => match != null;

    // Últimos datos confirmados en la nube (su writeLock lo guarda CloudSaveManager).
    private PlayerStats cloudStats;
    // Lo jugado desde el último guardado correcto.
    private PlayerStats pending = new PlayerStats();

    private bool loadFinished;
    private bool isDirty = false;
    private bool isSaving = false;
    private bool saveAgain;
    private readonly float saveInterval = 30.0f;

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
        // Solo el dueño gestiona su propio Cloud Save.
        if (!IsOwner)
        {
            enabled = false;
            return;
        }

        Local = this;

        // 1. Cargar lo guardado en la nube.
        _ = LoadAsync();

        // 2. Guardado automático (Dirty Flag).
        StartCoroutine(SaveStatsCoroutine());
    }

    public override void OnNetworkDespawn()
    {
        if (Local != this)
            return;

        EndMatch();
        _ = FlushStatsSaveAsync();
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

        // El tiempo se acumula en memoria; solo se marca como pendiente de guardar.
        if (match != null)
        {
            match.AddSeconds(lastRole, Time.deltaTime);
            pending.AddSeconds(lastRole, Time.deltaTime);
            isDirty = true;
        }
    }

    private IEnumerator SaveStatsCoroutine()
    {
        WaitForSeconds wait = new WaitForSeconds(saveInterval);

        while (true)
        {
            yield return wait;

            if (isDirty && !isSaving)
                _ = FlushStatsSaveAsync(); // Se descarta la Task a propósito
        }
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus && Local == this && isDirty)
            _ = FlushStatsSaveAsync();
    }

    private void OnApplicationQuit()
    {
        if (Local != this)
            return;

        EndMatch();
        _ = FlushStatsSaveAsync();
    }

    // ====================================
    // PARTIDA
    // ====================================

    private void StartMatch()
    {
        match = new MatchMetrics(lastRole);
        pending.AddMatch(lastRole);
        isDirty = true;

        if (AnalyticsManager.Instance != null)
            AnalyticsManager.Instance.RecordMatchJoined(lastRole, IsServer, Current.matchesPlayed);
    }

    private void EndMatch()
    {
        if (match == null)
            return;

        bool newRecord = lastTeamScore > Current.bestScore;

        pending.bestScore = Mathf.Max(pending.bestScore, lastTeamScore);
        pending.totalScore += lastTeamScore;
        isDirty = true;

        if (AnalyticsManager.Instance != null)
            AnalyticsManager.Instance.RecordMatchSummary(match, lastRole, lastTeamScore, newRecord);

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
        isDirty = true;
    }

    // Lo llama el propio dueño desde PlayerPunch: golpear a otro jugador
    // no tiene efecto en el juego, solo se cuenta para las estadísticas.
    public void RegisterPlayerKick()
    {
        if (match == null)
            return;

        match.PlayersKicked++;
        pending.playersKicked++;
        isDirty = true;
    }

    [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
    public void NpcServedRpc(Vector3 position)
    {
        if (match == null)
            return;

        match.NpcsInteracted++;
        pending.npcsInteracted++;
        isDirty = true;

        if (AnalyticsManager.Instance != null)
            AnalyticsManager.Instance.RecordNpcServed(lastRole, position);
    }

    [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
    public void MissionCompletedRpc(Interactable.InteractionType missionType, Vector3 position)
    {
        if (match == null)
            return;

        match.MissionsCompleted++;
        pending.missionsCompleted++;
        isDirty = true;

        if (AnalyticsManager.Instance != null)
            AnalyticsManager.Instance.RecordMissionCompleted(lastRole, missionType.ToString(), position);
    }

    // ====================================
    // CLOUD SAVE
    // ====================================

    // F5 en el panel: guarda lo pendiente y vuelve a leer la nube.
    public async void Sync()
    {
        if (isSaving)
            return;

        await FlushStatsSaveAsync();
        await LoadAsync();
    }

    private async Task<bool> LoadAsync()
    {
        if (CloudSaveManager.Instance == null)
        {
            loadFinished = true;
            Status = "Cloud Save no disponible";
            return false;
        }

        Status = "Cargando...";

        PlayerStats loaded = await CloudSaveManager.Instance.LoadStatsAsync();
        loadFinished = true;

        if (loaded == null)
        {
            Status = "Sin conexión con Cloud Save";
            return false;
        }

        cloudStats = loaded;
        Status = "Sincronizado " + DateTime.Now.ToString("HH:mm:ss");
        return true;
    }

    private async Task FlushStatsSaveAsync()
    {
        if (!isDirty || CloudSaveManager.Instance == null)
            return;

        // Ya hay un guardado en vuelo: se repite al terminar para no perder lo último
        // (fin de partida o salir del juego).
        if (isSaving)
        {
            saveAgain = true;
            return;
        }

        isSaving = true;
        isDirty = false;

        PlayerStats delta = pending;
        pending = new PlayerStats();
        bool success = false;

        // Sin datos de la nube no se guarda: escribiríamos encima de lo que haya.
        bool canSave = cloudStats != null || await LoadAsync();

        // Read-Merge-Write: si el guardado falla (por ejemplo, otra sesión cambió el writeLock),
        // se recarga la nube, se vuelve a fusionar lo pendiente y se reintenta una vez.
        for (int attempt = 0; attempt < 2 && canSave && !success; attempt++)
        {
            PlayerStats merged = cloudStats.Clone().Merge(delta);
            success = await CloudSaveManager.Instance.SaveStatsAsync(merged);

            if (success)
                cloudStats = merged;
            else if (attempt == 0)
                canSave = await LoadAsync();
        }

        if (success)
        {
            Status = "Guardado " + DateTime.Now.ToString("HH:mm:ss");
        }
        else
        {
            // En caso de error no se pierde nada: vuelve a pendientes y se intenta en el siguiente ciclo.
            pending = delta.Merge(pending);
            isDirty = true;
            Status = "No se pudo guardar (se reintentará)";
        }

        isSaving = false;

        if (saveAgain)
        {
            saveAgain = false;
            await FlushStatsSaveAsync();
        }
    }
}
