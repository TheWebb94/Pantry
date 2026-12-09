using RecipeGen.Core;
using UnityEngine;

public class PantryManager : MonoBehaviour
{
    private const string SaveKey = "pantry"; //key to access information we are storing against the key for web buuild

    [SerializeField] private DataLoader dataLoader;

    public UserPantry Pantry { get; } = new UserPantry();

    // Start (not Awake) so Data loader has already loaded the ingredient database.
    private void Start()
    {
        if (dataLoader == null || dataLoader.Database == null)
        {
            return;
        }

        Load();
        Pantry.Changed += Save;   // assigns the save method to the pantry evoke action
    }

    private void OnDestroy() => Pantry.Changed -= Save; //removes assignment to event

    private void Load()
    {
        if (!PlayerPrefs.HasKey(SaveKey)) //player prefs are where we store user pantry in a web build, so it persists between browser refreshes
        {
            Debug.Log("No saved pantry found, starting empty.");
            return;
        }

        PantrySaveData data;
        try
        {
            data = JsonUtility.FromJson<PantrySaveData>(PlayerPrefs.GetString(SaveKey));
        }
        catch (System.ArgumentException e)
        {
            Debug.LogWarning($"Saved pantry could not be read: {e.Message}");
            return;
        }

        var skipped = Pantry.LoadFrom(data, dataLoader.Database);
        if (skipped.Count > 0)
            Debug.LogWarning($"Skipped {skipped.Count} saved item(s) that are no longer valid: ids {string.Join(", ", skipped)}");

        Debug.Log($"Loaded pantry with {Pantry.Count} ingredient(s).");
    }

    private void Save()
    {
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(Pantry.ToSaveData())); //convert the held pantry into savedata format qnd save to playerprefs
        PlayerPrefs.Save();
    }

  
}