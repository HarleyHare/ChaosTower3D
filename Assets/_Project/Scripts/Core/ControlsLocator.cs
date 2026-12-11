// ------------------------------------------------------------
// Fichier : ControlsLocator.cs
// Autrice : SD — créé le 07/12/2026
// Rôle : secours pour le fichier de contrôles. Si le champ
//        Controls d'un script est vide (lien perdu entre deux
//        branches ou deux PC), charge ChaosTowerControls depuis
//        Data/Resources au lieu de bloquer le joueur.
// Modifs :
// ------------------------------------------------------------
using UnityEngine;
using UnityEngine.InputSystem;

namespace ChaosTower
{
    public static class ControlsLocator
    {
        private const string ResourceName = "ChaosTowerControls"; // Assets/_Project/Data/Resources/ChaosTowerControls.inputactions
        private static InputActionAsset _cached;

        /// <summary>Renvoie le fichier de contrôles du champ, ou celui des Resources s'il est vide.</summary>
        public static InputActionAsset Resolve(InputActionAsset current, Object context)
        {
            if (current != null) return current;

            if (_cached == null) _cached = Resources.Load<InputActionAsset>(ResourceName);
            if (_cached == null)
                Debug.LogError($"[Contrôles] Champ Controls vide sur {context.name} et {ResourceName} introuvable dans un dossier Resources.", context);
            else
                Debug.LogWarning($"[Contrôles] Champ Controls vide sur {context.name} ({context.GetType().Name}) : chargé automatiquement.", context);
            return _cached;
        }
    }
}
