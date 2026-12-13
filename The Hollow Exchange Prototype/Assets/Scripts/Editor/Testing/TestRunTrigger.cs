using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace HollowExchange.EditorTools
{
    /// <summary>
    /// Lets tools outside Unity (such as Claude Code) compile and test the project while the editor is open.
    ///
    /// Create the file Logs/RunTests.request in the project folder (its contents are ignored). Within a second or two
    /// the editor deletes it, refreshes assets, waits for compilation, runs every EditMode test and writes:
    ///   Logs/TestRun.status   - progress; "state: Done" or "state: CompileFailed" means it has finished
    ///   Logs/TestResults.xml  - the Test Runner results (same format as the Test Runner's export)
    ///   Logs/CompileErrors.txt - only when compilation failed
    /// Logs/ is ignored by git. The menu item Hollow Exchange > Tests > Run EditMode Tests (Automation) does the same.
    /// </summary>
    [InitializeOnLoad]
    public static class TestRunTrigger
    {
        public const string RequestFileName = "RunTests.request";
        public const string StatusFileName = "TestRun.status";
        public const string ResultsFileName = "TestResults.xml";
        public const string CompileErrorsFileName = "CompileErrors.txt";

        // SessionState survives the domain reload that follows a successful compile.
        const string PendingKey = "HollowExchange.TestRunTrigger.Pending";
        const string RequestedAtKey = "HollowExchange.TestRunTrigger.RequestedAt";
        const string RefreshedAtKey = "HollowExchange.TestRunTrigger.RefreshedAt";

        const double PollSeconds = 1.0;
        const double SettleSeconds = 2.0;

        static readonly List<string> compileErrors = new List<string>();
        static double nextPoll;
        static bool running;
        static string lastStatus = string.Empty;

        static TestRunTrigger()
        {
            EditorApplication.update += Poll;
            CompilationPipeline.compilationStarted += context => compileErrors.Clear();
            CompilationPipeline.assemblyCompilationFinished += OnAssemblyCompiled;
        }

        static string LogsPath => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs");
        static string RequestPath => Path.Combine(LogsPath, RequestFileName);
        static string StatusPath => Path.Combine(LogsPath, StatusFileName);
        static string ResultsPath => Path.Combine(LogsPath, ResultsFileName);
        static string CompileErrorsPath => Path.Combine(LogsPath, CompileErrorsFileName);

        [MenuItem("Hollow Exchange/Tests/Run EditMode Tests (Automation)")]
        static void RequestFromMenu()
        {
            Directory.CreateDirectory(LogsPath);
            File.WriteAllText(RequestPath, "menu");
            Debug.Log("[TestRunTrigger] Test run requested. Results go to " + ResultsPath);
        }

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + PollSeconds;

            if (running) return;

            if (File.Exists(RequestPath))
            {
                // If the request cannot be removed yet, try again on the next poll rather than running twice.
                if (TryDelete(RequestPath)) BeginRequest();
                return;
            }

            if (SessionState.GetBool(PendingKey, false)) Continue();
        }

        static void BeginRequest()
        {
            SessionState.SetBool(PendingKey, true);
            SessionState.SetString(RequestedAtKey, Now());
            SessionState.SetFloat(RefreshedAtKey, (float)EditorApplication.timeSinceStartup);

            TryDelete(ResultsPath);
            TryDelete(CompileErrorsPath);
            WriteStatus("Refreshing", null, null);

            AssetDatabase.Refresh();
        }

        static void Continue()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                WriteStatus("Waiting", "Exit Play mode to run the tests.", null);
                return;
            }

            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                WriteStatus("Compiling", null, null);
                return;
            }

            // Give the asset refresh a moment to start compilation before deciding nothing changed.
            float refreshedAt = SessionState.GetFloat(RefreshedAtKey, 0f);
            if (EditorApplication.timeSinceStartup - refreshedAt < SettleSeconds) return;

            SessionState.SetBool(PendingKey, false);

            if (EditorUtility.scriptCompilationFailed)
            {
                WriteCompileErrors();
                WriteStatus("CompileFailed", "Fix the errors in " + CompileErrorsFileName + " (or the Console) and request again.", null);
                return;
            }

            RunTests();
        }

        static void RunTests()
        {
            running = true;
            WriteStatus("Running", null, null);

            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(new RunCallbacks(api));
            api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode }));
        }

        static void OnRunFinished(TestRunnerApi api, RunCallbacks callbacks, ITestResultAdaptor result)
        {
            try
            {
                Directory.CreateDirectory(LogsPath);
                TestRunnerApi.SaveResultToFile(result, ResultsPath);
                WriteStatus("Done", null, result);
                Debug.Log("[TestRunTrigger] " + result.PassCount + " passed, " + result.FailCount + " failed. Results: " + ResultsPath);
            }
            finally
            {
                api.UnregisterCallbacks(callbacks);
                UnityEngine.Object.DestroyImmediate(api);
                running = false;
            }
        }

        static void OnAssemblyCompiled(string assemblyPath, CompilerMessage[] messages)
        {
            foreach (var message in messages)
            {
                if (message.type != CompilerMessageType.Error) continue;
                compileErrors.Add(message.file + "(" + message.line + "," + message.column + "): " + message.message);
            }
        }

        static void WriteCompileErrors()
        {
            Directory.CreateDirectory(LogsPath);
            string text = compileErrors.Count > 0
                ? string.Join(Environment.NewLine, compileErrors)
                : "Compilation failed, but the errors happened before this tool could record them. See the Unity Console.";
            File.WriteAllText(CompileErrorsPath, text);
        }

        static void WriteStatus(string state, string detail, ITestResultAdaptor result)
        {
            var text = new StringBuilder();
            text.AppendLine("state: " + state);
            text.AppendLine("requested: " + SessionState.GetString(RequestedAtKey, string.Empty));

            if (result != null)
            {
                int total = result.PassCount + result.FailCount + result.SkipCount + result.InconclusiveCount;
                text.AppendLine("result: " + result.TestStatus);
                text.AppendLine("total: " + total);
                text.AppendLine("passed: " + result.PassCount);
                text.AppendLine("failed: " + result.FailCount);
                text.AppendLine("skipped: " + result.SkipCount);
                text.AppendLine("inconclusive: " + result.InconclusiveCount);
                text.AppendLine("results: Logs/" + ResultsFileName);
            }

            if (!string.IsNullOrEmpty(detail)) text.AppendLine("detail: " + detail);

            // Avoid rewriting the file every second while waiting in the same state.
            string body = text.ToString();
            if (body == lastStatus) return;
            lastStatus = body;

            Directory.CreateDirectory(LogsPath);
            File.WriteAllText(StatusPath, "updated: " + Now() + Environment.NewLine + body);
        }

        static string Now()
        {
            return DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        }

        /// <summary>Deletes the file if it exists. Returns false if it exists but could not be deleted.</summary>
        static bool TryDelete(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
                return true;
            }
            catch (IOException)
            {
                // Another process may briefly hold the file.
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        sealed class RunCallbacks : ICallbacks
        {
            readonly TestRunnerApi api;

            public RunCallbacks(TestRunnerApi api)
            {
                this.api = api;
            }

            public void RunStarted(ITestAdaptor testsToRun)
            {
            }

            public void RunFinished(ITestResultAdaptor result)
            {
                OnRunFinished(api, this, result);
            }

            public void TestStarted(ITestAdaptor test)
            {
            }

            public void TestFinished(ITestResultAdaptor result)
            {
            }
        }
    }
}
