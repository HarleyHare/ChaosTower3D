// ------------------------------------------------------------
// Fichier : LevelExit.cs
// Autrice : SS — créé le 04/12/2026
// Rôle    : sortie du niveau. Le joueur regarde la sortie (ou entre dans
//           sa case) : « [E] Sortir » s'affiche ; il appuie sur Interact
//           et le niveau est gagné : LevelCompleted est levé
//           (le chrono s'arrête, l'écran de fin s'affiche).
//           Complete() peut aussi être appelé directement (God Mode).
// 09/12/2026 SS : ByGodMode (pas de bonus de temps avec le God Mode).
// 09/12/2026 EL/SS : on ne gagne plus en entrant dans la case : il faut
//           appuyer sur E (mur de sortie visé, ou case de sortie où l'on se tient).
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
        /// <summary>Vrai si le niveau a été gagné avec le God Mode (pas de bonus de temps).</summary>
        public static bool ByGodMode { get; private set; }
        /// <summary>Sortie « case au sol » (zone traversable) où se tient le joueur, sinon null. Lue par PlayerInteractor.</summary>
        public static LevelExit PlayerInside { get; private set; }

        /// <summary>Texte affiché quand on regarde la sortie (ou qu'on se tient dessus).</summary>
        public string Prompt => IsCompleted ? "" : "[E] Sortir";
        /// <summary>Appuyer sur E devant la sortie termine le niveau.</summary>
        public void Interact(GameObject player) => Complete(optional);

        private void Awake() { IsCompleted = false; ByOptionalExit = false; ByGodMode = false; PlayerInside = null; }   // nouvelle partie du niveau

        // sortie posée au sol (zone traversable) : on retient que le joueur est dessus, sans finir le niveau
        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerInventory>() != null) PlayerInside = this;
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.GetComponentInParent<PlayerInventory>() != null && PlayerInside == this) PlayerInside = null;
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
