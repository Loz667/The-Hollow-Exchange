using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HollowExchange.EditorTools
{
    /// <summary>
    /// Lets tools outside Unity (such as Claude Code) run the project's menu items while the editor is open.
    ///
    /// Write Logs/EditorCommand.request with one menu path per line (for example
    /// "Hollow Exchange/Phase 12/Generate Seed Content"). Within a second or two the editor deletes it, refreshes
    /// assets, waits for compilation, runs each menu item in order and writes Logs/EditorCommand.status:
    /// "state: Done" with one line per item (ok, not found, or the errors it logged), or "state: CompileFailed".
    /// Nothing runs in Play mode (state: Waiting).
    /// </summary>
    [InitializeOnLoad]
    public static class EditorCommandTrigger
    {
        public const string RequestFileName = "EditorCommand.request";
        public const string StatusFileName = "EditorCommand.status";

        const string PendingKey = "HollowExchange.EditorCommandTrigger.Pending";
        const string CommandsKey = "HollowExchange.EditorCommandTrigger.Commands";
        const string RefreshedAtKey = "HollowExchange.EditorCommandTrigger.RefreshedAt";
        const double PollSeconds = 1.0;
        const double SettleSeconds = 2.0;

        static double nextPoll;

        static EditorCommandTrigger()
        {
            EditorApplication.update += Poll;
        }

        static string LogsPath => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs");
        static string RequestPath => Path.Combine(LogsPath, RequestFileName);
        static string StatusPath => Path.Combine(LogsPath, StatusFileName);

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + PollSeconds;

            if (File.Exists(RequestPath))
            {
                string commands;
                try
                {
                    commands = File.ReadAllText(RequestPath);
                    File.Delete(RequestPath);
                }
                catch (IOException) { return; }
                catch (UnauthorizedAccessException) { return; }

                SessionState.SetBool(PendingKey, true);
                SessionState.SetString(CommandsKey, commands);
                SessionState.SetFloat(RefreshedAtKey, (float)EditorApplication.timeSinceStartup);
                WriteStatus("Refreshing", string.Empty);
                AssetDatabase.Refresh();
                return;
            }

            if (SessionState.GetBool(PendingKey, false)) Continue();
        }

        static void Continue()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                WriteStatus("Waiting", "Exit Play mode to run the commands.");
                return;
            }
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (EditorApplication.timeSinceStartup - SessionState.GetFloat(RefreshedAtKey, 0f) < SettleSeconds) return;

            SessionState.SetBool(PendingKey, false);
            if (EditorUtility.scriptCompilationFailed)
            {
                WriteStatus("CompileFailed", "Fix the compile errors and request again.");
                return;
            }

            var report = new StringBuilder();
            foreach (var raw in SessionState.GetString(CommandsKey, string.Empty).Split('\n'))
            {
                string path = raw.Trim();
                if (path.Length == 0) continue;
                report.AppendLine(path + ": " + Run(path));
            }
            WriteStatus("Done", report.ToString());
        }

        static string Run(string menuPath)
        {
            var errors = new List<string>();
            void Capture(string message, string stack, LogType type)
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(message);
            }

            Application.logMessageReceived += Capture;
            bool found;
            try
            {
                found = EditorApplication.ExecuteMenuItem(menuPath);
            }
            catch (Exception exception)
            {
                errors.Add(exception.Message);
                found = true;
            }
            finally
            {
                Application.logMessageReceived -= Capture;
            }

            if (!found) return "not found";
            return errors.Count == 0 ? "ok" : "errors: " + string.Join(" | ", errors);
        }

        static void WriteStatus(string state, string detail)
        {
            Directory.CreateDirectory(LogsPath);
            string stamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
            File.WriteAllText(StatusPath, "updated: " + stamp + Environment.NewLine + "state: " + state + Environment.NewLine + detail);
        }
    }
}
