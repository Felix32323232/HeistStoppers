using System;
using System.Text;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;

// Inicializa Unity Services y hace el login anónimo UNA sola vez.
// Relay, Cloud Save y Analytics esperan a la misma tarea.
public static class UnityServicesInitializer
{
    private static Task initTask;

    public static bool IsReady =>
        UnityServices.State == ServicesInitializationState.Initialized &&
        AuthenticationService.Instance.IsSignedIn;

    public static string PlayerId =>
        IsReady ? AuthenticationService.Instance.PlayerId : null;

    public static Task InitializeAsync()
    {
        // Si falló (por ejemplo, sin conexión), la siguiente llamada lo reintenta.
        if (initTask == null || initTask.IsFaulted || initTask.IsCanceled)
            initTask = InitializeInternalAsync();

        return initTask;
    }

    private static async Task InitializeInternalAsync()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            var options = new InitializationOptions();
            string profile = GetProfile();

            if (!string.IsNullOrEmpty(profile))
                options.SetProfile(profile);

            await UnityServices.InitializeAsync(options);
        }

        if (!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();

        Debug.Log("[Services] Sesión iniciada. PlayerId: " + AuthenticationService.Instance.PlayerId);
    }

    // Cada jugador de Multiplayer Play Mode, o cada build lanzada con "-profile Nombre",
    // necesita su propio perfil: si no, todos comparten la misma cuenta anónima
    // y se pisan las estadísticas en Cloud Save.
    private static string GetProfile()
    {
        string[] args = Environment.GetCommandLineArgs();

        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-profile")
                return Sanitize(args[i + 1]);
        }

#if UNITY_EDITOR
        // Los jugadores virtuales de MPPM se ejecutan desde Library/VP/<id>/.
        const string vpFolder = "/Library/VP/";
        string path = Application.dataPath.Replace('\\', '/');
        int index = path.IndexOf(vpFolder, StringComparison.Ordinal);

        if (index >= 0)
            return Sanitize(path.Substring(index + vpFolder.Length).Split('/')[0]);
#endif

        return null;
    }

    // Un perfil solo admite letras, números, '-' y '_', hasta 30 caracteres.
    private static string Sanitize(string profile)
    {
        var builder = new StringBuilder();

        foreach (char c in profile)
        {
            if (builder.Length == 30)
                break;

            if (char.IsLetterOrDigit(c) || c == '-' || c == '_')
                builder.Append(c);
        }

        return builder.ToString();
    }
}
