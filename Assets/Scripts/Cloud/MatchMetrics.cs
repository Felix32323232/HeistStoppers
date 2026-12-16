// Acumulador local de la partida en curso. No se envía nada por cada acción:
// al acabar la partida se manda un único evento MatchSummary con los totales.
public class MatchMetrics
{
    public RoleManager.Role StartRole;
    public float MatchSeconds;

    // Índice = (int)RoleManager.Role (0 = sin rol).
    public readonly float[] SecondsByRole = new float[5];

    public int NpcsKicked;
    public int PlayersKicked;
    public int NpcsInteracted;
    public int MissionsCompleted;

    public MatchMetrics(RoleManager.Role startRole)
    {
        StartRole = startRole;
    }

    public void AddSeconds(RoleManager.Role role, float seconds)
    {
        MatchSeconds += seconds;
        SecondsByRole[(int)role] += seconds;
    }
}
