// ------------------------------------------------------------
// Fichier : PickupSounds.cs
// Autrice : SD — créé le 19/12/2026
// Rôle    : sons de ramassage par défaut, par catégorie (trésor,
//           soin, munitions, arme, vie bonus, clé). Utilisés par
//           ItemPickup et KeyPickup quand leur champ Pickup Sound est
//           vide : pas besoin de régler chaque objet posé par le
//           LevelBuilder. Le fichier de réglage est
//           Data/Resources/PickupSounds.asset.
// ------------------------------------------------------------
using ChaosTower.Level;
using UnityEngine;

namespace ChaosTower.Audio
{
    [CreateAssetMenu(fileName = "PickupSounds", menuName = "ChaosTower/Pickup Sounds")]
    public class PickupSounds : ScriptableObject
    {
        [Tooltip("Petits trésors (croix, calice)")]
        [SerializeField] private AudioClip treasureSmall;
        [Tooltip("Gros trésors (coffre, couronne)")]
        [SerializeField] private AudioClip treasureBig;
        [Tooltip("Points à partir desquels un trésor est « gros »")]
        [SerializeField] private int bigTreasureFrom = 1000;
        [SerializeField] private AudioClip health;
        [SerializeField] private AudioClip ammo;
        [Tooltip("Arme ramassée (arme rafale)")]
        [SerializeField] private AudioClip weapon;
        [SerializeField] private AudioClip extraLife;
        [SerializeField] private AudioClip key;

        private static PickupSounds _instance;
        private static bool _loaded;

        private static PickupSounds Instance
        {
            get
            {
                if (!_loaded) { _instance = Resources.Load<PickupSounds>("PickupSounds"); _loaded = true; }
                return _instance;
            }
        }

        /// <summary>Son par défaut d'un objet ramassé (null si aucun).</summary>
        public static AudioClip For(PickupType type, int amount)
        {
            PickupSounds s = Instance;
            if (s == null) return null;
            switch (type)
            {
                case PickupType.Treasure: return amount >= s.bigTreasureFrom ? s.treasureBig : s.treasureSmall;
                case PickupType.Health: return s.health;
                case PickupType.Ammo: return s.ammo;
                case PickupType.Weapon: return s.weapon;
                case PickupType.ExtraLife: return s.extraLife;
            }
            return null;
        }

        /// <summary>Son par défaut d'une clé (null si aucun).</summary>
        public static AudioClip ForKey() => Instance != null ? Instance.key : null;
    }
}
