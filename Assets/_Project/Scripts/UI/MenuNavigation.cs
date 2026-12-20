// ------------------------------------------------------------
// Fichier : MenuNavigation.cs
// Autrice : MA — créé le 11/12/2026
// Modifs  : 12/12/2026 MA — étages débloqués selon la progression
//           sauvegardée ; 14/12/2026 MA — couleurs des étages
// Rôle    : navigation du menu principal : PLAY, OPTIONS,
//           HIGHSCORES, CREDITS ; choix de l'étage (terminé,
//           disponible ou verrouillé) puis de la difficulté
//           (EASY / MEDIUM / HARD, à la couleur de l'étage) ;
//           enregistre les choix (PlayerPrefs) et lance la scène
//           de l'étage.
// ------------------------------------------------------------

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ChaosTower.Save;

public class MenuNavigation : MonoBehaviour
{
    [System.Serializable]
    public class LevelVisuals
    {
        public int levelNumber;

        [Header("États visuels")]
        public GameObject completed;
        public GameObject uncompleted;
        public GameObject locked;
    }

    // Configuration visuelle des boutons de difficulté
    [System.Serializable]
    public class DifficultyVisuals
    {
        public Button button;
        public Graphic buttonText;
    }

    [Header("Menu Panels")]
    [SerializeField] private GameObject principalMenu;
    [SerializeField] private GameObject levelChoice;
    [SerializeField] private GameObject difficultyChoice;
    [SerializeField] private GameObject options;
    [SerializeField] private GameObject highScores;
    [SerializeField] private GameObject credits;

    [Header("Level Choice")]
    [SerializeField] private LevelVisuals militaryBase;
    [SerializeField] private LevelVisuals magicCastle;
    [SerializeField] private LevelVisuals spaceShip;

    [SerializeField] private Button levelContinueButton;

    [Header("Difficulty Choice")]
    [SerializeField] private Button difficultyContinueButton;

    [Header("Difficulty Button Visuals")]
    [SerializeField] private DifficultyVisuals easy;
    [SerializeField] private DifficultyVisuals medium;
    [SerializeField] private DifficultyVisuals hard;

    [Header("Level Colors")]
    [SerializeField] private Color militaryBaseColor;
    [SerializeField] private Color magicCastleColor;
    [SerializeField] private Color spaceShipColor;

    [Header("Scenes")]
    [SerializeField] private string episode1Scene = "EP_01_tests";
    [SerializeField] private string episode2Scene = "EP_02";
    [SerializeField] private string episode3Scene = "EP_03";

    // Sélections du joueur
    private int selectedLevel = 0;
    private string selectedDifficulty = "";

    // --------------------------------------------------
    // INITIALISATION
    // --------------------------------------------------

    private void Awake()
    {
        // Associer les boutons des niveaux
        SetupLevelButtons(militaryBase);
        SetupLevelButtons(magicCastle);
        SetupLevelButtons(spaceShip);

        // Bouton Continuer du choix de niveau
        if (levelContinueButton != null)
            levelContinueButton.onClick.AddListener(ContinueToDifficulty);

        // Bouton Continuer du choix de difficulté
        if (difficultyContinueButton != null)
            difficultyContinueButton.onClick.AddListener(ContinueGame);

        ShowPrincipalMenu();
        //HighscoreStore.ClearAll();
    }

    // --------------------------------------------------
    // NAVIGATION ENTRE LES FENÊTRES
    // --------------------------------------------------

    public void ShowPrincipalMenu()
    {
        HideAllPanels();
        principalMenu.SetActive(true);
    }

    public void ShowLevelChoice()
    {
        HideAllPanels();
        levelChoice.SetActive(true);

        selectedLevel = 0;

        if (levelContinueButton != null)
            levelContinueButton.interactable = false;

        RefreshLevels();
    }

    public void ShowDifficultyChoice()
    {
        if (selectedLevel == 0)
        {
            Debug.LogWarning("Veuillez sélectionner un niveau !");
            return;
        }

        HideAllPanels();
        difficultyChoice.SetActive(true);

        selectedDifficulty = "";

        // Actualiser les couleurs selon le niveau sélectionné
        UpdateDifficultyColors();
    }

    public void ShowOptions()
    {
        HideAllPanels();
        options.SetActive(true);
    }

    public void ShowHighScores()
    {
        HideAllPanels();
        highScores.SetActive(true);
    }

    public void ShowCredits()
    {
        HideAllPanels();
        credits.SetActive(true);
    }

    // Retour du choix de difficulté vers le choix de niveau
    public void BackToLevelChoice()
    {
        ShowLevelChoice();
    }

    // Masquer toutes les fenêtres
    private void HideAllPanels()
    {
        principalMenu.SetActive(false);
        levelChoice.SetActive(false);
        difficultyChoice.SetActive(false);
        options.SetActive(false);
        highScores.SetActive(false);
        credits.SetActive(false);
    }

    // --------------------------------------------------
    // GESTION DES NIVEAUX
    // --------------------------------------------------

    private void SetupLevelButtons(LevelVisuals level)
    {
        SetupButton(level.completed, level.levelNumber);
        SetupButton(level.uncompleted, level.levelNumber);
    }

    private void SetupButton(GameObject visual, int levelNumber)
    {
        if (visual == null) return;

        Button button = visual.GetComponent<Button>();

        if (button == null)
        {
            Debug.LogError(
                visual.name + " ne possède pas de composant Button."
            );
            return;
        }

        button.onClick.AddListener(() => SelectLevel(levelNumber));
    }

    // Actualiser les états visuels
    private void RefreshLevels()
    {
        int unlockedLevel = HighscoreStore.UnlockedLevel;

        UpdateLevelDisplay(militaryBase, unlockedLevel);
        UpdateLevelDisplay(magicCastle, unlockedLevel);
        UpdateLevelDisplay(spaceShip, unlockedLevel);
    }

    private void UpdateLevelDisplay(LevelVisuals level, int unlockedLevel)
    {
        bool completed = level.levelNumber < unlockedLevel;
        bool uncompleted = level.levelNumber == unlockedLevel;
        bool locked = level.levelNumber > unlockedLevel;

        if (level.completed != null)
            level.completed.SetActive(completed);

        if (level.uncompleted != null)
            level.uncompleted.SetActive(uncompleted);

        if (level.locked != null)
            level.locked.SetActive(locked);
    }

    // Sélectionner un niveau
    private void SelectLevel(int levelNumber)
    {
        if (levelNumber > HighscoreStore.UnlockedLevel)
        {
            Debug.LogWarning("Ce niveau est verrouillé !");
            return;
        }

        selectedLevel = levelNumber;

        if (levelContinueButton != null)
            levelContinueButton.interactable = true;

        Debug.Log("Niveau sélectionné : EP_0" + levelNumber);
    }

    // Passer au choix de difficulté
    private void ContinueToDifficulty()
    {
        if (selectedLevel == 0) return;

        PlayerPrefs.SetInt("SelectedLevel", selectedLevel);
        PlayerPrefs.Save();

        ShowDifficultyChoice();
    }

    // --------------------------------------------------
    // GESTION DE LA DIFFICULTÉ
    // --------------------------------------------------

    // Actualiser les couleurs selon le niveau sélectionné
    private void UpdateDifficultyColors()
    {
        Color levelColor;

        switch (selectedLevel)
        {
            case 1:
                levelColor = militaryBaseColor;
                break;

            case 2:
                levelColor = magicCastleColor;
                break;

            case 3:
                levelColor = spaceShipColor;
                break;

            default:
                Debug.LogWarning("Couleur du niveau introuvable !");
                return;
        }

        UpdateDifficultyVisual(easy, levelColor);
        UpdateDifficultyVisual(medium, levelColor);
        UpdateDifficultyVisual(hard, levelColor);
    }

    // Modifier la couleur normale du bouton et la couleur du texte
    private void UpdateDifficultyVisual(
        DifficultyVisuals difficulty,
        Color color)
    {
        if (difficulty == null) return;

        // Modifier la Normal Color du bouton
        if (difficulty.button != null)
        {
            ColorBlock colors = difficulty.button.colors;
            colors.normalColor = color;
            difficulty.button.colors = colors;
        }

        // Modifier la Vertex Color du texte
        if (difficulty.buttonText != null)
        {
            difficulty.buttonText.color = color;
        }
    }

    public void SelectEasyMode()
    {
        selectedDifficulty = "Easy";
        Debug.Log("Difficulté sélectionnée : Easy");
    }

    public void SelectMediumMode()
    {
        selectedDifficulty = "Medium";
        Debug.Log("Difficulté sélectionnée : Medium");
    }

    public void SelectHardMode()
    {
        selectedDifficulty = "Hard";
        Debug.Log("Difficulté sélectionnée : Hard");
    }

    // --------------------------------------------------
    // CHARGEMENT DU NIVEAU
    // --------------------------------------------------

    public void ContinueGame()
    {
        if (selectedLevel == 0)
        {
            Debug.LogWarning("Aucun niveau sélectionné !");
            return;
        }

        if (selectedDifficulty == "")
        {
            Debug.LogWarning("Veuillez sélectionner une difficulté !");
            return;
        }

        // Sauvegarder les choix du joueur
        PlayerPrefs.SetInt("SelectedLevel", selectedLevel);
        PlayerPrefs.SetString("Difficulty", selectedDifficulty);
        PlayerPrefs.Save();

        // Déterminer la scène à charger
        string sceneToLoad = selectedLevel switch
        {
            1 => episode1Scene,
            2 => episode2Scene,
            3 => episode3Scene,
            _ => null
        };

        if (string.IsNullOrEmpty(sceneToLoad))
        {
            Debug.LogError("Numéro de niveau invalide !");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneToLoad))
        {
            Debug.LogError(
                "La scène " + sceneToLoad +
                " n'est pas présente dans le Build Profile."
            );
            return;
        }

        Debug.Log(
            "Chargement de " + sceneToLoad +
            " en difficulté " + selectedDifficulty
        );

        SceneManager.LoadScene(sceneToLoad);
    }
}
