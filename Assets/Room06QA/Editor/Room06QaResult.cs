#if UNITY_EDITOR
using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

// Persist the authoritative gate decision before asking the Windows editor
// process to exit. Launchers can verify this even if GetProcess loses its code.
public static class Room06QaResult
{
    [Serializable]
    sealed class Result
    {
        public string status, gate, reason, unityVersion, finishedAtUtc, reportPath;
        public int exitCode, assertions;
        public bool driverFinished, driverPassed, runtimeError;
    }
    public static void ClearPrevious(string output)
    {
        string path = Path.Combine(output, "gate-result.json");
        if (File.Exists(path)) File.Delete(path);
    }
    public static void Write(string output, string gate, int exitCode, bool finished, bool passed,
        bool runtimeError, string reason, string reportName)
    {
        Directory.CreateDirectory(output);
        string report = Path.Combine(output, reportName);
        int assertions = 0;
        if (exitCode == 0 && File.Exists(report))
        {
            var match = Regex.Match(File.ReadAllText(report), @"(?m)^PASS (\d+) assertions\s*$");
            if (match.Success) int.TryParse(match.Groups[1].Value, out assertions);
        }
        var result = new Result
        {
            status = exitCode == 0 ? "PASS" : "FAIL", gate = gate, exitCode = exitCode,
            driverFinished = finished, driverPassed = passed, runtimeError = runtimeError,
            reason = reason, assertions = assertions, reportPath = report,
            unityVersion = Application.unityVersion, finishedAtUtc = DateTime.UtcNow.ToString("o")
        };
        File.WriteAllText(Path.Combine(output, "gate-result.json"), JsonUtility.ToJson(result, true));
        Debug.Log("ROOM06_GATE_RESULT " + result.status + " exitCode=" + exitCode + " assertions=" + assertions);
    }
}
#endif
