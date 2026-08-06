using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class PatientDataService
{
    public const string SessionsFolderName = "sessions";

    public static string GetSessionsFolder()
    {
        string path = Path.Combine(Application.persistentDataPath, SessionsFolderName);
        Directory.CreateDirectory(path);
        return path;
    }

    public static string GetBaselinePath(string patientID)
    {
        return Path.Combine(GetSessionsFolder(), patientID + "_BASELINE.json");
    }

    public static string GetProgressPath(string patientID)
    {
        return Path.Combine(GetSessionsFolder(), patientID + "_PROGRESS.json");
    }

    public static string GetSessionPath(string sessionID)
    {
        return Path.Combine(GetSessionsFolder(), sessionID + ".json");
    }

    public static string BuildSessionId(string patientID)
    {
        return patientID + "_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
    }

    public static bool IsTherapySessionFile(string filePath)
    {
        string fileName = Path.GetFileName(filePath);
        return !fileName.Contains("_BASELINE") && !fileName.Contains("_PROGRESS");
    }

    public static int CountTherapySessions(string patientID)
    {
        string folder = GetSessionsFolder();
        if (!Directory.Exists(folder))
            return 0;

        string[] files = Directory.GetFiles(folder, patientID + "_*.json");
        int count = 0;
        foreach (string file in files)
        {
            if (IsTherapySessionFile(file))
                count++;
        }
        return count;
    }

    public static bool TryLoadBaseline(string patientID, out BaselineResult baseline)
    {
        baseline = null;
        string path = GetBaselinePath(patientID);
        if (!File.Exists(path))
            return false;

        try
        {
            string json = File.ReadAllText(path);
            baseline = JsonUtility.FromJson<BaselineResult>(json);
            return baseline != null;
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[PatientData] Could not load baseline: " + ex.Message);
            return false;
        }
    }

    public static bool HasValidBaseline(string patientID, out BaselineResult baseline)
    {
        if (!TryLoadBaseline(patientID, out baseline))
            return false;

        return !string.IsNullOrEmpty(baseline.weakerEye)
            && baseline.weakerEye != "none_detected";
    }

    /// <summary>Per-eye metrics from baseline for the clinically identified weaker eye.</summary>
    public static bool TryGetWeakerEyeMetrics(BaselineResult baseline, out float accuracy, out float avgRT, out float avgDepthErr)
    {
        accuracy = avgRT = avgDepthErr = 0f;
        if (baseline == null || string.IsNullOrEmpty(baseline.weakerEye))
            return false;

        string eye = baseline.weakerEye.ToLower();
        if (eye == "left")
        {
            accuracy = baseline.leftAccuracy;
            avgRT = baseline.leftAvgRT;
            avgDepthErr = baseline.leftDepthErr;
            return true;
        }

        if (eye == "right")
        {
            accuracy = baseline.rightAccuracy;
            avgRT = baseline.rightAvgRT;
            avgDepthErr = baseline.rightDepthErr;
            return true;
        }

        return false;
    }

    public static void SaveBaseline(BaselineResult result)
    {
        string path = GetBaselinePath(result.patientID);
        File.WriteAllText(path, JsonUtility.ToJson(result, true));
        Debug.Log("BASELINE SAVED → " + path);
    }

    public static void SaveSession(SessionData data)
    {
        string path = GetSessionPath(data.sessionID);
        File.WriteAllText(path, JsonUtility.ToJson(data, true));
        Debug.Log("SESSION SAVED → " + path);
    }

    public static List<SessionData> LoadTherapySessions(string patientID)
    {
        var sessions = new List<SessionData>();
        string folder = GetSessionsFolder();
        if (!Directory.Exists(folder))
            return sessions;

        string[] files = Directory.GetFiles(folder, patientID + "_*.json");
        foreach (string file in files)
        {
            if (!IsTherapySessionFile(file))
                continue;

            try
            {
                string json = File.ReadAllText(file);
                SessionData session = JsonUtility.FromJson<SessionData>(json);
                if (session != null && !session.isBaseline)
                    sessions.Add(session);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[PatientData] Could not parse session file: " + file + " | " + ex.Message);
            }
        }

        sessions.Sort((a, b) => string.Compare(a.date, b.date));
        return sessions;
    }
}
