// ------------------------------------------------------------
// Fichier : HighscoreBoard.cs
// Autrice : SS — créé le 11/12/2026
// Rôle    : affiche le tableau des meilleurs scores (HighscoreStore).
//           Une ligne modèle (Row Template) avec 5 textes enfants :
//             Name, Level, Score, Difficulty, Time
//           est copiée autant de fois qu'il y a de lignes à afficher.
//           Utilisé sur la page High scores (menu) et sur ESCAPED / GAME OVER.
// Le tableau se remplit chaque fois que l'objet est affiché (OnEnable),
// ou quand on appelle Refresh().
// 12/12/2026 SS : numéros alignés (« 1. » complété d'un espace pour s'aligner sur « 10. »).
// ------------------------------------------------------------
using System.Collections.Generic;
using ChaosTower.Save;
using TMPro;
using UnityEngine;

namespace ChaosTower.UI
{
    public class HighscoreBoard : MonoBehaviour
    {
        [Tooltip("Ligne modèle (désactivée) avec 5 textes enfants : Name, Level, Score, Difficulty, Time")]
        [SerializeField] private GameObject rowTemplate;
        [Tooltip("Objet qui reçoit les lignes (avec un Vertical Layout Group). Vide = le parent de la ligne modèle.")]
        [SerializeField] private Transform rowsParent;
        [Tooltip("Nombre de lignes affichées (5 sur la page du menu, 10 sur ESCAPED)")]
        [Range(1, HighscoreStore.MaxEntries)] [SerializeField] private int rowsShown = 5;
        [Tooltip("Afficher les lignes vides (« --- ») quand il y a moins de scores que de lignes")]
        [SerializeField] private bool showEmptyRows = true;
        [Tooltip("Numéroter les pseudos : « 1. SERENA »")]
        [SerializeField] private bool showRank = false;
        [SerializeField] private string[] difficultyNames = { "Easy", "Medium", "High" };

        [Header("Ligne du dernier score enregistré")]
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color highlightColor = new Color32(0, 168, 140, 255);

        [Header("Facultatif")]
        [Tooltip("« BEST SCORE : 603600 »")]
        [SerializeField] private TMP_Text bestScoreText;
        [SerializeField] private string bestScoreFormat = "BEST SCORE : {0}";

        private readonly List<GameObject> _rows = new List<GameObject>();
        private int _highlight = -1;

        private void Awake()
        {
            if (rowTemplate != null) rowTemplate.SetActive(false);
            if (rowsParent == null && rowTemplate != null) rowsParent = rowTemplate.transform.parent;
        }

        private void OnEnable() => Refresh();

        /// <summary>Met en couleur la ligne d'un rang (0 = premier), par exemple le score qu'on vient d'entrer.</summary>
        public void Highlight(int rank)
        {
            _highlight = rank;
            Refresh();
        }

        public void Refresh()
        {
            if (rowTemplate == null) return;
            foreach (var r in _rows) if (r != null) Destroy(r);
            _rows.Clear();

            var top = HighscoreStore.Top;
            int count = showEmptyRows ? rowsShown : Mathf.Min(rowsShown, top.Count);
            for (int i = 0; i < count; i++)
            {
                GameObject row = Instantiate(rowTemplate, rowsParent);
                row.name = $"Ligne_{i + 1}";
                row.SetActive(true);
                _rows.Add(row);

                Color c = i == _highlight ? highlightColor : normalColor;
                if (i < top.Count)
                {
                    HighscoreEntry e = top[i];
                    Set(row, "Name", showRank ? $"{Rank(i, count)}{e.name}" : e.name, c);
                    Set(row, "Level", $"EP{e.level}", c);
                    Set(row, "Score", e.score.ToString(), c);
                    Set(row, "Difficulty", e.difficulty >= 0 && e.difficulty < difficultyNames.Length ? difficultyNames[e.difficulty] : "-", c);
                    Set(row, "Time", FormatTime(e.time), c);
                }
                else
                {
                    Set(row, "Name", showRank ? $"{Rank(i, count)}---" : "---", c);
                    Set(row, "Level", "", c);
                    Set(row, "Score", "", c);
                    Set(row, "Difficulty", "", c);
                    Set(row, "Time", "", c);
                }
            }

            if (bestScoreText != null) bestScoreText.text = string.Format(bestScoreFormat, HighscoreStore.Best);
        }

        /// <summary>
        /// « 1. » complété d'espaces devant pour faire la même largeur que « 10. » :
        /// la police est à chasse fixe, donc tous les pseudos commencent au même endroit.
        /// </summary>
        private static string Rank(int i, int count)
        {
            int width = count.ToString().Length;              // 10 lignes → 2 chiffres
            return (i + 1).ToString().PadLeft(width) + ". ";
        }

        /// <summary>Remplit le texte enfant de ce nom (s'il existe : on peut retirer des colonnes).</summary>
        private static void Set(GameObject row, string child, string value, Color color)
        {
            Transform t = row.transform.Find(child);
            if (t == null) return;
            var text = t.GetComponent<TMP_Text>();
            if (text == null) return;
            text.text = value;
            text.color = color;
        }

        /// <summary>205 s → « 3:25 », 3725 s → « 62:05 ».</summary>
        private static string FormatTime(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{s / 60}:{s % 60:00}";
        }
    }
}
