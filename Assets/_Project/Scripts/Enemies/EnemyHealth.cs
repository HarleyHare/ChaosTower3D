// ------------------------------------------------------------
// Fichier : EnemyHealth.cs
// Autrice : EL — créé le 12/12/2026
// Rôle    : vie d'un ennemi. Reçoit les dégâts (IDamageable),
//           prévient l'IA (Damaged, Died), compte l'ennemi pour
//           l'écran de fin (LevelStats), donne les points au
//           joueur et lâche parfois un chargeur à sa mort.
// À mettre sur la racine du prefab de l'ennemi.
// ------------------------------------------------------------
using System;
using ChaosTower.Level;
using ChaosTower.Player;
using UnityEngine;

namespace ChaosTower.Enemies
{
    [RequireComponent(typeof(AudioSource))]
    public class EnemyHealth : MonoBehaviour, IDamageable
    {
        [Tooltip("Fiche du type d'ennemi (vie, sons, images…).")]
        [SerializeField] private EnemyData data;

        /// <summary>Touché mais pas mort (l'IA passe en alerte).</summary>
        public event Action Damaged;
        /// <summary>Mort (l'IA s'arrête, l'image passe à la mort).</summary>
        public event Action Died;

        public EnemyData Data => data;
        public bool IsDead => _health <= 0f;

        private float _health;
        private AudioSource _audio;
        private EnemyView _view;

        private void Awake()
        {
            _health = data.maxHealth;
            _view = GetComponentInChildren<EnemyView>();
            // son 3D réglé comme la cible de Sonja : atténuation linéaire de 2 à 30 m
            _audio = GetComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 1f;
            _audio.rolloffMode = AudioRolloffMode.Linear;
            _audio.minDistance = 2f;
            _audio.maxDistance = 30f;
        }

        private void Start() => LevelStats.RegisterEnemy();

        public void TakeDamage(float amount, Vector3 from)
        {
            if (IsDead) return;
            _health -= amount;
            if (_health <= 0f) { Die(); return; }

            Play(data.hurtSounds);
            if (_view != null) _view.PlayHurt();
            Damaged?.Invoke();
        }

        private void Die()
        {
            Play(data.deathSounds);
            if (_view != null) _view.PlayDeath();
            LevelStats.EnemyKilled();

            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                PlayerScore score = player.GetComponent<PlayerScore>();
                if (score != null) score.AddScore(data.scorePoints);
            }

            // le corps ne bloque plus ni le joueur ni les tirs
            foreach (Collider c in GetComponents<Collider>()) c.enabled = false;

            if (data.ammoDropPrefab != null && UnityEngine.Random.value <= data.dropChance)
                Instantiate(data.ammoDropPrefab, new Vector3(transform.position.x, 0f, transform.position.z), Quaternion.identity);

            Died?.Invoke();
        }

        public void Play(AudioClip clip)
        {
            if (clip != null) _audio.PlayOneShot(clip);
        }

        private void Play(AudioClip[] clips)
        {
            if (clips == null || clips.Length == 0) return;
            Play(clips[UnityEngine.Random.Range(0, clips.Length)]);
        }
    }
}