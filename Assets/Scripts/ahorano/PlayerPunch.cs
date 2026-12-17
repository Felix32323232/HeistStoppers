using Unity.Netcode;
using UnityEngine;

public class PlayerPunch : NetworkBehaviour
{
    [Header("Golpe")]
    [SerializeField] private float range = 2f;
    [SerializeField] private float knockbackUp = 1f;
    [SerializeField] private LayerMask hitLayers = ~0;

    [Header("Punto de golpe")]
    [SerializeField] private Transform punchPoint;

    private YellowRoleAbility yellowAbility;
    private PlayerStatsTracker statsTracker;

    private void Awake()
    {
        yellowAbility = GetComponent<YellowRoleAbility>();
        statsTracker = GetComponent<PlayerStatsTracker>();
    }

    private float GetEffectiveRange()
    {
        // La habilidad amarilla esta en la escena, no en el jugador, asi que se usa la de la escena.
        YellowRoleAbility yellow = yellowAbility != null ? yellowAbility : YellowRoleAbility.Instance;
        float bonus = yellow != null ? yellow.GetExtraPunchRange(OwnerClientId) : 0f;
        return range + bonus;
    }

    private void Update()
    {
        if (!IsOwner)
            return;

        if (Input.GetMouseButtonDown(0))
            Punch();
    }

    private void Punch()
    {
        // Si no asignas punchPoint, utiliza el centro del jugador.
        Vector3 origin = punchPoint != null
            ? punchPoint.position
            : transform.position + Vector3.up;

        // Dirección horizontal hacia donde mira el personaje.
        Vector3 direction = transform.forward;
        direction.y = 0f;
        direction.Normalize();

        float effectiveRange = GetEffectiveRange();

        if (Physics.Raycast(
            origin,
            direction,
            out RaycastHit hit,
            effectiveRange,
            hitLayers,
            QueryTriggerInteraction.Ignore))
        {
            // Solo estadisticas: golpear a otro jugador sigue sin tener efecto en el juego.
            PlayerPunch otherPlayer =
                hit.collider.GetComponentInParent<PlayerPunch>();

            if (otherPlayer != null && otherPlayer != this && statsTracker != null)
                statsTracker.RegisterPlayerKick();

            NPCKnockback npc =
                hit.collider.GetComponentInParent<NPCKnockback>();

            if (npc == null || !npc.NetworkObject.IsSpawned)
                return;

            HitNPCServerRpc(
                new NetworkObjectReference(npc.NetworkObject)
            );
        }
    }

    [ServerRpc]
    private void HitNPCServerRpc(
        NetworkObjectReference npcReference)
    {
        if (!npcReference.TryGet(out NetworkObject npcObject))
            return;

        NPCKnockback npc =
            npcObject.GetComponent<NPCKnockback>();

        if (npc == null)
            return;

        Vector3 origin = punchPoint != null
            ? punchPoint.position
            : transform.position + Vector3.up;

        Vector3 difference =
            npcObject.transform.position - origin;

        float effectiveRange = GetEffectiveRange();

        // Validar distancia y dirección también en el servidor.
        if (difference.magnitude > effectiveRange + 0.5f)
            return;

        Vector3 forward = transform.forward;
        forward.y = 0f;
        forward.Normalize();

        Vector3 toNpc = difference.normalized;

        if (Vector3.Dot(forward, toNpc) < 0.3f)
            return;

        npc.ReceiveHit(forward + Vector3.up * knockbackUp);

        if (statsTracker != null)
            statsTracker.NpcKickedRpc();
    }
}