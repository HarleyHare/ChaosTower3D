// ------------------------------------------------------------
// Fichier : GameEndScreen.cs
// Autrice : SS — créé le 11/12/2026
// Rôle    : écran de fin de partie : « ESCAPED » (EP03 fini) ou
//           « GAME OVER » (plus de vies). Affiche le score final,
//           demande le pseudo si le score entre dans le top
//           (HighscoreNameEntry), montre le top 10 (HighscoreBoard),
//           puis REPLAY (nouvelle partie à l'étage 1) ou BACK TO MENU.
// Appels :
//   ShowEscaped()  — par LevelCompleteScreen (NEXT LEVEL de l'EP03)
//   ShowGameOver() — plus tard, quand le joueur n'a plus de vies
// 12/12/2026 SS : petit texte « NEW HIGHSCORE ! » sous le score après le pseudo,
//           tableau mis à jour avec la nouvelle ligne en couleur.
// À mettre sur le Canvas. Le panneau (Panel Root) est caché au lancement.
// ------------------------------------------------------------
using System.Text.RegularExpressions;
using ChaosTower.Level;
using ChaosTower.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ChaosTower.UI
{
    public class GameEndScreen : MonoBehaviour
    {
        [Header("Écran")]
        [SerializeField] private GameObject panelRoot;
        [Tooltip("« ESCAPED » ou « GAME OVER »")]
        [SerializeField] private TMP_Text titleText;
        [Tooltip("Score final, sous le titre")]
        [SerializeField] private TMP_Text scoreText;
        [Tooltip("Petit texte sous le score, affiché après le pseudo : « NEW HIGHSCORE ! » ou « 3RD PLACE ! »")]
        [SerializeField] private TMP_Text newHighscoreText;

        [Header("Titre selon la fin")]
        [SerializeField] private string escapedTitle = "ESCAPED";
        [SerializeField] private Color escapedColor = new Color32(40, 200, 60, 255);
        [SerializeField] private string gameOverTitle = "GAME OVER";
        [SerializeField] private Color gameOverColor = new Color32(230, 30, 40, 255);

        [Header("Highscores")]
        [Tooltip("Cadre du pseudo (affiché seulement si le score entre dans le top)")]
        [SerializeField] private HighscoreNameEntry nameEntry;
        [Tooltip("Tableau des 10 meilleurs (mis à jour après le pseudo)")]
        [SerializeField] private HighscoreBoard board;

        [Header("Boutons")]
        [SerializeField] private Button replayButton;
        [SerializeField] private Button menuButton;
        [Tooltip("Scène chargée par REPLAY (le premier étage)")]
        [SerializeField] private string firstLevelScene = "EP_01";
        [Tooltip("Scène du menu principal")]
        [SerializeField] private string menuScene = "Game-menu";

        private bool _shown;

        private void Awake()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            if (replayButton != null) replayButton.onClick.AddListener(Replay);
            if (menuButton != null) menuButton.onClick.AddListener(BackToMenu);
        }

        public void ShowEscaped() => Show(true);
        public void ShowGameOver() => Show(false);

        private void Show(bool escaped)
        {
            if (_shown) return;
            _shown = true;

            // jeu figé, souris libre (l'écran de fin d'étage l'a déjà fait pour ESCAPED)
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            GameObject player = GameObject.FindWithTag("Player");
            PlayerScore score = player != null ? player.GetComponent<PlayerScore>() : FindAnyObjectByType<PlayerScore>();
            int points = score != null ? score.Score : 0;
            float time = score != null ? score.RunTime : 0f;

            if (titleText != null)
            {
                titleText.text = escaped ? escapedTitle : gameOverTitle;
                titleText.color = escaped ? escapedColor : gameOverColor;
            }
            if (scoreText != null) scoreText.text = points.ToString();

            if (newHighscoreText != null) newHighscoreText.gameObject.SetActive(false);
            if (panelRoot != null) panelRoot.SetActive(true);
            if (board != null) board.Highlight(-1);

            // boutons bloqués pendant la saisie du pseudo
            SetButtons(false);
            if (nameEntry != null) nameEntry.Ask(points, CurrentLevel(), time, AfterName);
            else AfterName();
        }

        private void AfterName()
        {
            int rank = nameEntry != null ? nameEntry.LastRank : -1;
            if (board != null) board.Highlight(rank);             // tableau à jour, nouvelle ligne en couleur
            if (newHighscoreText != null && rank >= 0)
            {
                newHighscoreText.text = rank == 0 ? "NEW HIGHSCORE !" : $"{HighscoreNameEntry.Ordinal(rank + 1)} PLACE !";
                newHighscoreText.gameObject.SetActive(true);
            }
            SetButtons(true);
            if (replayButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(replayButton.gameObject);   // manette : Croix = rejouer
        }

        /// <summary>REPLAY : nouvelle partie à l'étage 1 (score, vies et temps remis à zéro).</summary>
        public void Replay() => Load(firstLevelScene);

        /// <summary>BACK TO MENU : retour au menu principal.</summary>
        public void BackToMenu() => Load(menuScene);

        private static void Load(string scene)
        {
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogWarning($"[GameEndScreen] La scène « {scene} » n'est pas dans File > Build Profiles > Scene List.");
                return;
            }
            PlayerScore.ResetCarry();
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(scene);
        }

        private void SetButtons(bool on)
        {
            if (replayButton != null) replayButton.interactable = on;
            if (menuButton != null) menuButton.interactable = on;
        }

        private static int CurrentLevel()
        {
            Match m = Regex.Match(SceneManager.GetActiveScene().name, @"\d+");
            return m.Success ? int.Parse(m.Value) : 1;
        }
    }
}
