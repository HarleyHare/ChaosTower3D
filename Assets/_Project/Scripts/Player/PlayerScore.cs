// ------------------------------------------------------------
// Fichier : PlayerScore.cs
// Autrice : SS — créé le 28/11/2026
// Rôle    : score et vies du joueur. Les trésors ajoutent des points,
//           la sphère 1-UP ajoute une vie. Le HUD s'abonne aux
//           événements. Retirer une vie à la mort reste au GameManager
//           de Mila (il appelle LoseLife quand PlayerHealth.PlayerDied).
// À mettre sur le Player, à côté de PlayerInventory.
// ------------------------------------------------------------
using System;
using UnityEngine;

namespace ChaosTower.Player
{
    public class PlayerScore : MonoBehaviour
    {
        [Header("Départ (MGDD)")]
        [Range(0, 9)] [SerializeField] private int startLives = 3;
        [Tooltip("Vies maximum (1-UP sans effet au-delà, sauf le soin et les munitions)")]
        [Range(1, 9)] [SerializeField] private int maxLives = 9;

        private int _score;
        private int _lives;

        /// <summary>Nouveau score. Le HUD s'y abonne.</summary>
        public event Action<int> ScoreChanged;
        /// <summary>Nouveau nombre de vies. Le HUD s'y abonne.</summary>
        public event Action<int> LivesChanged;

        public int Score => _score;
        public int Lives => _lives;

        private void Awake() => _lives = startLives;

        private void Start()
        {
            // valeurs initiales pour le HUD
            ScoreChanged?.Invoke(_score);
            LivesChanged?.Invoke(_lives);
        }

        public void AddScore(int points)
        {
            if (points <= 0) return;
            _score += points;
            ScoreChanged?.Invoke(_score);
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
