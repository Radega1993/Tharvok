using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Umbral.EditorTools
{
    [InitializeOnLoad]
    static class UmbralSprint0Verification
    {
        const string PhaseKey = "Umbral.S0.Phase";
        const string SummaryPath = "Docs/QA/S0/test_summary.txt";

        static UmbralSprint0Verification()
        {
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(new Listener());
        }

        public static void Queue()
        {
            if (SessionState.GetString(PhaseKey, string.Empty) == "done")
                return;
            if (SessionState.GetString(PhaseKey, string.Empty) == "play")
                return;
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                    return;
                SessionState.SetString(PhaseKey, "edit");
                Run(TestMode.EditMode, "Umbral.Tests.EditMode");
            };
        }

        [MenuItem("Umbral/QA/Run Sprint 0 Tests")]
        public static void RunFromMenu()
        {
            SessionState.SetString(PhaseKey, "edit");
            Run(TestMode.EditMode, "Umbral.Tests.EditMode");
        }

        static void Run(TestMode mode, string assembly)
        {
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.Execute(new ExecutionSettings(new Filter
            {
                testMode = mode,
                assemblyNames = new[] { assembly }
            }));
        }

        sealed class Listener : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun) { }

            public void TestStarted(ITestAdaptor test) { }

            public void TestFinished(ITestResultAdaptor result) { }

            public void RunFinished(ITestResultAdaptor result)
            {
                string phase = SessionState.GetString(PhaseKey, string.Empty);
                if (phase != "edit" && phase != "play")
                    return;

                string file = phase == "edit" ? "Docs/QA/S0/EditMode.xml" : "Docs/QA/S0/PlayMode.xml";
                Directory.CreateDirectory(Path.Combine(Directory.GetParent(UnityEngine.Application.dataPath).FullName, "Docs/QA/S0"));
                string absolute = Path.Combine(Directory.GetParent(UnityEngine.Application.dataPath).FullName, file);
                File.WriteAllText(absolute, XmlOf(result));
                string line = phase + " pass=" + result.PassCount + " fail=" + result.FailCount +
                              " skip=" + result.SkipCount + " state=" + result.ResultState;
                Debug.Log("[Umbral] " + line);
                AppendSummary(line);

                if (phase == "edit")
                {
                    SessionState.SetString(PhaseKey, "play");
                    EditorApplication.delayCall += () => Run(TestMode.PlayMode, "Umbral.Tests.PlayMode");
                    return;
                }

                SessionState.SetString(PhaseKey, "done");
            }

            static void AppendSummary(string line)
            {
                string path = Path.Combine(Directory.GetParent(UnityEngine.Application.dataPath).FullName, SummaryPath);
                File.AppendAllText(path, line + Environment.NewLine);
            }

            static string XmlOf(ITestResultAdaptor result)
            {
                try
                {
                    MethodInfo toXml = result.GetType().GetMethod("ToXml");
                    object node = toXml?.Invoke(result, null);
                    PropertyInfo outer = node?.GetType().GetProperty("OuterXml");
                    string xml = outer?.GetValue(node) as string;
                    if (!string.IsNullOrEmpty(xml))
                        return xml;
                }
                catch (Exception exception)
                {
                    return "<test-run error=\"" + Escape(exception.Message) + "\" />";
                }

                var builder = new StringBuilder();
                builder.Append("<test-run");
                builder.Append(" passed=\"").Append(result.PassCount).Append('"');
                builder.Append(" failed=\"").Append(result.FailCount).Append('"');
                builder.Append(" skipped=\"").Append(result.SkipCount).Append('"');
                builder.Append(" result=\"").Append(Escape(result.ResultState)).Append("\" />");
                return builder.ToString();
            }

            static string Escape(string value)
            {
                return (value ?? string.Empty).Replace("&", "&amp;").Replace("\"", "&quot;").Replace("<", "&lt;");
            }
        }
    }
}
