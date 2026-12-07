// ------------------------------------------------------------
// Fichier : HUDController.cs
// Autrice : SS — créé le 28/11/2026
// Modifs  : 01/12/2026 SS — barre de vie, cases d'arme 1-2-3
//           02/12/2026 SS — icône du pouvoir lue dans PowerData
//           05/12/2026 SS — jauge du pouvoir en cases (une par charge)
//           07/12/2026 SS — icône d'arme lue dans WeaponData si renseignée
//           07/12/2026 SS — case d'arme grisée tant que l'arme n'est pas ramassée
// Rôle    : partie technique du HUD façon Wolfenstein (barre du bas) :
//           LEVEL · SCORE · LIVES · HEALTH · AMMO · KEY · WEAPON · POWER.
//           Récupère les valeurs sur le joueur et met les textes à jour
//           à chaque changement (événements de Sonja et PlayerScore).
//           Le design (polices, fond, icônes) se fait dans le Canvas ;
//           ce script ne fait que remplir les champs qu'on lui donne.
// À mettre sur l'objet HUD du Canvas. Tous les champs sont facultatifs.
// ------------------------------------------------------------
using System.Text.RegularExpressions;
using ChaosTower.Player;
using ChaosTower.Powers;
using ChaosTower.Weapons;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ChaosTower.UI
{
    public class HUDController : MonoBehaviour
    {
        [Header("Joueur (trouvé tout seul si vide : objet tagué Player)")]
        [SerializeField] private GameObject player;

        [Header("Textes")]
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text livesText;
        [SerializeField] private TMP_Text healthText;
        [SerializeField] private TMP_Text ammoText;
        [SerializeField] private TMP_Text weaponText;
        [SerializeField] private TMP_Text powerText;

        [Header("Icônes")]
        [Tooltip("Icône de la clé argent : affichée quand le joueur l'a")]
        [SerializeField] private GameObject silverKeyIcon;
        [Tooltip("Icône de la clé or : affichée quand le joueur l'a")]
        [SerializeField] private GameObject goldKeyIcon;
        [Tooltip("Image de l'arme en main (facultatif)")]
        [SerializeField] private Image weaponIcon;
        [Tooltip("Une icône par emplacement : 0 couteau, 1 pistolet, 2 mitraillette")]
        [SerializeField] private Sprite[] weaponIcons = new Sprite[3];
        [Tooltip("Barre verte de la jauge de pouvoir : Image en Image Type = Filled")]
        [SerializeField] private Image powerBar;
        [Tooltip("Jauge en cases (une Image par charge, en Image Type = Filled, Fill Method = Horizontal). La case qui se recharge se remplit petit à petit.")]
        [SerializeField] private Image[] powerSegments = new Image[0];
        [Tooltip("Objet qui contient toute la jauge (fonds compris) : caché quand l'étage n'a pas de pouvoir.")]
        [SerializeField] private GameObject powerGaugeRoot;
        [SerializeField] private Color segmentFullColor = new Color(0.25f, 0.82f, 0.36f);
        [SerializeField] private Color segmentChargingColor = new Color(0.25f, 0.82f, 0.36f, 0.45f);
        [Tooltip("Icône du pouvoir : prend l'icône du PowerData de l'étage (cachée s'il n'y a pas de pouvoir)")]
        [SerializeField] private Image powerIcon;
        [Tooltip("Barre de vie sous le % : Image en Image Type = Filled, Fill Method = Horizontal")]
        [SerializeField] private Image healthBar;
        [Tooltip("Les 3 petites cases 1 · 2 · 3 sous l'arme : celle de l'arme en main prend la couleur active")]
        [SerializeField] private Graphic[] weaponSlots = new Graphic[3];
        [SerializeField] private Color slotActiveColor = Color.white;
        [SerializeField] private Color slotInactiveColor = new Color(0.56f, 0.56f, 0.97f, 0.6f);
        [Tooltip("Case d'une arme pas encore ramassée (ex. la SMG au début de l'étage)")]
        [SerializeField] private Color slotLockedColor = new Color(0.35f, 0.35f, 0.35f, 0.35f);

        [Header("Réglages")]
        [Tooltip("Numéro affiché dans LEVEL. 0 = lu dans le nom de la scène (EP_01 → 1).")]
        [SerializeField] private int levelNumber = 0;
        [Tooltip("Couleur des PV quand la santé est critique")]
        [SerializeField] private Color criticalColor = Color.red;
        [Tooltip("Les chiffres 1 · 2 · 3, dans le même ordre que Weapon Slots")]
        [SerializeField] private Graphic[] weaponSlotNumbers = new Graphic[3];
        private PlayerInventory _inventory;
        private PlayerHealth _health;
        private PlayerScore _score;
        private WeaponManager _weapons;
        private PowerManager _powers;
        private Color _healthColor = Color.white;

        private void Awake()
        {
            if (player == null) player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) { Debug.LogWarning("[HUD] Aucun objet tagué Player : le HUD reste vide."); return; }

            _inventory = player.GetComponentInChildren<PlayerInventory>();
            _health = player.GetComponentInChildren<PlayerHealth>();
            _score = player.GetComponentInChildren<PlayerScore>();
            _weapons = player.GetComponentInChildren<WeaponManager>();
            _powers = player.GetComponentInChildren<PowerManager>();
            if (healthText != null) _healthColor = healthText.color;
        }

        private void OnEnable()
        {
            if (_inventory != null) { _inventory.AmmoChanged += ShowAmmo; _inventory.KeyCollected += OnKey; }
            if (_health != null) _health.HealthChanged += ShowHealth;
            if (_score != null) { _score.ScoreChanged += ShowScore; _score.LivesChanged += ShowLives; }
            if (_weapons != null) _weapons.WeaponChanged += ShowWeapon;
            if (_powers != null) _powers.ChargesChanged += ShowPower;
        }

        private void OnDisable()
        {
            if (_inventory != null) { _inventory.AmmoChanged -= ShowAmmo; _inventory.KeyCollected -= OnKey; }
            if (_health != null) _health.HealthChanged -= ShowHealth;
            if (_score != null) { _score.ScoreChanged -= ShowScore; _score.LivesChanged -= ShowLives; }
            if (_weapons != null) _weapons.WeaponChanged -= ShowWeapon;
            if (_powers != null) _powers.ChargesChanged -= ShowPower;
        }

        private void Start()
        {
            // tout afficher une première fois (les scripts du joueur ont pu prévenir avant que le HUD n'écoute)
            SetText(levelText, (levelNumber > 0 ? levelNumber : LevelFromScene()).ToString());
            ShowScore(_score != null ? _score.Score : 0);
            ShowLives(_score != null ? _score.Lives : 0);
            if (_health != null) ShowHealth(_health.Health, _health.MaxHealth); else SetText(healthText, "-");
            ShowAmmo(_inventory != null ? _inventory.Ammo : 0);
            ShowKeys();
            if (_weapons != null) ShowWeapon(_weapons.CurrentSlot, _weapons.CurrentWeapon); else SetText(weaponText, "-");
            if (_powers != null) ShowPower(_powers.Charges, _powers.MaxCharges); else ShowPower(0, 0);
        }

        private void Update()
        {
            // la recharge du pouvoir avance en continu : seule la barre est mise à jour à chaque image
            if (powerBar != null && _powers != null && _powers.MaxCharges > 0)
                powerBar.fillAmount = Mathf.Clamp01((_powers.Charges + (_powers.Charges < _powers.MaxCharges ? _powers.RechargeProgress : 0f)) / _powers.MaxCharges);
            UpdateSegments();
        }

        // ---------------------------------------------------------------- affichage

        private void ShowScore(int score) => SetText(scoreText, score.ToString());

        private void ShowLives(int lives) => SetText(livesText, lives.ToString());

        private void ShowHealth(float hp, float max)
        {
            int percent = max > 0f ? Mathf.CeilToInt(hp / max * 100f) : 0;
            SetText(healthText, $"{percent}%");
            if (healthBar != null) healthBar.fillAmount = max > 0f ? Mathf.Clamp01(hp / max) : 0f;
            if (healthText != null) healthText.color = _health != null && (_health.IsCritical || _health.IsDead) ? criticalColor : _healthColor;
        }

        private void ShowAmmo(int ammo) => SetText(ammoText, $"{ammo}<size=60%>/{PlayerInventory.MaxAmmo}</size>");

        private void OnKey(KeyColor color) => ShowKeys();

        private void ShowKeys()
        {
            if (silverKeyIcon != null) silverKeyIcon.SetActive(_inventory != null && _inventory.HasKey(KeyColor.Silver));
            if (goldKeyIcon != null) goldKeyIcon.SetActive(_inventory != null && _inventory.HasKey(KeyColor.Gold));
        }

        private void ShowWeapon(int slot, Weapon weapon)
        {
            string name = weapon != null && weapon.Data != null ? weapon.Data.DisplayName : "-";
            SetText(weaponText, name.ToUpperInvariant());
            for (int i = 0; i < weaponSlots.Length; i++)
            {
                Color c = i == slot ? slotActiveColor
                        : _weapons != null && !_weapons.IsUnlocked(i) ? slotLockedColor
                        : slotInactiveColor;
                if (weaponSlots[i] != null) weaponSlots[i].color = c;
                if (i < weaponSlotNumbers.Length && weaponSlotNumbers[i] != null) weaponSlotNumbers[i].color = c;
            }
            if (weaponIcon != null)
            {
                // l'icône de la fiche de l'arme d'abord (armes différentes à chaque étage), sinon celle du HUD
                Sprite icon = weapon != null && weapon.Data != null && weapon.Data.HudIcon != null ? weapon.Data.HudIcon
                            : slot >= 0 && slot < weaponIcons.Length ? weaponIcons[slot] : null;
                weaponIcon.enabled = icon != null;
                weaponIcon.sprite = icon;
            }
        }

        /// <summary>Une case par charge : pleine = vert, celle qui se recharge se remplit, les autres sont vides.</summary>
        private void UpdateSegments()
        {
            bool has = _powers != null && _powers.ActivePower != null && _powers.MaxCharges > 0;
            if (powerGaugeRoot != null && powerGaugeRoot.activeSelf != has) powerGaugeRoot.SetActive(has);
            if (powerSegments == null || powerSegments.Length == 0) return;
            int charges = has ? _powers.Charges : 0, max = has ? _powers.MaxCharges : 0;
            for (int i = 0; i < powerSegments.Length; i++)
            {
                Image seg = powerSegments[i];
                if (seg == null) continue;
                seg.enabled = has && i < max;                          // pas plus de cases que de charges
                if (!seg.enabled) continue;
                if (i < charges) { seg.fillAmount = 1f; seg.color = segmentFullColor; }
                else if (i == charges) { seg.fillAmount = _powers.RechargeProgress; seg.color = segmentChargingColor; }
                else { seg.fillAmount = 0f; seg.color = segmentChargingColor; }
            }
        }

        private void ShowPower(int charges, int max)
        {
            bool has = _powers != null && _powers.ActivePower != null && _powers.ActivePower.Data != null;
            SetText(powerText, has ? _powers.ActivePower.Data.DisplayName.ToUpperInvariant() : "-");
            if (powerIcon != null)
            {
                Sprite icon = has ? _powers.ActivePower.Data.Icon : null;
                powerIcon.enabled = icon != null;
                powerIcon.sprite = icon;
            }
            UpdateSegments();
            if (powerBar != null)
            {
                powerBar.enabled = has;
                powerBar.fillAmount = max > 0 ? (float)charges / max : 0f;
            }
        }

        private static void SetText(TMP_Text t, string value) { if (t != null) t.text = value; }

        private static int LevelFromScene()
        {
            Match m = Regex.Match(SceneManager.GetActiveScene().name, @"\d+");
            return m.Success ? int.Parse(m.Value) : 1;
        }
    }
}
