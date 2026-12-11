using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuNavigation : MonoBehaviour
{
    [Header("Menu Panels")]
    [SerializeField] private GameObject principalMenu;
    [SerializeField] private GameObject difficultyChoice;
    [SerializeField] private GameObject options;
    [SerializeField] private GameObject highScores;
    [SerializeField] private GameObject credits;

    // Difficulté sélectionnée
    private string selectedDifficulty = "";

    // Afficher le menu principal
    public void ShowPrincipalMenu()
    {
        HideAllPanels();
        principalMenu.SetActive(true);
    }

    // Afficher le choix de difficulté
    public void ShowDifficultyChoice()
    {
        HideAllPanels();
        difficultyChoice.SetActive(true);
        selectedDifficulty = "";
    }

    // Afficher les options
    public void ShowOptions()
    {
        HideAllPanels();
        options.SetActive(true);
    }

    // Afficher les meilleurs scores
    public void ShowHighScores()
    {
        HideAllPanels();
        highScores.SetActive(true);
    }

    // Afficher les crédits
    public void ShowCredits()
    {
        HideAllPanels();
        credits.SetActive(true);
    }

    // Sélectionner la difficulté facile
    public void SelectEasyMode()
    {
        selectedDifficulty = "Easy";
        Debug.Log("Difficulté sélectionnée : Easy");
    }

    // Sélectionner la difficulté normale
    public void SelectMediumMode()
    {
        selectedDifficulty = "Medium";
        Debug.Log("Difficulté sélectionnée : Medium");
    }

    // Sélectionner la difficulté difficile
    public void SelectHardMode()
    {
        selectedDifficulty = "Hard";
        Debug.Log("Difficulté sélectionnée : Hard");
    }

    // Commencer la partie
    public void ContinueGame()
    {
        if (selectedDifficulty == "")
        {
            Debug.LogWarning("Veuillez sélectionner une difficulté !");
            return;
        }

        // Sauvegarder la difficulté
        PlayerPrefs.SetString("Difficulty", selectedDifficulty);

        // Charger la scène du jeu
        SceneManager.LoadScene("EP_01_tests");
    }

    // Masquer toutes les fenêtres
    private void HideAllPanels()
    {
        principalMenu.SetActive(false);
        difficultyChoice.SetActive(false);
        options.SetActive(false);
        highScores.SetActive(false);
        credits.SetActive(false);
    }
}
