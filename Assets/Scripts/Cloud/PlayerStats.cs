using System;
using UnityEngine;

// Datos del jugador que se guardan en Cloud Save (clave "playerStats").
// Campos públicos para que se serialicen a JSON tal cual.
[Serializable]
public class PlayerStats
{
    // Partidas jugadas: total y según el rol con el que empezó cada una.
    public int matchesPlayed;
    public int matchesRed;
    public int matchesBlue;
    public int matchesGreen;
    public int matchesYellow;

    public int npcsKicked;
    public int playersKicked;

    // Récord: mejor puntuación de equipo al acabar una partida.
    public int bestScore;
    // Puntos históricos: suma de la puntuación final de todas las partidas.
    public int totalScore;

    // Tiempo jugado en segundos: total y por rol.
    public float secondsPlayed;
    public float secondsRed;
    public float secondsBlue;
    public float secondsGreen;
    public float secondsYellow;

    public int npcsInteracted;
    public int missionsCompleted;

    public PlayerStats Clone()
    {
        return (PlayerStats)MemberwiseClone();
    }

    // Suma un delta (lo jugado desde el último guardado) sobre estos datos.
    // Así, si otro dispositivo guardó antes (conflicto de write lock),
    // se recargan sus datos y se vuelve a aplicar el delta sin perder nada.
    // El récord no se suma: se queda el mayor.
    public PlayerStats Merge(PlayerStats delta)
    {
        matchesPlayed += delta.matchesPlayed;
        matchesRed += delta.matchesRed;
        matchesBlue += delta.matchesBlue;
        matchesGreen += delta.matchesGreen;
        matchesYellow += delta.matchesYellow;

        npcsKicked += delta.npcsKicked;
        playersKicked += delta.playersKicked;

        bestScore = Mathf.Max(bestScore, delta.bestScore);
        totalScore += delta.totalScore;

        secondsPlayed += delta.secondsPlayed;
        secondsRed += delta.secondsRed;
        secondsBlue += delta.secondsBlue;
        secondsGreen += delta.secondsGreen;
        secondsYellow += delta.secondsYellow;

        npcsInteracted += delta.npcsInteracted;
        missionsCompleted += delta.missionsCompleted;

        return this;
    }

    public void AddMatch(RoleManager.Role role)
    {
        matchesPlayed++;

        switch (role)
        {
            case RoleManager.Role.Red: matchesRed++; break;
            case RoleManager.Role.Blue: matchesBlue++; break;
            case RoleManager.Role.Green: matchesGreen++; break;
            case RoleManager.Role.Yellow: matchesYellow++; break;
        }
    }

    public void AddSeconds(RoleManager.Role role, float seconds)
    {
        secondsPlayed += seconds;

        switch (role)
        {
            case RoleManager.Role.Red: secondsRed += seconds; break;
            case RoleManager.Role.Blue: secondsBlue += seconds; break;
            case RoleManager.Role.Green: secondsGreen += seconds; break;
            case RoleManager.Role.Yellow: secondsYellow += seconds; break;
        }
    }
}
