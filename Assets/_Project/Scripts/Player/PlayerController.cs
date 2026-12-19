// ------------------------------------------------------------
// Fichier : PlayerController.cs
// Autrice : SD — créé le 03/11/2026
// Rôle : déplacement FPS du joueur (marche, course, rotation
//        horizontale uniquement) et réglage du champ de vision
// Modifs : 03/11/2026 SD — reste droit, se pose sur le sol au démarrage
//          07/12/2026 SD — charge les contrôles tout seul si le champ est vide
//          11/12/2026 SD — bruits de pas du joueur (discrets, plus rapides en courant)
// ------------------------------------------------------------
using UnityEngine;
using UnityEngine.InputSystem;

namespace ChaosTower.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Références")]
        [Tooltip("Fichier d'actions ChaosTowerControls")]
        [SerializeField] private InputActionAsset controls;
        [Tooltip("Caméra enfant du joueur, placée à 1,6 m de hauteur")]
        [SerializeField] private Camera playerCamera;

        [Header("Déplacement (MGDD)")]
        [Range(1f, 15f)] [SerializeField] private float walkSpeed = 6f;
        [Range(1f, 20f)] [SerializeField] private float sprintSpeed = 9f;
        [Tooltip("Gravité constante pour rester collé au sol")]
        [SerializeField] private float gravity = -20f;

        [Header("Rotation")]
        [Tooltip("Degrés par pixel de souris")]
        [Range(0.01f, 1f)] [SerializeField] private float mouseSensitivity = 0.15f;
        [Tooltip("Degrés par seconde, stick à fond")]
        [Range(30f, 360f)] [SerializeField] private float gamepadTurnSpeed = 180f;

        [Header("Caméra")]
        [Tooltip("FOV horizontal du MGDD, converti en FOV vertical pour Unity")]
        [Range(60f, 110f)] [SerializeField] private float horizontalFov = 80f;

        [Header("Pas")]
        [Tooltip("Son de pas (ex. SFX_EP1_Footstep). Vide = aucun bruit de pas")]
        [SerializeField] private AudioClip footstepSound;
        [Tooltip("Volume des pas : faible pour ne pas couvrir les pas des ennemis")]
        [Range(0f, 1f)] [SerializeField] private float footstepVolume = 0.35f;
        [Tooltip("Secondes entre deux pas en marchant")]
        [Range(0.1f, 1f)] [SerializeField] private float walkStepInterval = 0.45f;
        [Tooltip("Secondes entre deux pas en courant")]
        [Range(0.1f, 1f)] [SerializeField] private float sprintStepInterval = 0.3f;
        [Tooltip("Haut-parleur des pas. Vide = l'AudioSource du joueur")]
        [SerializeField] private AudioSource footstepSource;

        private CharacterController _controller;
        private InputAction _moveAction;
        private InputAction _lookAction;
        private InputAction _sprintAction;
        private float _verticalVelocity;
        private float _lastAspect;
        private float _stepTimer;

        public bool IsMoving { get; private set; }   // lu plus tard par WeaponView (head bob)
        public bool IsSprinting { get; private set; }

        private void Awake()
        {
            controls = ControlsLocator.Resolve(controls, this); // secours si le champ Controls est vide
            _controller = GetComponent<CharacterController>();

            InputActionMap map = controls.FindActionMap("Player", throwIfNotFound: true);
            _moveAction = map.FindAction("Move", true);
            _lookAction = map.FindAction("Look", true);
            _sprintAction = map.FindAction("Sprint", true);

            if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
            if (footstepSource == null) footstepSource = GetComponentInChildren<AudioSource>();
        }

        private void OnEnable()
        {
            controls.FindActionMap("Player").Enable();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void OnDisable()
        {
            controls.FindActionMap("Player").Disable();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Start()
        {
            KeepUpright();
            SnapToGround();
        }

        private void Update()
        {
            UpdateFov();
            Rotate();
            Move();
            UpdateFootsteps();
        }

        // Rotation autour de l'axe vertical uniquement (pas de visée haut/bas)
        private void Rotate()
        {
            float lookX = _lookAction.ReadValue<Vector2>().x;
            bool fromMouse = _lookAction.activeControl?.device is Mouse;

            // La souris donne un déplacement en pixels depuis la dernière image :
            // pas de Time.deltaTime. Le stick donne une position entre -1 et 1 :
            // on le multiplie par une vitesse et par Time.deltaTime.
            float yaw = fromMouse
                ? lookX * mouseSensitivity
                : lookX * gamepadTurnSpeed * Time.deltaTime;

            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y + yaw, 0f);
        }

        // Le joueur ne penche jamais : seule la rotation autour de l'axe vertical est gardée
        private void KeepUpright()
        {
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        }

        // Au démarrage, pose le joueur sur le sol juste en dessous de lui
        // (évite de traverser le sol s'il a été placé pile au niveau ou un peu dedans)
        private void SnapToGround()
        {
            // Le CharacterController est désactivé : le rayon ne le touche pas, et on peut
            // déplacer le joueur à la main. Départ à 1 m : sous le plafond (3 m) des étages.
            _controller.enabled = false;
            Vector3 from = transform.position + Vector3.up * 1f;
            if (Physics.Raycast(from, Vector3.down, out RaycastHit hit, 10f, ~0, QueryTriggerInteraction.Ignore))
                transform.position = hit.point + Vector3.up * 0.05f;
            _controller.enabled = true;
        }

        private void Move()
        {
            Vector2 input = _moveAction.ReadValue<Vector2>();
            IsSprinting = _sprintAction.IsPressed();
            IsMoving = input.sqrMagnitude > 0.01f;

            Vector3 direction = transform.forward * input.y + transform.right * input.x;
            if (direction.sqrMagnitude > 1f) direction.Normalize(); // la diagonale n'est pas plus rapide

            float speed = IsSprinting ? sprintSpeed : walkSpeed;

            if (_controller.isGrounded && _verticalVelocity < 0f)
                _verticalVelocity = -2f; // petite valeur pour rester plaqué au sol
            else
                _verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = direction * speed + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);
        }

        // Joue un pas à intervalle régulier tant que le joueur avance vraiment
        // (au sol, pas bloqué contre un mur, jeu pas en pause)
        private void UpdateFootsteps()
        {
            if (footstepSound == null || footstepSource == null || Time.timeScale == 0f) return;

            Vector3 horizontal = _controller.velocity;
            horizontal.y = 0f;
            if (!_controller.isGrounded || horizontal.sqrMagnitude < 1f)
            {
                _stepTimer = 0f; // à l'arrêt : le prochain pas part dès qu'on repart
                return;
            }

            _stepTimer -= Time.deltaTime;
            if (_stepTimer > 0f) return;

            _stepTimer = IsSprinting ? sprintStepInterval : walkStepInterval;
            footstepSource.pitch = Random.Range(0.95f, 1.05f); // évite l'effet répétitif (TDD)
            footstepSource.PlayOneShot(footstepSound, footstepVolume);
        }

        // Recalcule le FOV vertical seulement si le format de l'écran change
        private void UpdateFov()
        {
            if (playerCamera == null || Mathf.Approximately(playerCamera.aspect, _lastAspect)) return;
            _lastAspect = playerCamera.aspect;
            playerCamera.fieldOfView = Camera.HorizontalToVerticalFieldOfView(horizontalFov, _lastAspect);
        }
    }
}
