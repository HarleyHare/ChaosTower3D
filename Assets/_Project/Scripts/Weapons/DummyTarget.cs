// ------------------------------------------------------------
// Fichier : DummyTarget.cs
// Autrice : SD — créé le 03/11/2026
// Rôle : cible de test pour les armes (remplacée plus tard par
//        les vrais ennemis d'Emma). Rougit quand on la touche,
//        disparaît à 0 PV, peut réapparaître.
// Modifs : 18/11/2026 SD — sons de blessure et de mort (3D)
//          11/12/2026 SD — peut être figée (IFreezable) : devient bleue
// ------------------------------------------------------------
using UnityEngine;

namespace ChaosTower.Weapons
{
    public class DummyTarget : MonoBehaviour, IDamageable, IFreezable
    {
        [Tooltip("30 = ennemi de base, 20 = rapide, 80 = boss")]
        [Range(1f, 200f)] [SerializeField] private float maxHealth = 30f;
        [Tooltip("Réapparaît après ce délai (0 = jamais)")]
        [Range(0f, 10f)] [SerializeField] private float respawnDelay = 2f;

        [Header("Sons (3D)")]
        [Tooltip("Un son est choisi au hasard à chaque blessure")]
        [SerializeField] private AudioClip[] hurtSounds;
        [Tooltip("Un son est choisi au hasard à chaque mort")]
        [SerializeField] private AudioClip[] deathSounds;

        private float _health;
        private Renderer _renderer;
        private Collider _collider;
        private MaterialPropertyBlock _block;
        private float _flashUntil;
        private AudioSource _audio;
        private float _frozenUntil;

        private static readonly Color FrozenColor = new Color(0.4f, 0.75f, 1f);

        public bool IsFrozen => Time.time < _frozenUntil;

        /// <summary>Gel du pouvoir de l'étage 3 : la cible devient bleue (une vraie IA arrêterait aussi de bouger et d'attaquer).</summary>
        public void Freeze(float duration)
        {
            if (_health <= 0f) return;
            _frozenUntil = Mathf.Max(_frozenUntil, Time.time + duration);
            SetColor(FrozenColor);
        }

        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            _collider = GetComponent<Collider>();
            _block = new MaterialPropertyBlock();
            _health = maxHealth;

            // Son 3D réglé comme les ennemis du TDD : atténuation linéaire de 2 à 30 m
            _audio = GetComponent<AudioSource>();
            if (_audio == null) _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 1f;
            _audio.rolloffMode = AudioRolloffMode.Linear;
            _audio.minDistance = 2f;
            _audio.maxDistance = 30f;
        }

        public void TakeDamage(float amount, Vector3 from)
        {
            if (_health <= 0f) return;

            _health -= amount;
            Debug.Log($"{name} : -{amount:0.0} PV (reste {Mathf.Max(_health, 0f):0.0}/{maxHealth})");
            _flashUntil = Time.time + 0.1f;
            SetColor(Color.red);

            if (_health <= 0f) Die();
            else PlayRandom(hurtSounds);
        }

        private void Update()
        {
            // Rouge pendant le flash de dégâts, puis bleu si figée, sinon blanc
            if (_flashUntil > 0f && Time.time >= _flashUntil)
            {
                _flashUntil = 0f;
                SetColor(IsFrozen ? FrozenColor : Color.white);
            }
            else if (_flashUntil == 0f && _frozenUntil > 0f && !IsFrozen)
            {
                _frozenUntil = 0f;
                SetColor(Color.white);
            }
        }

        private void Die()
        {
            Debug.Log($"{name} est mort");
            PlayRandom(deathSounds);
            SetVisible(false);
            if (respawnDelay > 0f) Invoke(nameof(Respawn), respawnDelay);
        }

        private void Respawn()
        {
            _health = maxHealth;
            _frozenUntil = 0f;
            SetColor(Color.white);
            SetVisible(true);
        }

        private void PlayRandom(AudioClip[] clips)
        {
            if (clips == null || clips.Length == 0) return;
            AudioClip clip = clips[Random.Range(0, clips.Length)];
            if (clip == null) return;
            _audio.pitch = Random.Range(0.95f, 1.05f);
            _audio.PlayOneShot(clip);
        }

        private void SetVisible(bool visible)
        {
            if (_renderer != null) _renderer.enabled = visible;
            if (_collider != null) _collider.enabled = visible;
        }

        private void SetColor(Color color)
        {
            if (_renderer == null) return;
            _renderer.GetPropertyBlock(_block);
            _block.SetColor("_BaseColor", color); // propriété de couleur des matériaux URP
            _renderer.SetPropertyBlock(_block);
        }
    }
}
