// ------------------------------------------------------------
// Fichier : LevelExit.cs
// Autrice : SS — créé le 04/12/2026
// Rôle    : sortie du niveau. Quand le joueur entre dans la case
//           Sortie, le niveau est gagné : LevelCompleted est levé
//           (le chrono s'arrête, l'écran Victoire s'affichera).
//           Complete() peut aussi être appelé directement (God Mode).
// 09/12/2026 SS : ByGodMode (pas de bonus de temps avec le God Mode).
// Posé automatiquement par le LevelBuilder sur les cases Sortie et
// Sortie optionnelle.
// ------------------------------------------------------------
using System;
using ChaosTower.Player;
using UnityEngine;

namespace ChaosTower.Level
{
    public class LevelExit : MonoBehaviour, IInteractable
    {
        [Tooltip("Cochée pour la sortie optionnelle (#E87543).")]
        public bool optional;

        /// <summary>Le niveau est gagné. Le GameManager, le chrono et l'écran Victoire s'y abonnent.</summary>
        public static event Action LevelCompleted;
        /// <summary>Vrai si le niveau a été fini par la sortie optionnelle.</summary>
        public static bool ByOptionalExit { get; private set; }
        public static bool IsCompleted { get; private set; }
         /// <summary>Texte affiché quand on regarde le mur de sortie.</summary>
        public string Prompt => IsCompleted ? "" : "[E] Sortir";
        /// <summary>Appuyer sur E en regardant le mur de sortie termine le niveau.</summary>
        public void Interact(GameObject player) => Complete(optional);
        /// <summary>Vrai si le niveau a été gagné avec le God Mode (pas de bonus de temps).</summary>
        public static bool ByGodMode { get; private set; }

        private void Awake() { IsCompleted = false; ByOptionalExit = false; ByGodMode = false; }   // nouvelle partie du niveau

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerInventory>() == null)            // pas le joueur
            {
                Debug.Log($"[LevelExit] Touché par {other.name}, qui n'a pas de PlayerInventory : ignoré.");
                return;
            }
            Complete(optional);
        }

        /// <summary>Termine le niveau tout de suite (une seule fois par partie).</summary>
        public static void Complete(bool optionalExit = false, bool godMode = false)
        {
            if (IsCompleted) return;
            IsCompleted = true;
            ByOptionalExit = optionalExit;
            ByGodMode = godMode;
            Debug.Log($"[LevelExit] Niveau terminé{(optionalExit ? " par la sortie optionnelle" : "")}.");
            LevelCompleted?.Invoke();
        }
    }
}
