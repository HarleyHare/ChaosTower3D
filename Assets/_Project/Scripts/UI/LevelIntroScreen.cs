// ------------------------------------------------------------
// Fichier : LevelIntroScreen.cs
// Autrice : SS — créé le 14/12/2026
// Rôle    : page d'entrée d'étage (histoire + comment gagner).
//           Affichée dès le chargement de l'étage : le jeu est figé,
//           le joueur bloqué et la souris libre. START MISSION
//           (clic, Entrée ou Croix) cache la page et lance la partie ;
//           le chrono ne compte pas pendant la lecture.
// À mettre sur le Canvas de chaque étage (EP_01, EP_02, EP_03).
// ------------------------------------------------------------
using ChaosTower.Player;
using ChaosTower.Powers;
using ChaosTower.Weapons;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ChaosTower.UI
{
    public class LevelIntroScreen : MonoBehaviour
    {
        [Tooltip("L'objet qui contient toute la page d'entrée")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Button startButton;

        /// <summary>La page d'entrée est affichée (la pause est bloquée pendant ce temps).</summary>
        public static bool IsOpen { get; private set; }

        /// <summary>Mis à true avant de recharger l'étage après une mort : la page d'entrée ne s'affiche pas.</summary>
        public static bool SkipNext;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => SkipNext = false;

        private GameObject _player;

        private void Awake()
        {
            IsOpen = false;
            if (startButton != null) startButton.onClick.AddListener(StartMission);
        }

        private void Start()
        {
            if (panelRoot == null) return;
            if (SkipNext) { SkipNext = false; panelRoot.SetActive(false); return; }   // réapparition : on rejoue directement
            _player = GameObject.FindWithTag("Player");

            IsOpen = true;
            panelRoot.SetActive(true);
            Time.timeScale = 0f;                       // le chrono et les ennemis attendent
            SetPlayerControls(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            // Entrée (clavier) ou Croix (manette) valident le bouton sélectionné
            if (startButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(startButton.gameObject);
        }

        private void OnDestroy()
        {
            if (IsOpen) { IsOpen = false; Time.timeScale = 1f; }   // jamais de jeu figé en changeant de scène
        }

        /// <summary>START MISSION : cache la page et lance la partie.</summary>
        public void StartMission()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (panelRoot != null) panelRoot.SetActive(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            Time.timeScale = 1f;
            SetPlayerControls(true);                   // PlayerController reverrouille la souris
        }

        private void SetPlayerControls(bool on)
        {
            if (_player == null) return;
            foreach (var c in _player.GetComponentsInChildren<PlayerController>()) c.enabled = on;
            foreach (var c in _player.GetComponentsInChildren<PlayerInteractor>()) c.enabled = on;
            foreach (var c in _player.GetComponentsInChildren<WeaponManager>()) c.enabled = on;
            foreach (var c in _player.GetComponentsInChildren<PowerManager>()) c.enabled = on;
        }
    }
}
