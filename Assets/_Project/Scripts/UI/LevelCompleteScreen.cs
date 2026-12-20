// ------------------------------------------------------------
// Fichier : LevelCompleteScreen.cs
// Autrice : SS — créé le 07/12/2026
// Rôle    : écran « LEVEL X - Completed » façon Wolfenstein.
//           Quand le joueur passe la sortie (LevelExit.LevelCompleted),
//           le jeu se fige et l'écran affiche :
//             ennemis tués, secrets découverts, trésors trouvés (en %),
//             temps / PAR, bonus de temps, score du niveau, score total.
//           Bonus Wolfenstein : +10 000 pour chaque 100 %, 500 points
//           par seconde gagnée sur le PAR (LevelTimer.TimeBonus).
//           NEXT LEVEL charge l'étage suivant (score et vies gardés),
//           MENU revient au menu (nouvelle partie).
// 09/12/2026 SS : murs secrets qui se poussent l'un l'autre (« jaune, sol,
//           jaune ») = un seul secret dans le pourcentage.
// 09/12/2026 SS : God Mode = pas de bonus de temps (le reste est compté).
// 11/12/2026 SS : MENU termine la partie : pseudo demandé si c'est un
//           highscore (HighscoreNameEntry) ; l'étage suivant est débloqué.
// 11/12/2026 SS : dernier étage : NEXT LEVEL ouvre l'écran ESCAPED (Escaped Screen).
// 19/12/2026 SS : NEXT LEVEL garde aussi les munitions (PlayerInventory).
// 19/12/2026 SS : trésors et secrets comptés une image après le départ
//           (après la création de la carte par DifficultyMapLoader).
// À mettre sur le Canvas. Le panneau de l'écran (Panel Root) est
// caché au lancement et montré à la fin du niveau.
// ------------------------------------------------------------
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using ChaosTower.Player;
using ChaosTower.Enemies;
using ChaosTower.Powers;
using ChaosTower.Save;
using ChaosTower.UI;
using ChaosTower.Weapons;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ChaosTower.Level
{
    public class LevelCompleteScreen : MonoBehaviour
    {
        [Header("Écran")]
        [Tooltip("L'objet qui contient tout l'écran (fond, cadre, textes, boutons). Caché au lancement.")]
        [SerializeField] private GameObject panelRoot;
        [Tooltip("« LEVEL 1 - Completed »")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private string titleFormat = "LEVEL {0} - Completed";
        [Tooltip("Numéro du niveau dans le titre. 0 = lu dans le nom de la scène (EP_02 → 2).")]
        [SerializeField] private int levelNumber = 0;

        [Header("Lignes (colonne du milieu = valeur, colonne de droite = bonus)")]
        [SerializeField] private TMP_Text enemiesValue;
        [SerializeField] private TMP_Text enemiesBonus;
        [SerializeField] private TMP_Text secretsValue;
        [SerializeField] private TMP_Text secretsBonus;
        [SerializeField] private TMP_Text treasureValue;
        [SerializeField] private TMP_Text treasureBonus;
        [Tooltip("« 03:12 »")]
        [SerializeField] private TMP_Text timeValue;
        [Tooltip("« PAR 04:00 »")]
        [SerializeField] private TMP_Text parValue;
        [Tooltip("« 48S » : secondes gagnées sur le PAR")]
        [SerializeField] private TMP_Text timeBonusValue;
        [Tooltip("« +24 000 »")]
        [SerializeField] private TMP_Text timeBonusPoints;
        [SerializeField] private TMP_Text levelScoreText;
        [SerializeField] private TMP_Text totalScoreText;

        [Header("Boutons")]
        [SerializeField] private Button nextButton;
        [SerializeField] private Button menuButton;
        [Tooltip("Scène chargée par NEXT LEVEL (ex. EP_02). Vide = la scène suivante dans les Build Settings.")]
        [SerializeField] private string nextScene = "";
        [Tooltip("Scène du menu principal.")]
        [SerializeField] private string menuScene = "Game-menu";
        [Tooltip("Cadre « NEW HIGHSCORE ! » : MENU termine la partie, le pseudo est demandé si le score entre dans le top.")]
        [SerializeField] private HighscoreNameEntry nameEntry;
        [Tooltip("Dernier étage seulement (EP03) : NEXT LEVEL ouvre cet écran ESCAPED au lieu de charger une scène.")]
        [SerializeField] private GameEndScreen escapedScreen;

        [Header("Réglages")]
        [Tooltip("Points pour 100 % d'ennemis, de secrets ou de trésors (Wolfenstein : 10 000).")]
        [SerializeField] private int perfectBonus = 10000;
        [Tooltip("Petite attente avant l'écran, en secondes (le joueur voit qu'il a passé la sortie).")]
        [SerializeField] private float delay = 0.4f;

        private PlayerScore _score;
        private int _scoreAtStart;
        private int _treasuresTotal;
        private readonly List<List<SecretWall>> _secrets = new List<List<SecretWall>>();   // un groupe = un secret
        private bool _shown;
        private bool _leaving;

        private static readonly NumberFormatInfo Spaces = new NumberFormatInfo { NumberGroupSeparator = " " };

        private void Awake()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            if (nextButton != null) nextButton.onClick.AddListener(LoadNext);
            if (menuButton != null) menuButton.onClick.AddListener(LoadMenu);
        }

        private void OnEnable() => LevelExit.LevelCompleted += OnLevelCompleted;
        private void OnDisable() => LevelExit.LevelCompleted -= OnLevelCompleted;

        private IEnumerator Start()
        {
            // attend une image : la carte de la difficulté est créée par DifficultyMapLoader
            // dans son Start, et il faut qu'elle existe avant de compter trésors et secrets
            yield return null;

            GameObject player = GameObject.FindWithTag("Player");
            _score = player != null ? player.GetComponent<PlayerScore>() : null;
            if (_score == null) _score = FindAnyObjectByType<PlayerScore>();
            _scoreAtStart = _score != null ? _score.Score : 0;

            // ce qu'il y a à trouver dans le niveau, compté au départ
            foreach (var p in FindObjectsByType<ItemPickup>(FindObjectsInactive.Exclude))
                if (p.type == PickupType.Treasure) _treasuresTotal++;
            GroupSecretWalls();
        }

        private void OnLevelCompleted()
        {
            if (_shown) return;
            _shown = true;
            StartCoroutine(Show());
        }

        private IEnumerator Show()
        {
            yield return new WaitForSecondsRealtime(delay);
            FreezeGame();

            // --- pourcentages
            int treasuresLeft = 0;
            foreach (var p in FindObjectsByType<ItemPickup>(FindObjectsInactive.Exclude))
                if (p.type == PickupType.Treasure) treasuresLeft++;
            int secretsFound = 0;
            foreach (var group in _secrets)
                foreach (var w in group)
                    if (w != null && w.Used) { secretsFound++; break; }   // un mur du groupe poussé = secret trouvé

            int bonusTotal = 0;
            ShowRatio(LevelStats.EnemiesKilled, LevelStats.EnemiesTotal, enemiesValue, enemiesBonus, ref bonusTotal);
            ShowRatio(secretsFound, _secrets.Count, secretsValue, secretsBonus, ref bonusTotal);
            ShowRatio(_treasuresTotal - treasuresLeft, _treasuresTotal, treasureValue, treasureBonus, ref bonusTotal);

            // --- temps
            LevelTimer timer = LevelTimer.Instance;
            float elapsed = timer != null ? timer.Elapsed : 0f;
            float par = timer != null ? timer.ParTime : 0f;
            bool god = LevelExit.ByGodMode;                       // God Mode : pas de bonus de temps
            int timeBonus = timer != null && !god ? timer.TimeBonus : 0;
            SetText(timeValue, LevelTimer.Format(elapsed));
            SetText(parValue, par > 0f ? "PAR " + LevelTimer.Format(par) : "");
            SetText(timeBonusValue, god ? "0S" : par > 0f ? $"{Mathf.Max(0, Mathf.FloorToInt(par - elapsed))}S" : "-");
            SetText(timeBonusPoints, timeBonus > 0 ? "+" + Number(Difficulty.ScaleScore(timeBonus)) : "");
            bonusTotal += timeBonus;

            // --- score : les bonus sont ajoutés au vrai score du joueur
            if (_score != null) _score.AddScore(bonusTotal);
            int total = _score != null ? _score.Score : bonusTotal;
            SetText(levelScoreText, Number(total - _scoreAtStart));
            SetText(totalScoreText, Number(total));

            SetText(titleText, string.Format(titleFormat, CurrentLevel));
            HighscoreStore.UnlockLevel(CurrentLevel + 1);          // l'étage suivant devient jouable depuis le menu
            if (panelRoot != null) panelRoot.SetActive(true);

            // manette : le bouton NEXT LEVEL est déjà sélectionné (Croix pour valider)
            if (nextButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(nextButton.gameObject);
        }

        /// <summary>
        /// Regroupe les murs secrets qui se poussent l'un l'autre : alignés sur une ligne
        /// ou une colonne, à 2 cases ou moins (« jaune, jaune » ou « jaune, sol, jaune »).
        /// Chaque groupe compte pour un seul secret.
        /// </summary>
        private void GroupSecretWalls()
        {
            var walls = new List<SecretWall>(FindObjectsByType<SecretWall>(FindObjectsInactive.Exclude));
            var done = new HashSet<SecretWall>();
            foreach (var start in walls)
            {
                if (!done.Add(start)) continue;
                var group = new List<SecretWall> { start };
                for (int i = 0; i < group.Count; i++)          // ajoute les voisins des voisins
                {
                    Collider col = group[i].GetComponent<Collider>();
                    float cell = col != null ? col.bounds.size.x : 3f;
                    foreach (var other in walls)
                    {
                        if (done.Contains(other)) continue;
                        Vector3 d = other.transform.position - group[i].transform.position;
                        bool aligned = Mathf.Abs(d.x) < cell * 0.25f || Mathf.Abs(d.z) < cell * 0.25f;
                        if (aligned && new Vector2(d.x, d.z).magnitude <= cell * 2.1f)
                        {
                            done.Add(other);
                            group.Add(other);
                        }
                    }
                }
                _secrets.Add(group);
            }
        }

        /// <summary>« 67% » et « +10 000 » si 100 %. Rien à trouver dans le niveau : « - ».</summary>
        private void ShowRatio(int found, int total, TMP_Text value, TMP_Text bonus, ref int bonusTotal)
        {
            if (total <= 0)
            {
                SetText(value, "-");
                SetText(bonus, "");
                return;
            }
            int percent = Mathf.FloorToInt(100f * Mathf.Min(found, total) / total);   // 100 % seulement si tout est trouvé
            SetText(value, percent + "%");
            bool perfect = found >= total;
            SetText(bonus, perfect ? "+" + Number(Difficulty.ScaleScore(perfectBonus)) : "");
            if (perfect) bonusTotal += perfectBonus;
        }

        /// <summary>Jeu en pause, joueur bloqué, curseur libre pour cliquer.</summary>
        private void FreezeGame()
        {
            Time.timeScale = 0f;
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                // désactiver PlayerController libère aussi le curseur
                foreach (var c in player.GetComponentsInChildren<PlayerController>()) c.enabled = false;
                foreach (var c in player.GetComponentsInChildren<PlayerInteractor>()) c.enabled = false;
                foreach (var c in player.GetComponentsInChildren<WeaponManager>()) c.enabled = false;
                foreach (var c in player.GetComponentsInChildren<PowerManager>()) c.enabled = false;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        /// <summary>NEXT LEVEL : étage suivant, avec le score et les vies.</summary>
        public void LoadNext()
        {
            if (_leaving) return;
            if (escapedScreen != null)                          // fin du jeu : écran ESCAPED
            {
                _leaving = true;
                if (panelRoot != null) panelRoot.SetActive(false);
                escapedScreen.ShowEscaped();
                return;
            }
            if (_score != null) _score.CarryToNextLevel();
            var inventory = FindAnyObjectByType<PlayerInventory>();
            if (inventory != null) inventory.CarryAmmoToNextLevel();   // munitions gardées
            if (!string.IsNullOrEmpty(nextScene))
            {
                Load(nextScene);
                return;
            }
            int next = SceneManager.GetActiveScene().buildIndex + 1;
            if (next < SceneManager.sceneCountInBuildSettings)
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(next);
            }
            else Debug.LogWarning("[LevelCompleteScreen] Pas de scène après celle-ci dans les Build Settings : remplis Next Scene.");
        }

        /// <summary>MENU : la partie s'arrête ici. Highscore → pseudo demandé, puis retour au menu.</summary>
        public void LoadMenu()
        {
            if (_leaving) return;
            _leaving = true;

            int score = _score != null ? _score.Score : 0;
            float time = _score != null ? _score.RunTime : 0f;
            if (nameEntry != null) nameEntry.Ask(score, CurrentLevel, time, GoToMenu);
            else GoToMenu();
        }

        private void GoToMenu()
        {
            PlayerScore.ResetCarry();
            if (!Load(menuScene)) _leaving = false;           // pas de scène Menu : on reste sur l'écran
        }

        private int CurrentLevel => levelNumber > 0 ? levelNumber : LevelFromScene();

        private static bool Load(string scene)
        {
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogWarning($"[LevelCompleteScreen] La scène « {scene} » n'est pas dans File > Build Profiles > Scene List.");
                return false;
            }
            Time.timeScale = 1f;
            SceneManager.LoadScene(scene);
            return true;
        }

        private static string Number(int n) => n.ToString("#,0", Spaces);   // 24000 → « 24 000 »
        private static void SetText(TMP_Text t, string value) { if (t != null) t.text = value; }

        private static int LevelFromScene()
        {
            Match m = Regex.Match(SceneManager.GetActiveScene().name, @"\d+");
            return m.Success ? int.Parse(m.Value) : 1;
        }
    }
}