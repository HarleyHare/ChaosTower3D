// ------------------------------------------------------------
// Fichier : HighscoreNameEntry.cs
// Autrice : SS — créé le 11/12/2026
// Rôle    : cadre « NEW HIGHSCORE ! » où le joueur tape son pseudo.
//           La partie appelle Ask(score, étage, temps, suite) :
//             - si le score n'entre pas dans le top, la suite est
//               lancée tout de suite (rien ne s'affiche) ;
//             - sinon le cadre s'affiche ; OK (ou Entrée) enregistre
//               le score dans HighscoreStore puis lance la suite.
//           Le même cadre sert à ESCAPED, GAME OVER et au bouton MENU
//           de l'écran de fin d'étage.
// 11/12/2026 SS : titre selon le cas : « NEW HIGHSCORE ! » si le record
//           est battu, sinon la place obtenue (« 3RD PLACE ! »).
// 12/12/2026 SS : LastRank (place obtenue) pour l'écran ESCAPED / GAME OVER.
// ------------------------------------------------------------
using System;
using ChaosTower.Level;
using ChaosTower.Save;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ChaosTower.UI
{
    public class HighscoreNameEntry : MonoBehaviour
    {
        [Tooltip("L'objet du cadre (caché tant qu'il n'y a pas de nouveau highscore)")]
        [SerializeField] private GameObject panelRoot;
        [Tooltip("Titre du cadre, changé selon le cas")]
        [SerializeField] private TMP_Text titleText;
        [Tooltip("Record battu (ou premier score enregistré)")]
        [SerializeField] private string newRecordFormat = "NEW HIGHSCORE !";
        [Tooltip("Entrée dans le top sans battre le record. {0} = la place : 2ND, 3RD, 4TH…")]
        [SerializeField] private string topFormat = "{0} PLACE !";
        [Tooltip("Champ où le joueur tape son pseudo (Input Field - TextMeshPro)")]
        [SerializeField] private TMP_InputField nameField;
        [SerializeField] private Button okButton;
        [Tooltip("Facultatif : tableau à mettre à jour après l'enregistrement (la nouvelle ligne est mise en couleur)")]
        [SerializeField] private HighscoreBoard board;

        /// <summary>Le dernier pseudo tapé, proposé à nouveau la fois suivante.</summary>
        private static string _lastName = "";

        private int _score;
        private int _level;
        private float _time;
        private Action _then;
        private bool _open;

        /// <summary>Place obtenue au dernier enregistrement (0 = premier), -1 si pas de highscore.</summary>
        public int LastRank { get; private set; } = -1;

        private void Awake()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            if (okButton != null) okButton.onClick.AddListener(Confirm);
            if (nameField != null)
            {
                nameField.characterLimit = HighscoreStore.MaxNameLength;
                nameField.onSubmit.AddListener(_ => Confirm());     // touche Entrée
            }
        }

        /// <summary>
        /// Demande le pseudo si le score entre dans le top, puis lance « then ».
        /// Sans highscore, « then » est lancé tout de suite.
        /// </summary>
        public void Ask(int score, int level, float time, Action then)
        {
            LastRank = -1;
            if (!HighscoreStore.IsHighscore(score) || panelRoot == null)
            {
                then?.Invoke();
                return;
            }

            _score = score;
            _level = level;
            _time = time;
            _then = then;
            _open = true;

            int rank = HighscoreStore.RankOf(score);
            if (titleText != null)
                titleText.text = rank == 0 ? newRecordFormat : string.Format(topFormat, Ordinal(rank + 1));

            panelRoot.SetActive(true);
            if (nameField != null)
            {
                nameField.text = _lastName;
                nameField.Select();
                nameField.ActivateInputField();                   // on peut taper tout de suite
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(nameField.gameObject);
            }
        }

        /// <summary>1 → « 1ST », 2 → « 2ND », 3 → « 3RD », 4 → « 4TH »…</summary>
        public static string Ordinal(int n)
        {
            string suffix = n % 100 >= 11 && n % 100 <= 13 ? "TH"
                          : n % 10 == 1 ? "ST" : n % 10 == 2 ? "ND" : n % 10 == 3 ? "RD" : "TH";
            return n + suffix;
        }

        public void Confirm()
        {
            if (!_open) return;
            _open = false;

            string name = nameField != null ? nameField.text : "";
            _lastName = HighscoreStore.CleanName(name);
            int rank = HighscoreStore.Submit(name, _score, _level, LevelTimer.Difficulty, _time);
            LastRank = rank;
            Debug.Log($"[Highscore] {_lastName} : {_score} points, place {rank + 1}.");

            if (board != null) board.Highlight(rank);
            if (panelRoot != null) panelRoot.SetActive(false);

            Action then = _then;
            _then = null;
            then?.Invoke();
        }
    }
}
