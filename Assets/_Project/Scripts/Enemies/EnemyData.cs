// ------------------------------------------------------------
// Fichier : EnemyData.cs
// Autrice : EL — créé le 12/12/2026
// Modifs  : 13/12/2026 EL — images : la planche entière (8 directions)
// Rôle    : fiche d'un type d'ennemi (vie, score, vitesse, vue,
//           attaque, butin, sons, images). Un fichier par type et
//           par univers : Stormtrooper, Droïde, Vador…
// ------------------------------------------------------------
using UnityEngine;

namespace ChaosTower.Enemies
{
    [CreateAssetMenu(menuName = "ChaosTower/Enemy Data", fileName = "EnemyData")]
    public class EnemyData : ScriptableObject
    {
        [Header("Vie et score (MGDD)")]
        [Range(1f, 500f)] public float maxHealth = 30f;
        public int scorePoints = 100;

        [Header("Déplacement (m/s)")]
        [Range(0.5f, 10f)] public float patrolSpeed = 1.5f;
        [Range(0.5f, 12f)] public float chaseSpeed = 3f;

        [Header("Perception")]
        [Tooltip("Distance à laquelle il voit le joueur, en mètres.")]
        [Range(2f, 60f)] public float sightRange = 25f;
        [Tooltip("Angle de vue total, en degrés (tant qu'il n'est pas en alerte).")]
        [Range(30f, 360f)] public float fieldOfView = 120f;

        [Header("Attaque")]
        [Tooltip("Distance à partir de laquelle il s'arrête pour tirer, en mètres.")]
        [Range(1f, 40f)] public float attackRange = 15f;
        [Tooltip("Dégâts d'un coup réussi (avant le multiplicateur de difficulté).")]
        [Range(0f, 100f)] public float damage = 8f;
        [Tooltip("Secondes entre deux tirs.")]
        [Range(0.2f, 5f)] public float attackCooldown = 1.2f;
        [Tooltip("Chance de toucher tout près (1 = toujours).")]
        [Range(0f, 1f)] public float accuracyNear = 0.7f;
        [Tooltip("Chance de toucher au bout de Attack Range.")]
        [Range(0f, 1f)] public float accuracyFar = 0.25f;
        [Tooltip("Ses tirs alertent les ennemis dans ce rayon (0 = silencieux).")]
        [Range(0f, 40f)] public float shotNoiseRadius = 15f;

        [Header("Butin")]
        [Tooltip("Prefab du chargeur de 4 balles (ItemPickup type Ammo).")]
        public GameObject ammoDropPrefab;
        [Range(0f, 1f)] public float dropChance = 0.5f;

        [Header("Sons (3D)")]
        public AudioClip alertSound;
        public AudioClip attackSound;
        public AudioClip[] hurtSounds;
        public AudioClip[] deathSounds;

        [Header("Images : la planche entière")]
        [Tooltip("Sélectionne les 48 images découpées de la planche et glisse-les d'un coup sur ce titre. L'ordre est remis tout seul.")]
        public Sprite[] frames;
        [Range(1f, 20f)] public float animFps = 6f;

        // remet les images dans l'ordre de leur numéro (_0, _1 … _47), quel que soit l'ordre du glisser-déposer
        private void OnValidate()
        {
            if (frames != null) System.Array.Sort(frames, (a, b) => Number(a).CompareTo(Number(b)));
        }

        private static int Number(Sprite s)
        {
            if (s == null) return int.MaxValue;
            int i = s.name.LastIndexOf('_');
            return i >= 0 && int.TryParse(s.name.Substring(i + 1), out int n) ? n : int.MaxValue;
        }
    }
}