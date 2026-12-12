// ------------------------------------------------------------
// Fichier : HighscoreStore.cs
// Autrice : SS — créé le 11/12/2026
// Rôle    : sauvegarde des meilleurs scores et du dernier étage débloqué.
//           Le top 10 (pseudo, étage atteint, score, difficulté, temps
//           total) est transformé en texte JSON (JsonUtility) et rangé
//           dans PlayerPrefs. Un highscore = le score d'une PARTIE
//           entière : on l'enregistre quand la partie se termine
//           (ESCAPED, GAME OVER, ou MENU sur l'écran de fin d'étage).
// Utilisation :
//   HighscoreStore.Best                      meilleur score (HUD)
//   HighscoreStore.Top                       liste triée, du 1er au 10e
//   HighscoreStore.IsHighscore(score)        ce score entre-t-il dans le top ?
//   HighscoreStore.Submit(nom, score, étage, difficulté, temps)
//   HighscoreStore.UnlockedLevel / UnlockLevel(n)
// 12/12/2026 SS : une seule ligne par pseudo (on garde son meilleur score).
// ------------------------------------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaosTower.Save
{
    /// <summary>Une ligne du tableau des scores.</summary>
    [Serializable]
    public class HighscoreEntry
    {
        public string name;
        public int score;
        public int level;        // étage atteint : 1, 2 ou 3
        public int difficulty;   // 0 Facile, 1 Normal, 2 Difficile
        public float time;       // temps total de la partie, en secondes
    }

    public static class HighscoreStore
    {
        public const int MaxEntries = 10;
        public const int MaxNameLength = 10;

        private const string ScoresKey = "ChaosTower.Highscores";
        private const string UnlockedKey = "ChaosTower.UnlockedLevel";

        // JsonUtility ne sait pas écrire une liste seule : on l'emballe dans un objet
        [Serializable]
        private class Table { public List<HighscoreEntry> entries = new List<HighscoreEntry>(); }

        private static Table _table;

        /// <summary>Relit la sauvegarde à chaque Play (les variables static ne sont pas rechargées dans ce projet).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => _table = null;

        private static Table Data
        {
            get
            {
                if (_table != null) return _table;
                string json = PlayerPrefs.GetString(ScoresKey, "");
                _table = string.IsNullOrEmpty(json) ? new Table() : JsonUtility.FromJson<Table>(json) ?? new Table();
                if (_table.entries == null) _table.entries = new List<HighscoreEntry>();
                return _table;
            }
        }

        /// <summary>Les meilleurs scores, du 1er au dernier (10 au plus).</summary>
        public static IReadOnlyList<HighscoreEntry> Top => Data.entries;

        /// <summary>Le meilleur score enregistré (0 s'il n'y en a pas).</summary>
        public static int Best => Data.entries.Count > 0 ? Data.entries[0].score : 0;

        /// <summary>Ce score entre-t-il dans le top ? (place libre, ou meilleur que le dernier)</summary>
        public static bool IsHighscore(int score)
        {
            if (score <= 0) return false;
            var list = Data.entries;
            return list.Count < MaxEntries || score > list[list.Count - 1].score;
        }

        /// <summary>Place que ce score obtiendrait (0 = premier), ou -1 s'il n'entre pas dans le top.</summary>
        public static int RankOf(int score)
        {
            if (!IsHighscore(score)) return -1;
            int rank = Data.entries.FindIndex(e => score > e.score);   // à score égal, l'ancien reste devant
            return rank < 0 ? Data.entries.Count : rank;
        }

        /// <summary>
        /// Ajoute un score, trie, garde les 10 meilleurs et sauvegarde.
        /// Une seule ligne par pseudo : si le pseudo existe déjà, on garde son MEILLEUR score
        /// (le nouveau remplace l'ancien s'il est plus haut, sinon l'ancien reste).
        /// « ??? » (pseudo vide) n'est jamais fusionné.
        /// Renvoie la place obtenue (0 = premier), ou -1 si rien n'a été ajouté.
        /// </summary>
        public static int Submit(string name, int score, int level, int difficulty, float time)
        {
            name = CleanName(name);
            var list = Data.entries;

            int existing = name == "???" ? -1 : list.FindIndex(e => e.name == name);
            if (existing >= 0)
            {
                if (list[existing].score >= score)
                {
                    Debug.Log($"[HighscoreStore] {name} a déjà un meilleur score ({list[existing].score}) : on le garde.");
                    return -1;
                }
                list.RemoveAt(existing);                      // l'ancien score de ce pseudo est remplacé
            }
            else if (!IsHighscore(score)) return -1;

            var entry = new HighscoreEntry { name = name, score = score, level = level, difficulty = difficulty, time = time };
            int rank = list.FindIndex(e => score > e.score);  // à score égal, l'ancien reste devant
            if (rank < 0) rank = list.Count;
            list.Insert(rank, entry);
            if (list.Count > MaxEntries) list.RemoveRange(MaxEntries, list.Count - MaxEntries);

            Save();
            return rank < MaxEntries ? rank : -1;
        }

        /// <summary>Dernier étage débloqué (1 au départ). Le menu de sélection s'en sert.</summary>
        public static int UnlockedLevel => Mathf.Max(1, PlayerPrefs.GetInt(UnlockedKey, 1));

        /// <summary>Débloque un étage (ne fait jamais reculer).</summary>
        public static void UnlockLevel(int level)
        {
            if (level <= UnlockedLevel) return;
            PlayerPrefs.SetInt(UnlockedKey, level);
            PlayerPrefs.Save();
        }

        /// <summary>Efface les scores et les étages débloqués (tests).</summary>
        public static void ClearAll()
        {
            PlayerPrefs.DeleteKey(ScoresKey);
            PlayerPrefs.DeleteKey(UnlockedKey);
            PlayerPrefs.Save();
            _table = new Table();
        }

        /// <summary>Pseudo en majuscules, sans espaces au bout, 10 caractères au plus, « ??? » si vide.</summary>
        public static string CleanName(string name)
        {
            name = (name ?? "").Trim().ToUpperInvariant();
            if (name.Length > MaxNameLength) name = name.Substring(0, MaxNameLength);
            return name.Length == 0 ? "???" : name;
        }

        private static void Save()
        {
            PlayerPrefs.SetString(ScoresKey, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("ChaosTower/Effacer les highscores")]
        private static void ClearFromMenu()
        {
            ClearAll();
            Debug.Log("[HighscoreStore] Highscores et étages débloqués effacés.");
        }
#endif
    }
}
