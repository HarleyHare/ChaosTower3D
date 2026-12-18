// ------------------------------------------------------------
// Fichier : GamepadUISelect.cs
// Autrice : SS — créé le 18/12/2026
// Rôle    : navigation des boutons à la manette.
//           À la manette, on ne peut passer d'un bouton à l'autre que
//           si un bouton est déjà sélectionné. Dès qu'on touche le stick,
//           la croix ou un bouton de la manette alors que rien n'est
//           sélectionné (nouvelle page, clic souris dans le vide…), ce
//           script sélectionne le premier bouton visible de l'écran
//           du dessus. Ensuite, la navigation Unity fait le reste.
// À mettre sur l'EventSystem de chaque scène (menu et épisodes).
// ------------------------------------------------------------
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ChaosTower.UI
{
    [RequireComponent(typeof(EventSystem))]
    public class GamepadUISelect : MonoBehaviour
    {
        [Tooltip("Afficher dans la Console le bouton sélectionné (pour vérifier)")]
        [SerializeField] private bool debugLog = false;

        private EventSystem _events;
        private GameObject _last;

        private void Awake() => _events = GetComponent<EventSystem>();

        private void Update()
        {
            var pad = Gamepad.current;
            if (pad == null) return;

            GameObject current = _events.currentSelectedGameObject;
            bool valid = current != null && current.activeInHierarchy &&
                         (!current.TryGetComponent(out Selectable s) || s.IsInteractable());

            if (!valid && GamepadUsed(pad))
            {
                Selectable first = FindFirst();
                if (first != null) _events.SetSelectedGameObject(first.gameObject);
            }

            if (debugLog && _events.currentSelectedGameObject != _last)
            {
                _last = _events.currentSelectedGameObject;
                Debug.Log($"[GamepadUISelect] Sélection : {(_last != null ? _last.name : "rien")}");
            }
        }

        private static bool GamepadUsed(Gamepad pad) =>
            pad.leftStick.ReadValue().sqrMagnitude > 0.25f ||
            pad.dpad.ReadValue().sqrMagnitude > 0.25f ||
            pad.buttonSouth.wasPressedThisFrame;

        /// <summary>Le bouton le plus haut (puis le plus à gauche) de l'écran affiché au premier plan.</summary>
        private static Selectable FindFirst()
        {
            Selectable best = null;
            int bestOrder = int.MinValue;
            Vector3 bestPos = Vector3.zero;
            foreach (Selectable sel in Selectable.allSelectablesArray)
            {
                if (sel == null || !sel.IsInteractable() || !sel.gameObject.activeInHierarchy) continue;
                if (sel.navigation.mode == Navigation.Mode.None) continue;
                Canvas canvas = sel.GetComponentInParent<Canvas>();
                int order = canvas != null ? canvas.sortingOrder : 0;
                Vector3 pos = sel.transform.position;
                bool better = best == null || order > bestOrder ||
                              (order == bestOrder && (pos.y > bestPos.y + 1f ||
                              (Mathf.Abs(pos.y - bestPos.y) <= 1f && pos.x < bestPos.x)));
                if (better) { best = sel; bestOrder = order; bestPos = pos; }
            }
            return best;
        }
    }
}
