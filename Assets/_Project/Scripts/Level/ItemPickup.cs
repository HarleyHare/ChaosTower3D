// ------------------------------------------------------------
// Fichier : ItemPickup.cs
// Autrice : SS — créé le 28/11/2026
// Rôle    : objet ramassé quand le joueur entre dans sa case :
//           trésor (score), nourriture et trousse (PV), munitions,
//           mitraillette, sphère 1-UP. Comme dans Wolfenstein, un soin
//           ou des munitions inutiles restent au sol.
// Posé et réglé automatiquement par le LevelBuilder sur les cases
// « Pickup », d'après leur couleur (légende).
// Modifs : 19/12/2026 SD — son par défaut selon le type si Pickup Sound est vide
// ------------------------------------------------------------
using ChaosTower.Player;
using ChaosTower.Weapons;
using UnityEngine;

namespace ChaosTower.Level
{
    public enum PickupType { Treasure, Health, Ammo, Weapon, ExtraLife }

    public class ItemPickup : MonoBehaviour
    {
        public PickupType type = PickupType.Treasure;
        [Tooltip("Trésor : points · Soin : PV en % · Munitions : balles · Arme : balles données avec")]
        public int amount = 100;
        [Tooltip("Soin seulement : ne se ramasse que si la santé est à ce % ou moins (0 = toujours). Ex. le sang : 10.")]
        [Range(0, 100)] public int onlyIfHealthBelow = 0;
        [Tooltip("Arme : emplacement débloqué (2 = arme rafale)")]
        [Range(0, 2)] public int weaponSlot = WeaponManager.AutomaticSlot;
        public AudioClip pickupSound;

        private void OnTriggerEnter(Collider other)
        {
            var player = other.GetComponentInParent<PlayerInventory>();
            if (player == null) return;                         // pas le joueur
            if (!Apply(player.gameObject)) return;              // inutile pour l'instant : reste au sol

            AudioClip clip = pickupSound != null ? pickupSound : Audio.PickupSounds.For(type, amount); // vide : son par défaut
            if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position);
            Destroy(gameObject);
        }

        private bool Apply(GameObject player)
        {
            var inventory = player.GetComponent<PlayerInventory>();
            var health = player.GetComponent<PlayerHealth>();
            var score = player.GetComponent<PlayerScore>();
            var weapons = player.GetComponentInChildren<WeaponManager>();

            switch (type)
            {
                case PickupType.Treasure:
                    if (score == null) { Debug.LogWarning("[ItemPickup] Il manque PlayerScore sur le Player."); return false; }
                    score.AddScore(amount);
                    return true;

                case PickupType.Health:
                    if (health == null) return false;
                    if (onlyIfHealthBelow > 0 && health.Health > health.MaxHealth * onlyIfHealthBelow / 100f) return false;
                    return health.Heal(health.MaxHealth * amount / 100f);

                case PickupType.Ammo:
                    return inventory.AddAmmo(amount);

                case PickupType.Weapon:
                    return weapons != null && weapons.GiveWeapon(weaponSlot, amount);

                case PickupType.ExtraLife:
                    // 1-UP de Wolfenstein : une vie, tous les PV, 25 balles
                    if (score != null) score.AddLife();
                    if (health != null) health.Heal(health.MaxHealth);
                    inventory.AddAmmo(25);
                    return true;                                 // toujours ramassée
            }
            return false;
        }

        /// <summary>Réglage d'après la couleur de la carte (légende du projet). Renvoie false si la couleur n'est pas connue.</summary>
        public bool ConfigureFromColor(Color32 c)
        {
            switch ($"{c.r:X2}{c.g:X2}{c.b:X2}")
            {
                case "FBCFE8": Set(PickupType.Treasure, 100); break;    // croix
                case "F9A8D4": Set(PickupType.Treasure, 500); break;    // calice
                case "EC4899": Set(PickupType.Treasure, 1000); break;   // coffre
                case "BE185D": Set(PickupType.Treasure, 5000); break;   // couronne
                case "D9F99D": Set(PickupType.Health, 4); break;        // gamelle
                case "A3E635": Set(PickupType.Health, 10); break;       // assiette
                case "65A30D": Set(PickupType.Health, 25); break;       // trousse de soin
                case "E6FABE": Set(PickupType.Health, 1); onlyIfHealthBelow = 10; break;   // sang
                case "93C5FD": Set(PickupType.Weapon, 6); break;        // arme rapide
                case "1D4ED8": Set(PickupType.Ammo, 8); break;          // chargeur
                case "990030": Set(PickupType.ExtraLife, 1); break;     // sphère 1-UP
                default: return false;
            }
            return true;
        }

        private void Set(PickupType t, int a) { type = t; amount = a; }
    }
}
