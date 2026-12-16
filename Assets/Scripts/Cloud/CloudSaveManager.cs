using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;
using UnityEngine;

// Único punto de acceso a Cloud Save. Guarda y carga la clave "playerStats"
// usando write locks: cada guardado manda el write lock de la última lectura,
// y si alguien escribió entretanto, Cloud Save lo rechaza con un conflicto.
public static class CloudSaveManager
{
    public const string StatsKey = "playerStats";

    public enum SaveResult
    {
        Ok,
        Conflict,
        Failed
    }

    // Devuelve null si no se pudo cargar (sin conexión, límite de peticiones...).
    // Si el jugador aún no tiene datos, devuelve estadísticas vacías y write lock null.
    public static async Task<(PlayerStats stats, string writeLock)?> LoadStatsAsync()
    {
        try
        {
            await UnityServicesInitializer.InitializeAsync();

            Dictionary<string, Item> data = await CloudSaveService.Instance.Data.Player
                .LoadAsync(new HashSet<string> { StatsKey });

            if (data.TryGetValue(StatsKey, out Item item))
                return (item.Value.GetAs<PlayerStats>(), item.WriteLock);

            return (new PlayerStats(), null);
        }
        catch (Exception e)
        {
            LogError("cargar", e);
            return null;
        }
    }

    // writeLock null = primer guardado (no hay nada que proteger todavía).
    public static async Task<(SaveResult result, string writeLock)> SaveStatsAsync(
        PlayerStats stats,
        string writeLock)
    {
        try
        {
            await UnityServicesInitializer.InitializeAsync();

            Dictionary<string, string> newLocks = await CloudSaveService.Instance.Data.Player
                .SaveAsync(new Dictionary<string, SaveItem>
                {
                    { StatsKey, new SaveItem(stats, writeLock) }
                });

            return (SaveResult.Ok, newLocks[StatsKey]);
        }
        catch (CloudSaveConflictException)
        {
            Debug.LogWarning("[CloudSave] Conflicto de write lock: los datos cambiaron en la nube.");
            return (SaveResult.Conflict, null);
        }
        catch (Exception e)
        {
            LogError("guardar", e);
            return (SaveResult.Failed, null);
        }
    }

    private static void LogError(string action, Exception e)
    {
        switch (e)
        {
            case CloudSaveRateLimitedException rateLimited:
                Debug.LogWarning($"[CloudSave] Demasiadas peticiones al {action}. Reintenta en {rateLimited.RetryAfter} s.");
                break;

            case CloudSaveValidationException validation:
                Debug.LogError($"[CloudSave] Datos no válidos al {action}: {validation.Message}");
                break;

            case CloudSaveException cloudSave:
                Debug.LogWarning($"[CloudSave] Error al {action} ({cloudSave.Reason}): {cloudSave.Message}");
                break;

            default:
                Debug.LogWarning($"[CloudSave] Error al {action}: {e.Message}");
                break;
        }
    }
}
