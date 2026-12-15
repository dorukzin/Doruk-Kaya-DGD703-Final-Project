using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

// Menuden EditMode testlerini calistirir, sonucu Editor.log'a yazar:
// "LEAPLINE TESTS: X passed, Y failed" ve her basarisiz test icin "LEAPLINE TEST FAIL: ad - mesaj".
public static class LeaplineTestRunner
{
    private static TestRunnerApi api;
    private static Callbacks callbacks;

    [MenuItem("Tools/LEAPLINE/Run EditMode Tests")]
    private static void Run()
    {
        if (api == null) api = ScriptableObject.CreateInstance<TestRunnerApi>();
        if (callbacks != null) api.UnregisterCallbacks(callbacks);
        callbacks = new Callbacks();
        api.RegisterCallbacks(callbacks);
        Debug.Log("LEAPLINE TESTS: started");
        api.Execute(new ExecutionSettings(new Filter
        {
            testMode = TestMode.EditMode,
            assemblyNames = new[] { "Assembly-CSharp-Editor" }
        }));
    }

    private class Callbacks : ICallbacks
    {
        private int passed;
        private int failed;

        public void RunStarted(ITestAdaptor testsToRun) { passed = 0; failed = 0; }

        public void RunFinished(ITestResultAdaptor result)
        {
            Debug.Log("LEAPLINE TESTS: " + passed + " passed, " + failed + " failed");
        }

        public void TestStarted(ITestAdaptor test) { }

        public void TestFinished(ITestResultAdaptor result)
        {
            if (result.HasChildren) return;
            if (result.TestStatus == TestStatus.Passed) passed++;
            else if (result.TestStatus == TestStatus.Failed)
            {
                failed++;
                string msg = (result.Message ?? "").Replace('\n', ' ').Replace('\r', ' ');
                Debug.Log("LEAPLINE TEST FAIL: " + result.Test.Name + " - " + msg);
            }
        }
    }
}
