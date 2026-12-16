using Unity.Netcode;
using UnityEngine;

public class PlayerPunch : NetworkBehaviour
{
    [Header("Golpe")]
    [SerializeField] private float range = 2f;
    [SerializeField] private float knockbackUp = 1f;
    [SerializeField] private LayerMask hitLayers = ~0;

    [Header("Empujón a otros jugadores")]
    [SerializeField] private float playerPushSpeed = 8f;
    [SerializeField] private float playerPushDeceleration = 16f;

    [Header("Punto de golpe")]
    [SerializeField] private Transform punchPoint;

    private YellowRoleAbility yellowAbility;
    private CharacterController characterController;
    private PlayerStatsTracker statsTracker;

    // Empujón recibido. Lo aplica el dueño, que es quien mueve su personaje.
    private Vector3 pushVelocity;

    private void Awake()
    {
        yellowAbility = GetComponent<YellowRoleAbility>();
        characterController = GetComponent<CharacterController>();
        statsTracker = GetComponent<PlayerStatsTracker>();
    }

    private float GetEffectiveRange()
    {
        float bonus = yellowAbility != null ? yellowAbility.GetExtraPunchRange() : 0f;
        return range + bonus;
    }

    private Vector3 GetOrigin()
    {
        // Si no asignas punchPoint, utiliza el centro del jugador.
        return punchPoint != null
            ? punchPoint.position
            : transform.position + Vector3.up;
    }

    private Vector3 GetForward()
    {
        // Dirección horizontal hacia donde mira el personaje.
        Vector3 forward = transform.forward;
        forward.y = 0f;
        return forward.normalized;
    }

    private void Update()
    {
        if (!IsOwner)
            return;

        ApplyPush();

        if (Input.GetMouseButtonDown(0))
            Punch();
    }

    private void Punch()
    {
        if (!Physics.Raycast(
            GetOrigin(),
            GetForward(),
            out RaycastHit hit,
            GetEffectiveRange(),
            hitLayers,
            QueryTriggerInteraction.Ignore))
        {
            return;
        }

        NPCKnockback npc = hit.collider.GetComponentInParent<NPCKnockback>();

        if (npc != null)
        {
            if (npc.NetworkObject.IsSpawned)
                HitNPCServerRpc(new NetworkObjectReference(npc.NetworkObject));

            return;
        }

        PlayerPunch player = hit.collider.GetComponentInParent<PlayerPunch>();

        if (player != null && player != this && player.IsSpawned)
            HitPlayerServerRpc(new NetworkObjectReference(player.NetworkObject));
    }

    // Validar distancia y dirección también en el servidor.
    private bool CanHit(Vector3 targetPosition, float tolerance)
    {
        Vector3 difference = targetPosition - GetOrigin();

        if (difference.magnitude > GetEffectiveRange() + tolerance)
            return false;

        return Vector3.Dot(GetForward(), difference.normalized) >= 0.3f;
    }

    [ServerRpc]
    private void HitNPCServerRpc(NetworkObjectReference npcReference)
    {
        if (!npcReference.TryGet(out NetworkObject npcObject))
            return;

        NPCKnockback npc = npcObject.GetComponent<NPCKnockback>();

        if (npc == null || !CanHit(npcObject.transform.position, 0.5f))
            return;

        npc.ReceiveHit(GetForward() + Vector3.up * knockbackUp);

        if (statsTracker != null)
            statsTracker.NpcKickedRpc();
    }

    [ServerRpc]
    private void HitPlayerServerRpc(NetworkObjectReference playerReference)
    {
        if (!playerReference.TryGet(out NetworkObject playerObject))
            return;

        PlayerPunch target = playerObject.GetComponent<PlayerPunch>();

        // Los dos jugadores se mueven en sus clientes: margen extra por la latencia.
        if (target == null || target == this ||
            !CanHit(playerObject.transform.position + Vector3.up, 1f))
        {
            return;
        }

        target.ReceivePushRpc(GetForward());

        if (statsTracker != null)
            statsTracker.PlayerKickedRpc();
    }

    // El movimiento del jugador lo controla su dueño, así que el empujón se aplica allí.
    [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
    private void ReceivePushRpc(Vector3 direction)
    {
        direction.y = 0f;
        pushVelocity = direction.normalized * playerPushSpeed;
    }

    private void ApplyPush()
    {
        if (pushVelocity.sqrMagnitude < 0.01f)
            return;

        if (characterController != null && characterController.enabled)
            characterController.Move(pushVelocity * Time.deltaTime);

        pushVelocity = Vector3.MoveTowards(
            pushVelocity,
            Vector3.zero,
            playerPushDeceleration * Time.deltaTime);
    }
}
