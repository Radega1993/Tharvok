using System;
using System.Threading.Tasks;
using MCPForUnity.Editor.Services;
using UnityEditor;
using UnityEngine;

namespace Umbral.EditorTools
{
    static class UmbralMcpConnect
    {
        const string StartedKey = "Umbral.Mcp.ConnectStarted";

        public static void Queue()
        {
            if (SessionState.GetBool(StartedKey, false))
                return;
            SessionState.SetBool(StartedKey, true);
            EditorPrefs.SetBool("MCPForUnity.UseHttpTransport", true);
            EditorPrefs.SetBool("MCPForUnity.AutoStartOnLoad", true);
            EditorPrefs.SetBool("MCPForUnity.HttpServerLaunchConfirmed", true);
            _ = ConnectAsync();
        }

        static async Task ConnectAsync()
        {
            try
            {
                var server = MCPServiceLocator.Server;
                if (!server.IsLocalHttpServerReachable())
                {
                    bool started = server.StartLocalHttpServer(quiet: true);
                    if (!started)
                    {
                        Debug.LogWarning("[Umbral] MCP HTTP server did not start. Unity tools stay unavailable until the MCP window can launch it.");
                        return;
                    }
                }

                double start = EditorApplication.timeSinceStartup;
                while (!server.IsLocalHttpServerReachable() && EditorApplication.timeSinceStartup - start < 120d)
                    await Task.Delay(500);

                if (!server.IsLocalHttpServerReachable())
                {
                    server.LogLocalHttpServerLaunchFailure();
                    return;
                }

                bool connected = await MCPServiceLocator.Bridge.StartAsync();
                Debug.Log(connected
                    ? "[Umbral] MCP bridge connected on http://127.0.0.1:8080/mcp."
                    : "[Umbral] MCP HTTP server is up but the Unity bridge did not connect.");
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Umbral] MCP connect failed: " + exception.Message);
            }
        }
    }
}
