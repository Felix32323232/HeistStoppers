using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;
using UnityEngine;

// Servicio persistente (singleton) que habla con Cloud Save, como en el ejercicio 9.
// Guarda y carga la clave "playerStats" con write locks (Optimistic Concurrency Control):
// cada guardado manda el write lock de la última lectura y, si otra sesión escribió
// entretanto, Cloud Save rechaza el guardado y PlayerStatsTracker recarga, fusiona y reintenta.
public class CloudSaveManager : MonoBehaviour
{
    public static CloudSaveManager Instance { get; private set; }

    private const string StatsKey = "playerStats";
    private string currentStatsWriteLock = null;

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

    #region SAVE DATA
    public async Task<bool> SaveStatsAsync(PlayerStats stats)
    {
        try
        {
            await UnityServicesInitializer.InitializeAsync();

            var dataToSave = new Dictionary<string, SaveItem>
            {
                { StatsKey, new SaveItem(stats, currentStatsWriteLock) }
            };

            Dictionary<string, string> result = await CloudSaveService.Instance.Data.Player.SaveAsync(dataToSave);
            currentStatsWriteLock = result[StatsKey];

            Debug.Log($"[CloudSave] Estadísticas guardadas. Nuevo writeLock: {currentStatsWriteLock}");
            return true;
        }
        // La web habla de CloudSaveValidationException para el conflicto, pero el SDK 3.x
        // lanza CloudSaveConflictException (HTTP 409) cuando el write lock no coincide.
        catch (CloudSaveConflictException e)
        {
            Debug.LogWarning($"[CloudSave] Conflicto de writeLock: los datos cambiaron en otra sesión. {e.Message}");
        }
        catch (CloudSaveValidationException e)
        {
            Debug.LogWarning($"[CloudSave] Datos no válidos al guardar: {e.Message}");
        }
        catch (CloudSaveRateLimitedException e)
        {
            Debug.LogWarning($"[CloudSave] Límite de peticiones alcanzado. Reintenta en {e.RetryAfter} s.");
        }
        catch (CloudSaveException e)
        {
            Debug.LogError($"[CloudSave] Error al guardar: {e}");
        }
        catch (System.Exception e)
        {
            // Sin conexión o sin sesión iniciada.
            Debug.LogWarning($"[CloudSave] No se pudo guardar: {e.Message}");
        }

        return false;
    }
    #endregion

    #region LOAD DATA
    // Carga la clave y guarda su writeLock. Si el jugador es nuevo, devuelve estadísticas
    // vacías (writeLock null). Si la carga falla devuelve null, no unas vacías:
    // guardar unas vacías encima pisaría lo que haya en la nube.
    public async Task<PlayerStats> LoadStatsAsync()
    {
        try
        {
            await UnityServicesInitializer.InitializeAsync();

            var results = await CloudSaveService.Instance.Data.Player.LoadAsync(
                new HashSet<string> { StatsKey }
            );

            if (results.TryGetValue(StatsKey, out Item item))
            {
                currentStatsWriteLock = item.WriteLock;
                return item.Value.GetAs<PlayerStats>() ?? new PlayerStats();
            }

            currentStatsWriteLock = null;
            return new PlayerStats();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[CloudSave] Error al cargar las estadísticas: {e.Message}");
        }

        return null;
    }
    #endregion
}
