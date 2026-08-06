using UnityEngine;
using System.IO;
using System.Collections.Generic;

public class ProgressAnalyzer : MonoBehaviour
{
    [System.Serializable]
    public class SimpleProgressData
    {
        public string generatedAt;
        public string patientID;
        public float overallImprovement;
        public float[] accuracyHistory;
        public string trend;
        public string recommendation;
    }

    public static SimpleProgressData AnalyzeProgress(string patientID)
    {
        if (!PatientDataService.TryLoadBaseline(patientID, out BaselineResult baseline))
        {
            Debug.LogWarning("[Progress] Baseline file not found for: " + patientID + ". Cannot run progression comparison.");
            return null;
        }

        List<SessionData> sessions = PatientDataService.LoadTherapySessions(patientID);

        if (sessions.Count == 0)
        {
            Debug.Log("[Progress] No therapy sessions found for patient " + patientID + " yet. Play a game session first.");
            return null;
        }

        SessionData latest = sessions[sessions.Count - 1];

        float baseAcc = 0f;
        float baseRT = 0f;
        float baseDE = 0f;

        if (PatientDataService.TryGetWeakerEyeMetrics(baseline, out baseAcc, out baseRT, out baseDE))
        {
            if (baseAcc <= 0f) baseAcc = 10f;
            if (baseRT <= 0f) baseRT = 1.5f;
            if (baseDE <= 0f) baseDE = 2.0f;
        }
        else
        {
            baseAcc = 50f;
            baseRT = 1.5f;
            baseDE = 2.0f;
        }

        float rtImprovement  = baseRT > 0 ? ((baseRT - latest.avgRT) / baseRT) * 100f : 0f;
        float accImprovement = baseAcc > 0 ? ((latest.accuracy - baseAcc) / baseAcc) * 100f : 0f;
        float deImprovement  = baseDE > 0 ? ((baseDE - latest.avgDepthErr) / baseDE) * 100f : 0f;

        float overallImprovement = (rtImprovement + accImprovement + deImprovement) / 3f;

        string trend = "stable";
        if (sessions.Count >= 3)
        {
            float firstOverall = sessions[0].totalPoints;
            float latestOverall = latest.totalPoints;
            if (latestOverall > firstOverall * 1.15f) trend = "improving";
            else if (latestOverall < firstOverall * 0.85f) trend = "declining";
        }
        else
        {
            trend = "early stage";
        }

        string recommendation;
        if (overallImprovement >= 20f)
            recommendation = $"{patientID} has shown EXCELLENT improvement of {overallImprovement:F1}% since baseline. Therapy is working effectively.";
        else if (overallImprovement >= 10f)
            recommendation = $"{patientID} has shown GOOD progress of {overallImprovement:F1}% since baseline. Child is responding well to VR stimulation.";
        else if (overallImprovement >= 0f)
            recommendation = $"{patientID} has shown MILD progression of {overallImprovement:F1}%. More therapy sessions needed to establish trend lines.";
        else
            recommendation = $"{patientID} showed a DECLINE of {Mathf.Abs(overallImprovement):F1}% compared to baseline. Check engagement, difficulty, or fatigue levels.";

        float[] accuracyHistory = new float[sessions.Count];
        for (int i = 0; i < sessions.Count; i++)
            accuracyHistory[i] = sessions[i].accuracy;

        SimpleProgressData progress = new SimpleProgressData
        {
            generatedAt = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            patientID = patientID,
            overallImprovement = Mathf.Round(overallImprovement * 10f) / 10f,
            accuracyHistory = accuracyHistory,
            trend = trend,
            recommendation = recommendation
        };

        string progressPath = PatientDataService.GetProgressPath(patientID);
        File.WriteAllText(progressPath, JsonUtility.ToJson(progress, true));

        Debug.Log("[Progress Report Saved] → " + progressPath);
        Debug.Log("[Progress] " + recommendation);
        return progress;
    }
}
