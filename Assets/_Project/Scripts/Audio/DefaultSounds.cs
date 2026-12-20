// ------------------------------------------------------------
// Fichier : DefaultSounds.cs
// Autrice : SD — créé le 20/12/2026
// Rôle    : sons par défaut utilisés quand un objet n'a pas de son
//           réglé : porte verrouillée (Door) et pas des ennemis
//           (EnemyAI). Évite de régénérer les niveaux ou de modifier
//           les prefabs. Réglage : Data/Resources/DefaultSounds.asset.
// ------------------------------------------------------------
using UnityEngine;

namespace ChaosTower.Audio
{
    [CreateAssetMenu(fileName = "DefaultSounds", menuName = "ChaosTower/Default Sounds")]
    public class DefaultSounds : ScriptableObject
    {
        [Tooltip("Porte verrouillée sans la clé (SFX_Door_Locked)")]
        [SerializeField] private AudioClip lockedDoor;
        [Tooltip("Pas des ennemis pendant la patrouille et la poursuite (SFX_EP1_Footstep)")]
        [SerializeField] private AudioClip enemyFootstep;
        [Tooltip("Volume des pas des ennemis, un peu sous leurs cris")]
        [Range(0f, 1f)] [SerializeField] private float enemyFootstepVolume = 0.6f;

        private static DefaultSounds _instance;
        private static bool _loaded;

        private static DefaultSounds Instance
        {
            get
            {
                if (!_loaded) { _instance = Resources.Load<DefaultSounds>("DefaultSounds"); _loaded = true; }
                return _instance;
            }
        }

        public static AudioClip LockedDoor => Instance != null ? Instance.lockedDoor : null;
        public static AudioClip EnemyFootstep => Instance != null ? Instance.enemyFootstep : null;
        public static float EnemyFootstepVolume => Instance != null ? Instance.enemyFootstepVolume : 0.6f;
    }
}
