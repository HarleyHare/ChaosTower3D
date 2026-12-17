// ------------------------------------------------------------
// Fichier : HideMarkersInGame.cs
// Autrice : EL — créé le 13/12/2026
// Rôle    : cache au lancement les repères d'édition du LevelBuilder
//           (dalles cyan des patrouilles, repères). Ils restent
//           visibles dans l'éditeur. Les trajets marchent toujours :
//           seul l'affichage est coupé.
// À mettre sur l'objet LevelBuilder de la scène.
// ------------------------------------------------------------
using UnityEngine;

namespace ChaosTower.Level
{
    public class HideMarkersInGame : MonoBehaviour
    {
        [Tooltip("Groupes de Generated dont on cache l'affichage en jeu.")]
        [SerializeField] private string[] groups = { "Patrouilles", "Reperes" };

        private void Awake()
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (System.Array.IndexOf(groups, t.name) < 0) continue;
                foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            }
        }
    }
}