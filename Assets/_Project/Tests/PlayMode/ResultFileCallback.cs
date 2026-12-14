using System.IO;
using NUnit.Framework.Interfaces;
using UnityEngine;
using UnityEngine.TestRunner;

[assembly: TestRunCallback(typeof(Crpg.Tests.PlayMode.ResultFileCallback))]

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// Z-1: writes each test's result to "test-run-results.txt" in the game's data folder as the run goes. A test run
    /// in the built player reports to the editor over a connection, and when the editor reloads its scripts after the
    /// build that connection's listener is lost ("No callbacks received") while the player carries on testing. This
    /// file is the record either way.
    /// </summary>
    public sealed class ResultFileCallback : ITestRunCallback
    {
        public const string FileName = "test-run-results.txt";

        private static string FilePath => Path.Combine(Crpg.Game.Saves.DataFolder.Persistent(Application.persistentDataPath), FileName);

        public void RunStarted(ITest testsToRun)
        {
            Write($"RUN STARTED {System.DateTime.Now:yyyy-MM-dd HH:mm:ss} ({testsToRun.TestCaseCount} tests)\n", false);
        }

        public void RunFinished(ITestResult testResults)
        {
            Write($"RUN FINISHED passed {testResults.PassCount} failed {testResults.FailCount} skipped {testResults.SkipCount} inconclusive {testResults.InconclusiveCount}\n", true);
        }

        public void TestStarted(ITest test)
        {
        }

        public void TestFinished(ITestResult result)
        {
            if (result.Test.IsSuite)
            {
                return;
            }

            var message = string.IsNullOrEmpty(result.Message) ? string.Empty : " | " + result.Message.Replace("\r", " ").Replace("\n", " ");
            Write($"{result.ResultState.Status} {result.Test.FullName}{message}\n", true);
        }

        private static void Write(string text, bool append)
        {
            // Only the built player needs the file; editor runs have their own results and would overwrite it.
            if (Application.isEditor)
            {
                return;
            }

            try
            {
                if (append)
                {
                    File.AppendAllText(FilePath, text);
                }
                else
                {
                    File.WriteAllText(FilePath, text);
                }
            }
            catch (IOException e)
            {
                Debug.LogWarning("Test results file: " + e.Message);
            }
        }
    }
}
