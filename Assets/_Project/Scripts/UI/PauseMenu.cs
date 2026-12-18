// ------------------------------------------------------------
// Fichier : PauseMenu.cs
// Autrice : SS — créé le 09/12/2026
// Rôle    : écran de pause. Échap (clavier) ou Options (manette)
//           ouvre et ferme la pause : jeu figé, sons coupés, joueur
//           bloqué, curseur libre. Boutons :
//             CONTINUE       reprend la partie
//             OPTIONS        ouvre le panneau d'options (volumes) ; RETOUR ou Échap revient à la pause
//             RESTART LEVEL  recommence l'étage avec le score du début de l'étage
//             GOD MODE       gagne le niveau tout de suite (LevelExit.Complete)
//             QUIT GAME      quitte le jeu (ou charge Quit Scene si elle est remplie)
//           Bandeau du bas : « LEVEL 1 - MEDIUM » et « TIME : 02:45 - SCORE : 3200 ».
// 14/12/2026 SS : pas de pause pendant la page d'entrée d'étage (LevelIntroScreen).
// 18/12/2026 SS : bouton OPTIONS actif (panneau d'options dans l'étage).
// À mettre sur le Canvas. Le panneau (Panel Root) est caché au lancement.
// ------------------------------------------------------------
using ChaosTower.Level;
using ChaosTower.Player;
using ChaosTower.Powers;
using ChaosTower.Weapons;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ChaosTower.UI
{
    public class PauseMenu : MonoBehaviour
    {
        [Header("Références")]
        [Tooltip("Fichier d'actions ChaosTowerControls (action Player/Pause : Échap, Options)")]
        [SerializeField] private InputActionAsset controls;
        [Tooltip("L'objet qui contient tout l'écran de pause. Caché au lancement.")]
        [SerializeField] private GameObject panelRoot;

        [Header("Boutons")]
        [SerializeField] private Button continueButton;
        [SerializeField] private Button optionsButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button godModeButton;
        [SerializeField] private Button quitButton;

        [Header("Options")]
        [Tooltip("Panneau d'options affiché par OPTIONS (copie du panneau Options du menu). Vide = bouton grisé.")]
        [SerializeField] private GameObject optionsPanel;
        [Tooltip("Bouton RETOUR du panneau d'options (revient à la pause)")]
        [SerializeField] private Button optionsBackButton;

        [Header("Bandeau du bas")]
        [Tooltip("« LEVEL 1 - MEDIUM »")]
        [SerializeField] private TMP_Text levelText;
        [Tooltip("« TIME : 02:45 - SCORE : 3200 »")]
        [SerializeField] private TMP_Text statusText;
        [Tooltip("Nom des difficultés : 0 Facile, 1 Normal, 2 Difficile (LevelTimer.Difficulty)")]
        [SerializeField] private string[] difficultyNames = { "EASY", "MEDIUM", "HARD" };

        [Header("Quitter")]
        [Tooltip("Vide = quitter le jeu. Sinon, scène chargée par QUIT GAME (ex. Menu quand elle existera).")]
        [SerializeField] private string quitScene = "";

        /// <summary>Le jeu est en pause (les autres scripts peuvent le lire).</summary>
        public static bool IsPaused { get; private set; }

        private InputAction _pauseAction;
        private GameObject _player;
        private PlayerHealth _health;
        private PlayerScore _score;

        private void Awake()
        {
            IsPaused = false;
            if (panelRoot != null) panelRoot.SetActive(false);
            _pauseAction = controls != null ? controls.FindActionMap("Player", true).FindAction("Pause", true) : null;
            if (_pauseAction == null) Debug.LogWarning("[PauseMenu] Glisse ChaosTowerControls dans le champ Controls.");

            if (continueButton != null) continueButton.onClick.AddListener(Resume);
            if (restartButton != null) restartButton.onClick.AddListener(Restart);
            if (godModeButton != null) godModeButton.onClick.AddListener(GodMode);
            if (quitButton != null) quitButton.onClick.AddListener(Quit);
            if (optionsPanel != null) optionsPanel.SetActive(false);
            if (optionsButton != null)
            {
                optionsButton.interactable = optionsPanel != null;
                optionsButton.onClick.AddListener(ShowOptions);
            }
            if (optionsBackButton != null) optionsBackButton.onClick.AddListener(HideOptions);
        }

        private void Start()
        {
            _player = GameObject.FindWithTag("Player");
            if (_player != null)
            {
                _health = _player.GetComponent<PlayerHealth>();
                _score = _player.GetComponent<PlayerScore>();
            }
            _pauseAction?.Enable();
        }

        private void OnDestroy()
        {
            // ne jamais laisser le jeu figé en changeant de scène
            if (IsPaused) { Time.timeScale = 1f; AudioListener.pause = false; IsPaused = false; }
        }

        private void Update()
        {
            if (_pauseAction == null || !_pauseAction.WasPressedThisFrame()) return;
            if (optionsPanel != null && optionsPanel.activeSelf) { HideOptions(); return; }   // Échap dans les options : retour à la pause
            if (IsPaused) { Resume(); return; }
            // pas de pause sur l'écran de fin ni quand le joueur est mort
            if (LevelIntroScreen.IsOpen || LevelExit.IsCompleted || (_health != null && _health.IsDead)) return;
            Pause();
        }

        public void Pause()
        {
            IsPaused = true;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            SetPlayerControls(false);
            _pauseAction?.Enable();               // la carte Player est coupée avec le joueur : Échap doit rester actif

            RefreshFooter();
            if (panelRoot != null) panelRoot.SetActive(true);
            if (continueButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(continueButton.gameObject);   // manette : Croix = continuer
        }

        /// <summary>OPTIONS : cache la pause et montre le panneau d'options.</summary>
        public void ShowOptions()
        {
            if (optionsPanel == null) return;
            if (panelRoot != null) panelRoot.SetActive(false);
            optionsPanel.SetActive(true);
            AudioListener.pause = false;          // on entend l'effet des réglages de volume
            if (optionsBackButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(optionsBackButton.gameObject);
        }

        /// <summary>RETOUR : referme les options et revient à la pause.</summary>
        public void HideOptions()
        {
            if (optionsPanel != null) optionsPanel.SetActive(false);
            AudioListener.pause = true;
            if (panelRoot != null) panelRoot.SetActive(true);
            if (optionsButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(optionsButton.gameObject);
        }

        public void Resume()
        {
            if (optionsPanel != null) optionsPanel.SetActive(false);
            if (panelRoot != null) panelRoot.SetActive(false);
            IsPaused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SetPlayerControls(true);              // PlayerController reverrouille le curseur
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        /// <summary>RESTART LEVEL : recharge l'étage. Le score repart de celui du début de l'étage.</summary>
        public void Restart()
        {
            Unfreeze();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>GOD MODE : le niveau est gagné tout de suite (l'écran de fin s'affiche).</summary>
        public void GodMode()
        {
            Resume();
            LevelExit.Complete(godMode: true);         // pas de bonus de temps
        }

        /// <summary>QUIT GAME : quitte le jeu, ou charge Quit Scene si elle est remplie.</summary>
        public void Quit()
        {
            if (!string.IsNullOrEmpty(quitScene))
            {
                if (Application.CanStreamedLevelBeLoaded(quitScene))
                {
                    Unfreeze();
                    PlayerScore.ResetCarry();
                    SceneManager.LoadScene(quitScene);
                    return;
                }
                Debug.LogWarning($"[PauseMenu] La scène « {quitScene} » n'est pas dans la Scene List : on quitte le jeu.");
            }
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;   // dans l'éditeur : arrête le Play
#else
            Application.Quit();
#endif
        }

        private void Unfreeze()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        /// <summary>Bloque ou débloque le joueur (déplacement, regard, tir, pouvoir, portes).</summary>
        private void SetPlayerControls(bool on)
        {
            if (_player == null) return;
            foreach (var c in _player.GetComponentsInChildren<PlayerController>()) c.enabled = on;
            foreach (var c in _player.GetComponentsInChildren<PlayerInteractor>()) c.enabled = on;
            foreach (var c in _player.GetComponentsInChildren<WeaponManager>()) c.enabled = on;
            foreach (var c in _player.GetComponentsInChildren<PowerManager>()) c.enabled = on;
            if (!on)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void RefreshFooter()
        {
            int level = 1;
            var m = System.Text.RegularExpressions.Regex.Match(SceneManager.GetActiveScene().name, @"\d+");
            if (m.Success) level = int.Parse(m.Value);
            int d = Mathf.Clamp(LevelTimer.Difficulty, 0, difficultyNames.Length - 1);
            if (levelText != null) levelText.text = $"LEVEL {level} - {(difficultyNames.Length > 0 ? difficultyNames[d] : "")}";

            float time = LevelTimer.Instance != null ? LevelTimer.Instance.Elapsed : 0f;
            int score = _score != null ? _score.Score : 0;
            if (statusText != null) statusText.text = $"TIME : {LevelTimer.Format(time)} - SCORE : {score}";
        }
    }
}
