// ------------------------------------------------------------
// Fichier : PlayerInteractor.cs
// Autrice : SS — créé le 11/11/2026
// Rôle    : regarde droit devant le joueur ; si l'objet visé est
//           interactif (porte…), affiche son texte et l'active quand
//           on appuie sur Interact (E / bouton A).
// 09/12/2026 EL : texte « [E] Sortir » devant la sortie (promptText).
// 09/12/2026 SS : aussi quand on se tient sur une case de sortie au sol ;
//           texte caché quand le joueur est bloqué (pause, écran de fin).
// À mettre sur l'objet Player, à côté du PlayerController.
// ------------------------------------------------------------
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

namespace ChaosTower.Player
{
    public class PlayerInteractor : MonoBehaviour
    {
        [Tooltip("Fichier d'actions ChaosTowerControls (le même que le PlayerController).")]
        [SerializeField] private InputActionAsset controls;
        [Tooltip("Caméra du joueur (le rayon part de ses yeux).")]
        [SerializeField] private Camera playerCamera;
        [Tooltip("Distance maximale pour ouvrir une porte, en mètres.")]
        [Range(1f, 5f)] [SerializeField] private float range = 2.5f;
        [Tooltip("Texte du Canvas qui affiche « [E] Ouvrir », « [E] Sortir »… (facultatif)")]
        [SerializeField] private TMP_Text promptText;

        private InputAction _interact;
        private IInteractable _target;

        private void Awake()
        {
            if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
            _interact = controls.FindActionMap("Player", true).FindAction("Interact", true);
        }

        private void OnEnable() => _interact?.actionMap.Enable();

        // pause ou écran de fin : le joueur est bloqué, le texte ne doit pas rester affiché
        private void OnDisable() => ShowPrompt("");

        private void Update()
        {
            _target = null;
            if (playerCamera == null) return;

            Transform cam = playerCamera.transform;
            if (Physics.Raycast(cam.position, cam.forward, out RaycastHit hit, range, ~0, QueryTriggerInteraction.Ignore))
                _target = hit.collider.GetComponentInParent<IInteractable>();

            // sortie posée au sol : on se tient dessus au lieu de la regarder
            if (_target == null && ChaosTower.Level.LevelExit.PlayerInside != null)
                _target = ChaosTower.Level.LevelExit.PlayerInside;

            ShowPrompt(_target is ChaosTower.Level.LevelExit ? _target.Prompt : "");

            if (_target != null && _interact.WasPressedThisFrame())
                _target.Interact(gameObject);
        }

        private void ShowPrompt(string p)
        {
            if (promptText == null) return;
            promptText.text = p;
            promptText.enabled = !string.IsNullOrEmpty(p);
        }
    }
}
