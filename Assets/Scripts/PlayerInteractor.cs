using Unity.Netcode;
using UnityEngine;

public class PlayerInteractor : NetworkBehaviour
{
    [SerializeField] KeyCode interactKey = KeyCode.E;
    [SerializeField] Camera cam;

    InteractionUI ui;
    Interactable current;
    Collider currentCollider;
    float held;
    bool completed;
    float needleAngle, zoneStart, zoneDeg;
    bool skillCheckActive;
    int successes;
    float nextAttemptTime;
    float mashProgress;
    bool hasTarget;

    public override void OnNetworkSpawn()
    {
        if (!IsOwner)
        {
            enabled = false;
            return;
        }

        ui = InteractionUI.Instance;
        ui.Hide();
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner && ui != null) ui.Hide();
    }


    void OnTriggerEnter(Collider other)
    {
        Debug.Log("TRIGGER DETECTADO: " + other.name);

        if (!IsOwner)
        {
            Debug.LogWarning("NO SOY EL OWNER");
            return;
        }

        if (ui == null)
        {
            Debug.LogError("INTERACTION UI ES NULL");
            return;
        }

        if (!other.TryGetComponent(out Interactable i))
        {
            Debug.LogWarning("NO TIENE INTERACTABLE");
            return;
        }

        Debug.Log(
            "ID ASIGNADO: " + i.taskId.Value +
            " | MI ID: " + NetworkManager.Singleton.LocalClientId
        );

        if (RoleManager.Instance == null)
            return;

        ulong localId = NetworkManager.Singleton.LocalClientId;

        RoleManager.Role myRole =
            RoleManager.Instance.GetRole(localId);

        if (!RoleManager.Instance.IsPlayerReady(localId))
            return;

        // Un NPC no atendible tiene el componente desactivado; además cada tipo
        // de Interactable decide qué roles lo pueden usar (pool: taskId, NPC: allowedRoles).
        if (!i.isActiveAndEnabled || !i.CanBeUsedBy(myRole))
            return;

        Debug.Log("TAREA DETECTADA CORRECTAMENTE");

        current = i;
        currentCollider = other;
        hasTarget = true;
        ResetHold();
        ui.Show(i.prompt);
    }


    void ClearCurrent()
    {
        current = null;
        currentCollider = null;
        hasTarget = false;
        ResetHold();
        if (ui != null) ui.Hide();
    }

    void OnTriggerExit(Collider other)
    {
        if (!IsOwner || ui == null) return;
        // Solo se suelta al salir del collider con el que se entró
        // (un NPC tiene cuerpo + zona de interacción y no queremos perderlo al salir del cuerpo).
        if (current != null && other == currentCollider)
            ClearCurrent();
    }

    void Update()
    {
        if (hasTarget && (current == null || !current.isActiveAndEnabled))
        {
            ClearCurrent();
            return;
        }
        if (current == null) return;

        switch (current.type)
        {
            case Interactable.InteractionType.Hold: UpdateHold(); break;
            case Interactable.InteractionType.SkillCheck: UpdateSkillCheck(); break;
            case Interactable.InteractionType.Mash: UpdateMash(); break;
        }
    }

    void Complete()
    {
        InteractuarServerRpc(current.GetComponent<NetworkObject>());
        ClearCurrent();
    }

    void UpdateHold()
    {
        // La habilidad azul esta en la escena, no en el jugador: GetComponent no la encontraba y la pasiva no hacia nada.
        BlueRoleAbility blue = BlueRoleAbility.Instance;
        float mult = blue != null ? blue.GetTaskSpeedMultiplier() : 1f;

        if (Input.GetKey(interactKey))
        {
            held += Time.deltaTime * mult;
            if (held >= current.holdTime) { Complete(); return; }
        }
        else held = 0f;

        ui.SetFill(Mathf.Clamp01(held / current.holdTime));
    }

    void UpdateMash()
    {
        if (Input.GetKeyDown(interactKey))
            mashProgress += 3f / current.mashPresses;

        mashProgress = Mathf.Clamp01(mashProgress - current.mashDecayPerSecond * Time.deltaTime);
        ui.SetFill(mashProgress);

        if (mashProgress >= 1f) Complete();
    }

    void UpdateSkillCheck()
    {
        if (!skillCheckActive)
        {
            if (Time.time >= nextAttemptTime && Input.GetKeyDown(interactKey))
                StartSkillCheck();
            return;
        }

        needleAngle += 360f / current.skillCheckRotationTime * Time.deltaTime;
        ui.SetNeedle(needleAngle);

        bool pressed = Input.GetKeyDown(interactKey);
        if (!pressed) return;

        bool hit = pressed && needleAngle >= zoneStart && needleAngle <= zoneStart + zoneDeg;
        EndSkillCheck();

        if (hit)
        {
            successes++;
            if (successes >= current.skillChecksRequired) { Complete(); return; }
            StartSkillCheck();   // siguiente check de la serie
        }
        else
        {
            successes = 0;
            nextAttemptTime = Time.time + current.failCooldown;
        }
    }

    void StartSkillCheck()
    {
        skillCheckActive = true;
        needleAngle = 0f;
        zoneDeg = current.skillCheckZoneSize * 360f;
        // empieza lejos de la aguja y sin cruzar el 0 para evitar el wrap
        zoneStart = Random.Range(60f, 360f - zoneDeg - 10f);
        ui.ShowSkillCheck(zoneStart, current.skillCheckZoneSize);
    }

    void EndSkillCheck()
    {
        skillCheckActive = false;
        ui.HideSkillCheck();
    }

    void ResetHold()
    {
        held = 0f;
        mashProgress = 0f;
        successes = 0;
        skillCheckActive = false;
        if (ui != null)
        {
            ui.SetFill(0f);
            ui.HideSkillCheck();
        }
    }


    [ServerRpc]
    private void InteractuarServerRpc(
        NetworkObjectReference interactableReference,
        ServerRpcParams serverRpcParams = default)
    {
        if (RoleManager.Instance == null)
            return;

        ulong clientId =
            serverRpcParams.Receive.SenderClientId;

        RoleManager.Role playerRole =
            RoleManager.Instance.GetRole(clientId);

        if (playerRole == RoleManager.Role.None ||
            !RoleManager.Instance.IsPlayerReady(clientId))
            return;

        if (interactableReference.TryGet(
            out NetworkObject netObj) &&
            netObj.TryGetComponent(out Interactable task))
        {
            if (!task.CanBeUsedBy(playerRole))
                return;

            // La tarea puede despawnearse al completarse: guardamos antes su posición.
            Vector3 position = task.transform.position;

            if (task.InteractuarNet() &&
                TryGetComponent(out PlayerStatsTracker stats))
            {
                // Avisamos al dueño de este jugador para sus estadísticas.
                if (task is NPCInteractable)
                    stats.NpcServedRpc(position);
                else
                    stats.MissionCompletedRpc(task.type, position);
            }
        }
    }


}