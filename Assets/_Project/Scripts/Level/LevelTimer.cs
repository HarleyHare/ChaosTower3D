// ------------------------------------------------------------
// Fichier : LevelTimer.cs
// Autrice : SS — créé le 04/12/2026
// Modifs  : 04/12/2026 SS — affichage PAR, un PAR par difficulté, bonus de temps
//           11/12/2026 SS — difficulté lue dans le choix du menu (PlayerPrefs « Difficulty »)
// Rôle    : chronomètre du niveau. Démarre au lancement, se met en
//           pause avec le jeu (Time.timeScale = 0) et s'arrête quand
//           le joueur meurt ou atteint la sortie. Affiche alors le
//           temps passé (provisoire, en attendant les vrais écrans
//           Victoire / Game Over qui pourront lire LevelTimer.Instance).
// À mettre sur un objet vide de la scène, ou sur le Canvas.
// ------------------------------------------------------------
using System;
using ChaosTower.Player;
using TMPro;
using UnityEngine;

namespace ChaosTower.Level
{
    public class LevelTimer : MonoBehaviour
    {
        public static LevelTimer Instance { get; private set; }

        [Header("Affichage pendant le jeu (facultatif)")]
        [Tooltip("Texte du temps écoulé, mis à jour en continu (ex. « 01:47 »).")]
        [SerializeField] private TMP_Text liveText;
        [Tooltip("Texte du temps de référence (ex. « / PAR 04:00 »). Vide = pas affiché.")]
        [SerializeField] private TMP_Text parText;
        [Tooltip("Ce qui est écrit avant le temps de référence.")]
        [SerializeField] private string parPrefix = "/ PAR ";
        [Tooltip("Couleur du temps quand il dépasse le temps de référence (le bonus est perdu).")]
        [SerializeField] private Color overParColor = new Color(1f, 0.45f, 0.45f);

        [Header("Affichage à la fin (provisoire)")]
        [Tooltip("Panneau à montrer quand le niveau s'arrête (caché au départ).")]
        [SerializeField] private GameObject resultPanel;
        [Tooltip("Texte où écrire le résultat.")]
        [SerializeField] private TMP_Text resultText;
        [Header("Temps de référence (PAR), en secondes")]
        [Tooltip("Un par difficulté : 0 = Facile, 1 = Normal, 2 = Difficile. 0 = pas de temps de référence.")]
        [SerializeField] private float[] parTimes = { 240f, 240f, 240f };

        /// <summary>Difficulté choisie dans le menu (0 Facile, 1 Normal, 2 Difficile). Le menu la règle avant de charger le niveau.</summary>
        public static int Difficulty = 1;

        private Color _liveColor = Color.white;

        /// <summary>Le chrono vient de s'arrêter : (temps en secondes, true si victoire).</summary>
        public event Action<float, bool> Stopped;

        public float Elapsed { get; private set; }
        public bool IsRunning { get; private set; } = true;
        public float ParTime => parTimes != null && parTimes.Length > 0 ? parTimes[Mathf.Clamp(Difficulty, 0, parTimes.Length - 1)] : 0f;
        /// <summary>Points de bonus façon Wolfenstein : 500 par seconde gagnée sur le temps de référence.</summary>
        public int TimeBonus => ParTime > 0f ? Mathf.Max(0, Mathf.FloorToInt(ParTime - Elapsed)) * 500 : 0;

        private void Awake()
        {
            Instance = this;
            // difficulté choisie dans le menu (MenuNavigation l'enregistre en texte : Easy / Medium / Hard)
            switch (PlayerPrefs.GetString("Difficulty", "Medium"))
            {
                case "Easy": Difficulty = 0; break;
                case "Hard": Difficulty = 2; break;
                default: Difficulty = 1; break;
            }
            if (resultPanel != null) resultPanel.SetActive(false);
            if (liveText != null) _liveColor = liveText.color;
            if (parText != null)
            {
                parText.gameObject.SetActive(ParTime > 0f);
                parText.text = parPrefix + Format(ParTime);
            }
        }

        private void OnEnable()
        {
            PlayerHealth.PlayerDied += OnDied;
            LevelExit.LevelCompleted += OnCompleted;
        }

        private void OnDisable()
        {
            PlayerHealth.PlayerDied -= OnDied;
            LevelExit.LevelCompleted -= OnCompleted;
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!IsRunning) return;
            Elapsed += Time.deltaTime;            // s'arrête tout seul quand le jeu est en pause
            if (liveText != null)
            {
                liveText.text = Format(Elapsed);
                liveText.color = ParTime > 0f && Elapsed > ParTime ? overParColor : _liveColor;
            }
        }

        private void OnDied() => Stop(false);
        private void OnCompleted() => Stop(true);

        /// <summary>Arrête le chrono et affiche le résultat.</summary>
        public void Stop(bool victory)
        {
            if (!IsRunning) return;
            IsRunning = false;
            if (liveText != null) liveText.text = Format(Elapsed);
            if (resultText != null)
            {
                string title = victory ? "NIVEAU TERMINÉ" : "VOUS ÊTES MORT";
                string par = ParTime > 0f ? $"   PAR {Format(ParTime)}" : "";
                string bonus = victory && TimeBonus > 0 ? $"\nBONUS TEMPS  +{TimeBonus}" : "";
                resultText.text = $"{title}\nTEMPS  {Format(Elapsed)}{par}{bonus}";
            }
            if (resultPanel != null) resultPanel.SetActive(true);
            Stopped?.Invoke(Elapsed, victory);
        }

        /// <summary>Remet le chrono à zéro et le relance (nouvelle vie, recommencer).</summary>
        public void Restart()
        {
            Elapsed = 0f;
            IsRunning = true;
            if (resultPanel != null) resultPanel.SetActive(false);
        }

        /// <summary>Secondes → « 03:12 » (ou « 1:03:12 » au-delà d'une heure).</summary>
        public static string Format(float seconds)
        {
            var t = TimeSpan.FromSeconds(Mathf.Max(0f, seconds));
            return t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{t.Minutes:00}:{t.Seconds:00}";
        }
    }
}
