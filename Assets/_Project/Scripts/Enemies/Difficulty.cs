// ------------------------------------------------------------
// Fichier : Difficulty.cs
// Autrice : EL — créé le 12/12/2026
// Rôle    : multiplicateur des dégâts des ennemis selon la
//           difficulté du menu (MGDD : ×0,5 / ×1 / ×1,5).
//           Le nombre d'ennemis, lui, vient des 3 cartes.
// ------------------------------------------------------------
using UnityEngine;

namespace ChaosTower.Enemies
{
    public static class Difficulty
    {
        public static float DamageMultiplier
        {
            get
            {
                switch (PlayerPrefs.GetString("Difficulty", "Medium"))
                {
                    case "Easy": return 0.5f;
                    case "Hard": return 1.5f;
                    default: return 1f;
                }
            }
        }
        
        /// <summary>Multiplicateur de score selon la difficulté (MGDD : ×0,5 / ×1 / ×2).</summary>
        public static float ScoreMultiplier
        {
            get
            {
                switch (PlayerPrefs.GetString("Difficulty", "Medium"))
                {
                    case "Easy": return 0.5f;
                    case "Hard": return 2f;
                    default: return 1f;
                }
            }
        }

        /// <summary>Points après multiplicateur (arrondis).</summary>
        public static int ScaleScore(int points) => Mathf.RoundToInt(points * ScoreMultiplier);
    }
}