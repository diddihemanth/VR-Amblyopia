using UnityEngine;
using System.Collections.Generic;
using System.IO;

public class BlockchainManager : MonoBehaviour
{
    public static BlockchainManager Instance;

    [Header("Settings")]
    public string networkName = "AmblyoChain_v1";

    List<RewardBlock> chain = new List<RewardBlock>();
    string lastHash  = "GENESIS_BLOCK_000";
    string ledgerPath;

    public int totalPoints   { get; private set; }

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        ledgerPath = Application.persistentDataPath +
                     "/blockchain_ledger.json";
        LoadChain();
    }

    public void AddRewardBlock(
        string patientID, string sessionID,
        int pointsEarned, int totalSessionPoints,
        int catches, int misses)
    {
        RewardBlock block = new RewardBlock
        {
            blockIndex         = chain.Count,
            timestamp          = System.DateTime.Now.ToString(
                                 "yyyy-MM-dd HH:mm:ss"),
            patientID          = patientID,
            sessionID          = sessionID,
            pointsEarned       = pointsEarned,
            totalSessionPoints = totalSessionPoints,
            catches            = catches,
            misses             = misses,
            previousHash       = lastHash,
            networkName        = networkName
        };

        block.blockHash = GenerateHash(block);
        lastHash        = block.blockHash;
        chain.Add(block);

        totalPoints++;

        SaveChain();

        Debug.Log($"Block #{block.blockIndex} added | " +
                  $"Patient:{patientID} | " +
                  $"+{pointsEarned}pts | " +
                  $"Hash:{block.blockHash.Substring(0,8)}...");
    }

    string GenerateHash(RewardBlock b)
    {
        string raw = b.blockIndex + b.timestamp +
                     b.patientID + b.sessionID +
                     b.pointsEarned + b.catches +
                     b.misses + b.previousHash;
        int hash = 0;
        foreach (char c in raw)
            hash = hash * 31 + c;
        return Mathf.Abs(hash).ToString("X8");
    }

    public int GetPatientTotalPoints(string patientID)
    {
        int total = 0;
        foreach (var b in chain)
            if (b.patientID == patientID)
                total += b.pointsEarned;
        return total;
    }

    public string GetRewardTier(string patientID)
    {
        int pts = GetPatientTotalPoints(patientID);
        if      (pts >= 5000) return "GOLD Champion";
        else if (pts >= 2000) return "SILVER Star";
        else if (pts >= 1000) return "BRONZE Hero";
        else if (pts >= 500)  return "Rising Star";
        else                  return "Beginner";
    }

    void SaveChain()
    {
        BlockchainLedger ledger = new BlockchainLedger
        {
            networkName  = networkName,
            totalBlocks  = chain.Count,
            totalPoints  = totalPoints,
            lastUpdated  = System.DateTime.Now.ToString(
                           "yyyy-MM-dd HH:mm:ss"),
            blocks       = chain.ToArray()
        };

        File.WriteAllText(ledgerPath,
            JsonUtility.ToJson(ledger, true));
        Debug.Log($"Blockchain saved — {chain.Count} blocks");
    }

    void LoadChain()
    {
        if (!File.Exists(ledgerPath))
        {
            Debug.Log("New blockchain created — Genesis block ready");
            return;
        }

        try
        {
            string json = File.ReadAllText(ledgerPath);
            BlockchainLedger ledger =
                JsonUtility.FromJson<BlockchainLedger>(json);
            chain = ledger.blocks != null
                ? new List<RewardBlock>(ledger.blocks)
                : new List<RewardBlock>();
            totalPoints = ledger.totalPoints;

            if (chain.Count > 0)
                lastHash = chain[chain.Count - 1].blockHash;

            Debug.Log($"Blockchain loaded — " +
                      $"{chain.Count} blocks found");
        }
        catch
        {
            Debug.LogWarning("Could not load blockchain");
            chain = new List<RewardBlock>();
        }
    }
}

[System.Serializable]
public class RewardBlock
{
    public int    blockIndex;
    public string timestamp, patientID, sessionID;
    public string previousHash, blockHash, networkName;
    public int    pointsEarned, totalSessionPoints;
    public int    catches, misses;
}

[System.Serializable]
public class BlockchainLedger
{
    public string            networkName, lastUpdated;
    public int               totalBlocks, totalPoints;
    public RewardBlock[] blocks;
}