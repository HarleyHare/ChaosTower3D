// ------------------------------------------------------------
// Fichier : LevelStats.cs
// Autrice : SS — créé le 07/12/2026
// Rôle    : compte les ennemis du niveau pour l'écran de fin.
//           Les ennemis (lot 1, Emma) appellent :
//             LevelStats.RegisterEnemy()  dans leur Start
//             LevelStats.EnemyKilled()    à leur mort
//           Les trésors et les murs secrets sont comptés directement
//           par LevelCompleteScreen, rien à faire de ce côté-là.
//           Les compteurs repartent à zéro à chaque chargement de scène.
// ------------------------------------------------------------
using UnityEngine.SceneManagement;

namespace ChaosTower.Level
{
    public static class LevelStats
    {
        private static Scene _scene;          // la scène où les compteurs ont été remplis
        private static int _enemies;
        private static int _killed;

        /// <summary>Chaque Play repart de zéro (les variables static ne sont pas rechargées entre deux Play dans ce projet).</summary>
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() { _scene = default; _enemies = 0; _killed = 0; }

        /// <summary>Remet à zéro si on a changé de scène (ou rechargé la même).</summary>
        private static void CheckScene()
        {
            Scene current = SceneManager.GetActiveScene();
            if (current == _scene) return;                // == compare les scènes chargées (une scène rechargée est une nouvelle scène)
            _scene = current;
            _enemies = 0;
            _killed = 0;
        }

        /// <summary>Un ennemi de plus dans le niveau (à appeler une fois, dans le Start de l'ennemi).</summary>
        public static void RegisterEnemy() { CheckScene(); _enemies++; }

        /// <summary>Un ennemi vient de mourir (une seule fois par ennemi).</summary>
        public static void EnemyKilled() { CheckScene(); _killed++; }

        public static int EnemiesTotal { get { CheckScene(); return _enemies; } }
        public static int EnemiesKilled { get { CheckScene(); return _killed; } }
    }
}
