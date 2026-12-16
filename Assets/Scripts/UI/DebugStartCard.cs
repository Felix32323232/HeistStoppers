using Unity.Netcode;
using UnityEngine;

// Tarjeta de debug a la derecha de "Elige tu rol": deja al host empezar la partida estando solo.
// HeistUISkin solo la crea en el editor y en builds de desarrollo.
[RequireComponent(typeof(CanvasGroup))]
public class DebugStartCard : MonoBehaviour
{
    private CanvasGroup group;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
    }

    private void LateUpdate()
    {
        NetworkManager network = NetworkManager.Singleton;
        bool show = network != null && network.IsServer;

        group.alpha = show ? 1f : 0f;
        group.interactable = show;
        group.blocksRaycasts = show;
    }

    public void EmpezarSolo()
    {
        RoleManager roles = RoleManager.Instance;
        NetworkManager network = NetworkManager.Singleton;

        if (roles == null || !roles.IsSpawned || network == null || !network.IsServer)
            return;

        // Sin rol todavía: coge el primero libre.
        if (roles.GetRole(network.LocalClientId) == RoleManager.Role.None)
        {
            for (int i = 1; i <= 4; i++)
            {
                if (roles.IsRoleAvailable((RoleManager.Role)i))
                {
                    roles.SelectRole((RoleManager.Role)i);
                    break;
                }
            }
        }

        // El mismo camino que pulsar Espacio; LobbyManager deja abrir la puerta sin esperar a nadie.
        roles.SetReady(true);

        if (LobbyManager.Instance != null)
            LobbyManager.Instance.EmpezarSoloDebugServerRpc();
    }
}
