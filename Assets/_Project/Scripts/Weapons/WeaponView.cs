// ------------------------------------------------------------
// Fichier : WeaponView.cs
// Autrice : SS — créé le 15/11/2026, modifié le 04/12/2026
// Rôle    : l'arme en main en bas de l'écran, façon Wolfenstein.
//           - image de repos de l'arme portée (View Sprites [0])
//           - animation de tir (View Sprites [1], [2]…) à chaque tir
//           - balancement quand le joueur marche, plus fort en courant
//           - petit recul vers le bas à chaque tir
//           - l'arme descend puis remonte quand on change d'arme
//           - éclair bref sur l'écran au tir (facultatif)
//           - l'arme disparaît quand le joueur est mort
// Écoute WeaponManager.WeaponChanged et Weapon.Fired
// et lit PlayerController.IsMoving / IsSprinting.
// À mettre sur un objet UI Image dans le Canvas du HUD.
// ------------------------------------------------------------
using System.Collections;
using ChaosTower.Player;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosTower.Weapons
{
    [RequireComponent(typeof(Image))]
    public class WeaponView : MonoBehaviour
    {
        [Header("Joueur (trouvés tout seuls si vides)")]
        [SerializeField] private WeaponManager weaponManager;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerHealth playerHealth;

        [Header("Animation de tir")]
        [Tooltip("Durée d'une image du tir, en secondes. 0 = l'animation dure le temps entre deux tirs.")]
        [Range(0f, 0.3f)] [SerializeField] private float frameTime = 0f;

        [Header("Balancement en marchant (0 = immobile comme dans le Wolfenstein d'origine)")]
        [Tooltip("Amplitude en pixels de référence (Canvas 1920×1080).")]
        [Range(0f, 40f)] [SerializeField] private float bobAmount = 14f;
        [Tooltip("Nombre de balancements par seconde en marchant.")]
        [Range(0.5f, 4f)] [SerializeField] private float bobSpeed = 1.8f;
        [Tooltip("Multiplicateur quand le joueur court.")]
        [Range(1f, 2f)] [SerializeField] private float sprintMultiplier = 1.4f;

        [Header("Recul au tir")]
        [Tooltip("De combien de pixels l'arme descend à chaque tir.")]
        [Range(0f, 60f)] [SerializeField] private float recoilAmount = 18f;
        [Tooltip("Vitesse de retour à la position normale.")]
        [Range(2f, 30f)] [SerializeField] private float recoilReturn = 12f;

        [Header("Changement d'arme")]
        [Tooltip("Temps pour baisser puis remonter l'arme, en secondes (chaque moitié).")]
        [Range(0f, 0.5f)] [SerializeField] private float switchTime = 0.15f;
        [Tooltip("De combien de pixels l'arme descend pendant le changement.")]
        [Range(100f, 800f)] [SerializeField] private float switchDrop = 450f;

        [Header("Éclair au tir (facultatif)")]
        [Tooltip("Image plein écran, blanche ou jaune pâle, transparente au départ. Vide = pas d'éclair.")]
        [SerializeField] private Image screenFlash;
        [Range(0f, 0.5f)] [SerializeField] private float flashAlpha = 0.12f;
        [Range(0.02f, 0.3f)] [SerializeField] private float flashTime = 0.06f;
        [Tooltip("Pas d'éclair pour le couteau (emplacement 0).")]
        [SerializeField] private bool noFlashForMelee = true;

       

        private Image _image;
        private RectTransform _rect;
        private Vector2 _basePos;
        private Weapon _weapon;
        private Weapon _pendingWeapon;
        private Coroutine _fireAnim, _switchAnim, _flashAnim;
        private float _bobTime, _bobBlend, _recoil, _switchOffset;

        private void Awake()
        {
            _image = GetComponent<Image>();
            _rect = (RectTransform)transform;
            _basePos = _rect.anchoredPosition;
            _image.preserveAspect = true;          // l'image n'est jamais déformée
            _image.raycastTarget = false;          // ne bloque pas les clics des menus
            // on cherche sur l'objet tagué Player (évite de prendre un vieux composant oublié ailleurs)
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                if (weaponManager == null) weaponManager = player.GetComponentInChildren<WeaponManager>();
                if (playerController == null) playerController = player.GetComponentInChildren<PlayerController>();
                if (playerHealth == null) playerHealth = player.GetComponentInChildren<PlayerHealth>();
            }
            if (weaponManager == null) weaponManager = FindAnyObjectByType<WeaponManager>();
            if (playerController == null) playerController = FindAnyObjectByType<PlayerController>();
            if (playerHealth == null) playerHealth = FindAnyObjectByType<PlayerHealth>();
            if (weaponManager == null) Debug.LogWarning("[WeaponView] Aucun WeaponManager trouvé : l'arme ne peut pas s'afficher.");
            if (FindObjectsByType<WeaponManager>(FindObjectsInactive.Exclude).Length > 1)
                Debug.LogWarning("[WeaponView] Il y a plusieurs WeaponManager dans la scène : n'en garder qu'un, sur le Player.");
            if (screenFlash != null) { screenFlash.raycastTarget = false; SetFlash(0f); }
        }

        private void OnEnable()
        {
            if (weaponManager != null) weaponManager.WeaponChanged += OnWeaponChanged;
        }

        private void OnDisable()
        {
            if (weaponManager != null) weaponManager.WeaponChanged -= OnWeaponChanged;
            Listen(null);
        }

        private void Start()
        {
            // l'arme de départ a pu être équipée avant que ce script n'écoute : pas d'animation de changement
            if (weaponManager != null && _weapon == null) { Listen(weaponManager.CurrentWeapon); ShowFrame(0); }
        }

        // ---------------------------------------------------------------- changement d'arme

        private void OnWeaponChanged(int slot, Weapon weapon)
        {
            if (_weapon == null || switchTime <= 0f) { Listen(weapon); ShowFrame(0); return; }
            _pendingWeapon = weapon;
            if (_switchAnim == null) _switchAnim = StartCoroutine(SwitchRoutine());
        }

        private IEnumerator SwitchRoutine()
        {
            StopFire();
            // l'ancienne arme descend
            for (float t = 0f; t < 1f; t += Time.deltaTime / switchTime)
            {
                _switchOffset = Mathf.Lerp(0f, switchDrop, t * t);
                yield return null;
            }
            // on prend la nouvelle (la dernière choisie si on a appuyé plusieurs fois)
            Listen(_pendingWeapon);
            ShowFrame(0);
            // la nouvelle remonte
            for (float t = 0f; t < 1f; t += Time.deltaTime / switchTime)
            {
                _switchOffset = Mathf.Lerp(switchDrop, 0f, 1f - (1f - t) * (1f - t));
                yield return null;
            }
            _switchOffset = 0f;
            _switchAnim = null;
        }

        private void Listen(Weapon weapon)
        {
            if (_weapon != null) _weapon.Fired -= OnFired;
            _weapon = weapon;
            if (_weapon != null) _weapon.Fired += OnFired;
        }

        // ---------------------------------------------------------------- tir

        private void OnFired()
        {
            StopFire();
            _fireAnim = StartCoroutine(FireRoutine());
            _recoil = recoilAmount;
            bool melee = weaponManager != null && weaponManager.CurrentSlot == WeaponManager.MeleeSlot;
            if (screenFlash != null && !(melee && noFlashForMelee))
            {
                if (_flashAnim != null) StopCoroutine(_flashAnim);
                _flashAnim = StartCoroutine(FlashRoutine());
            }
        }

        private IEnumerator FireRoutine()
        {
            Sprite[] frames = Frames();
            if (frames == null || frames.Length < 2) yield break;
            int count = frames.Length - 1;                       // images du tir, sans l'image de repos
            float step = frameTime > 0f ? frameTime : _weapon.Data.FireInterval / count;
            for (int i = 1; i < frames.Length; i++)
            {
                ShowFrame(i);
                yield return new WaitForSeconds(step);
            }
            ShowFrame(0);
            _fireAnim = null;
        }

        private void StopFire()
        {
            if (_fireAnim != null) { StopCoroutine(_fireAnim); _fireAnim = null; }
        }

        private IEnumerator FlashRoutine()
        {
            SetFlash(flashAlpha);
            yield return new WaitForSeconds(flashTime);
            SetFlash(0f);
            _flashAnim = null;
        }

        private void SetFlash(float a)
        {
            Color c = screenFlash.color; c.a = a; screenFlash.color = c;
        }

        // ---------------------------------------------------------------- mouvement de l'image

        private void LateUpdate()
        {
            // filet de sécurité : si l'arme en main a changé sans qu'on l'ait vu, on se recale dessus
            if (_switchAnim == null && weaponManager != null && weaponManager.CurrentWeapon != _weapon)
            {
                Listen(weaponManager.CurrentWeapon);
                ShowFrame(0);
                Sprite[] f = Frames();
                if (_weapon != null && (f == null || f.Length == 0 || f[0] == null))
                    Debug.LogWarning($"[WeaponView] {_weapon.name} n'a pas d'image de repos : remplir View Sprites dans {(_weapon.Data != null ? _weapon.Data.name : "son champ Data (vide)")}.");
            }

            bool dead = playerHealth != null && playerHealth.IsDead;
            if (dead) { _image.enabled = false; return; }

            // balancement : en forme de « U » comme dans les FPS des années 90, s'efface doucement à l'arrêt
            bool moving = playerController != null && playerController.IsMoving;
            float speed = playerController != null && playerController.IsSprinting ? sprintMultiplier : 1f;
            _bobBlend = Mathf.MoveTowards(_bobBlend, moving ? 1f : 0f, Time.deltaTime * 4f);
            if (moving) _bobTime += Time.deltaTime * bobSpeed * speed;
            float amp = bobAmount * _bobBlend * speed;
            float bobX = Mathf.Sin(_bobTime * Mathf.PI * 2f) * amp;
            float bobY = -Mathf.Abs(Mathf.Cos(_bobTime * Mathf.PI * 2f)) * amp * 0.6f;

            _recoil = Mathf.Lerp(_recoil, 0f, Time.deltaTime * recoilReturn);

            _rect.anchoredPosition = _basePos + new Vector2(bobX, bobY - _recoil - _switchOffset);
            if (!_image.enabled && Frames() != null) ShowFrame(0);
        }

        // ---------------------------------------------------------------- images

        private Sprite[] Frames() => _weapon != null && _weapon.Data != null ? _weapon.Data.ViewSprites : null;

        private void ShowFrame(int index)
        {
            Sprite[] frames = Frames();
            bool has = frames != null && index < frames.Length && frames[index] != null;
            _image.enabled = has;                                // pas d'arme ou pas de sprite : rien à l'écran
            if (has) _image.sprite = frames[index];
        }
    }
}
