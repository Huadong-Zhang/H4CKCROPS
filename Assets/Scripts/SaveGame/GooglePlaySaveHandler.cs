using System;
using System.Text;
using UnityEngine;
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using GooglePlayGames.BasicApi.SavedGame;

public class GooglePlaySaveHandler
{
    private const string SaveName = "agency";     // Name of the save slot
    private bool useGPGS;
    private bool isSaving;
    private GameData pendingSaveData;
    private Action<GameData> loadCallback;

    public GooglePlaySaveHandler()
    {
        // Check if GPGS is ready
        useGPGS = PlayGamesPlatform.Instance != null && PlayGamesPlatform.Instance.IsAuthenticated();
        if (useGPGS)
            Debug.Log("[GPGS] Saved Games ready.");
        else
            Debug.LogWarning("[GPGS] Not authenticated yet. Call Authenticate() before using saves.");
    }

    /// <summary>
    /// Save game data to Google Play Games Saved Games.
    /// </summary>
    public void Save(GameData data)
    {
        if (!IsReady()) return;
        if (isSaving)
        {
            Debug.LogWarning("[GPGS] A save is already in progress.");
            return;
        }

        isSaving = true;
        pendingSaveData = data;

        PlayGamesPlatform.Instance.SavedGame.OpenWithAutomaticConflictResolution(
            SaveName,
            DataSource.ReadCacheOrNetwork,
            ConflictResolutionStrategy.UseLongestPlaytime,
            OnSaveOpened);
    }

    private void OnSaveOpened(SavedGameRequestStatus status, ISavedGameMetadata meta)
    {
        if (status != SavedGameRequestStatus.Success)
        {
            isSaving = false;
            Debug.LogError("[GPGS] Failed to open save: " + status);
            return;
        }

        Debug.Log("[GPGS] Saving...");
        byte[] serialized = Encoding.UTF8.GetBytes(JsonUtility.ToJson(pendingSaveData, false));

        var update = new SavedGameMetadataUpdate.Builder()
            .WithUpdatedDescription("Updated at: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
            .Build();

        PlayGamesPlatform.Instance.SavedGame.CommitUpdate(meta, update, serialized, OnSaveCommitted);
    }

    private void OnSaveCommitted(SavedGameRequestStatus status, ISavedGameMetadata meta)
    {
        isSaving = false;
        if (status == SavedGameRequestStatus.Success)
            Debug.Log("[GPGS] Save successful.");
        else
            Debug.LogError("[GPGS] Save failed: " + status);
    }

    /// <summary>
    /// Load game data from Google Play Games Saved Games.
    /// </summary>
    public void Load(Action<GameData> callback)
    {
        if (!IsReady())
        {
            callback?.Invoke(null);
            return;
        }

        // Saved Games needs Drive appdata permission
        loadCallback = callback;
        PlayGamesPlatform.Instance.SavedGame.OpenWithAutomaticConflictResolution(
            SaveName,
            DataSource.ReadCacheOrNetwork,
            ConflictResolutionStrategy.UseLongestPlaytime,
            OnLoadOpened);
    }

    private void OnLoadOpened(SavedGameRequestStatus status, ISavedGameMetadata meta)
    {
        if (status != SavedGameRequestStatus.Success)
        {
            Debug.LogError("[GPGS] Failed to open save for load: " + status);
            loadCallback?.Invoke(null);
            return;
        }

        Debug.Log("[GPGS] Loading...");
        PlayGamesPlatform.Instance.SavedGame.ReadBinaryData(meta, OnLoadRead);
    }

    private void OnLoadRead(SavedGameRequestStatus status, byte[] bytes)
    {
        if (status != SavedGameRequestStatus.Success)
        {
            Debug.LogError("[GPGS] Read failed: " + status);
            loadCallback?.Invoke(null);
            return;
        }

        if (bytes == null || bytes.Length == 0)
        {
            Debug.LogWarning("[GPGS] No save data found.");
            loadCallback?.Invoke(null);
            return;
        }

        try
        {
            var json = Encoding.UTF8.GetString(bytes);
            var loadedData = JsonUtility.FromJson<GameData>(json);
            Debug.Log("[GPGS] Load successful.");
            loadCallback?.Invoke(loadedData);
        }
        catch (Exception e)
        {
            Debug.LogError("[GPGS] Failed to deserialize: " + e);
            loadCallback?.Invoke(null);
        }
    }

    private bool IsReady()
    {
        useGPGS = PlayGamesPlatform.Instance != null && PlayGamesPlatform.Instance.IsAuthenticated();
        if (!useGPGS)
        {
            Debug.LogWarning("[GPGS] Not authenticated.");
            return false;
        }
        return true;
    }
}
