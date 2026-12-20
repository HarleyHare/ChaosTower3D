// ------------------------------------------------------------
// Fichier : PlayerScore.cs
// Autrice : SS — créé le 28/11/2026
// Rôle    : score et vies du joueur. Les trésors ajoutent des points,
//           la sphère 1-UP ajoute une vie. Le HUD s'abonne aux
//           événements. Retirer une vie à la mort reste au GameManager
//           de Mila (il appelle LoseLife quand PlayerHealth.PlayerDied).
// 07/12/2026 SS : score et vies gardés d'un niveau à l'autre
//           (CarryToNextLevel / ResetCarry), en attendant le GameManager.
// 09/12/2026 SS : remis à zéro à chaque Play (le projet ne recharge pas
//           les variables static entre deux Play : Enter Play Mode Options).
// 11/12/2026 SS : temps total de la partie (RunTime) pour les highscores.
// À mettre sur le Player, à côté de PlayerInventory.
// ------------------------------------------------------------
using System;
using ChaosTower.Level;
using ChaosTower.Enemies;
using UnityEngine;

namespace ChaosTower.Player
{
    public class PlayerScore : MonoBehaviour
    {
        [Header("Départ (MGDD)")]
        [Range(0, 9)] [SerializeField] private int startLives = 3;
        [Tooltip("Vies maximum (1-UP sans effet au-delà, sauf le soin et les munitions)")]
        [Range(1, 9)] [SerializeField] private int maxLives = 9;
        [Tooltip("Une vie bonus tous les … points (MGDD : 40 000)")]
        [SerializeField] private int bonusLifeEvery = 40000;

        private int _score;
        private int _lives;

        // gardés entre deux scènes (static = survit au chargement du niveau suivant)
        private static int _carriedScore;
        private static int _carriedLives = -1;     // -1 = nouvelle partie : startLives
        private static float _carriedTime;         // temps des étages déjà finis, en secondes

        /// <summary>Nouveau score. Le HUD s'y abonne.</summary>
        public event Action<int> ScoreChanged;
        /// <summary>Nouveau nombre de vies. Le HUD s'y abonne.</summary>
        public event Action<int> LivesChanged;

        public int Score => _score;
        public int Lives => _lives;
        /// <summary>Temps total de la partie : étages déjà finis + chrono de l'étage en cours.</summary>
        public float RunTime => _carriedTime + (LevelTimer.Instance != null ? LevelTimer.Instance.Elapsed : 0f);

        private void Awake()
        {
            _score = _carriedScore;
            _lives = _carriedLives >= 0 ? _carriedLives : StartLivesForDifficulty();
        }

        /// <summary>À appeler juste avant de charger le niveau suivant : score et vies sont repris là-bas.</summary>
        public void CarryToNextLevel()
        {
            _carriedScore = _score;
            _carriedLives = _lives;
            _carriedTime = RunTime;
        }

        /// <summary>Vies de départ selon la difficulté du menu (MGDD : 5 / 3 / 1).</summary>
        private int StartLivesForDifficulty()
        {
            switch (PlayerPrefs.GetString("Difficulty", "Medium"))
            {
                case "Easy": return 5;
                case "Hard": return 1;
                default: return startLives;
            }
        }

        /// <summary>Chaque Play repart d'une nouvelle partie, même sans rechargement du domaine.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => ResetCarry();

        /// <summary>Nouvelle partie (retour au menu) : score à 0 et vies de départ.</summary>
        public static void ResetCarry()
        {
            _carriedScore = 0;
            _carriedLives = -1;
            _carriedTime = 0f;
        }

        private void Start()
        {
            // valeurs initiales pour le HUD
            ScoreChanged?.Invoke(_score);
            LivesChanged?.Invoke(_lives);
        }

        public void AddScore(int points)
        {
            if (points <= 0) return;
            points = Difficulty.ScaleScore(points);   // MGDD : ×0,5 / ×1 / ×2 selon la difficulté
            int before = _score / bonusLifeEvery;
            _score += points;
            ScoreChanged?.Invoke(_score);
            for (int i = before; i < _score / bonusLifeEvery; i++) AddLife();   // vie bonus tous les 40 000 points (max 9)
        }

        /// <summary>Ajoute une vie. Renvoie false si le maximum est atteint.</summary>
        public bool AddLife()
        {
            if (_lives >= maxLives) return false;
            _lives++;
            LivesChanged?.Invoke(_lives);
            return true;
        }

        /// <summary>Retire une vie (appelé par le GameManager à la mort). Renvoie false s'il n'en restait plus : Game Over.</summary>
        public bool LoseLife()
        {
            if (_lives <= 0) return false;
            _lives--;
            LivesChanged?.Invoke(_lives);
            return true;
        }
    }
}
