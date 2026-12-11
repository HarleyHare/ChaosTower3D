using UnityEngine;

public class DifficultyMapLoader : MonoBehaviour
{
    [Header("Maps disponibles")]
    [SerializeField] private GameObject easyMap;
    [SerializeField] private GameObject mediumMap;
    [SerializeField] private GameObject hardMap;

    private void Start()
    {
        LoadDifficultyMap();
    }

    private void LoadDifficultyMap()
    {
        // Récupérer la difficulté choisie dans le menu
        string difficulty = PlayerPrefs.GetString("Difficulty", "Medium");

        GameObject selectedMap = null;

        // Choisir le prefab correspondant
        switch (difficulty)
        {
            case "Easy":
                selectedMap = easyMap;
                break;

            case "Medium":
                selectedMap = mediumMap;
                break;

            case "Hard":
                selectedMap = hardMap;
                break;

            default:
                Debug.LogWarning("Difficulté inconnue : " + difficulty);
                selectedMap = mediumMap;
                break;
        }

        // Vérifier que le prefab existe
        if (selectedMap == null)
        {
            Debug.LogError("Aucun prefab associé à la difficulté : " + difficulty);
            return;
        }

        // Instancier la map dans la scène
        Instantiate(selectedMap);

        Debug.Log("Map chargée : " + selectedMap.name);
    }
}

