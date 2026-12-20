// ------------------------------------------------------------
// Fichier : BossMusic.cs
// Autrice : EL — créé le 19/12/2026 (20/12 : suit le volume musique des Options)
// Rôle    : musique du boss. Quand le boss repère le joueur,
//           la musique du niveau baisse et la musique du boss démarre.
//           Quand le boss meurt, la musique du boss s'éteint en fondu
//           et celle du niveau revient.
// À mettre sur le prefab du boss (Officier, Voldemort, Vador).
// ------------------------------------------------------------
using System.Collections;
using ChaosTower.Audio;
using UnityEngine;

namespace ChaosTower.Enemies
{
    [RequireComponent(typeof(EnemyAI), typeof(EnemyHealth))]
    public class BossMusic : MonoBehaviour
    {
        [Tooltip("Musique du combat contre le boss (en boucle)")]
        [SerializeField] private AudioClip bossMusic;
        [Range(0f, 1f)] [SerializeField] private float volume = 0.5f;
        [Tooltip("Nom de l'objet qui porte la musique du niveau dans la scène")]
        [SerializeField] private string levelMusicObject = "Musique";
        [Tooltip("Durée des fondus, en secondes")]
        [Range(0.1f, 5f)] [SerializeField] private float fadeTime = 1.5f;

        private EnemyAI _ai;
        private EnemyHealth _health;
        private AudioSource _levelMusic;
        private float _levelVolume;
        private AudioSource _boss;
        private bool _started;

        private void Awake()
        {
            _ai = GetComponent<EnemyAI>();
            _health = GetComponent<EnemyHealth>();
        }

        private void OnEnable() => _health.Died += OnBossDied;
        private void OnDisable() => _health.Died -= OnBossDied;

        private void Update()
        {
            if (_started || bossMusic == null || _health.IsDead) return;
            // le boss a repéré le joueur : il le poursuit ou l'attaque
            if (_ai.State == EnemyState.Chase || _ai.State == EnemyState.Attack) StartBossMusic();
        }

        private void StartBossMusic()
        {
            _started = true;

            GameObject go = GameObject.Find(levelMusicObject);
            _levelMusic = go != null ? go.GetComponent<AudioSource>() : null;
            if (_levelMusic != null) _levelVolume = _levelMusic.volume;

            // objet à part (2D), pour que la musique continue même si le boss disparaît
            var holder = new GameObject("MusiqueBoss");
            _boss = holder.AddComponent<AudioSource>();
            _boss.clip = bossMusic;
            _boss.loop = true;
            _boss.spatialBlend = 0f;
            _boss.ignoreListenerVolume = true;   // suit le curseur « music », pas « sound effects »
            _boss.volume = 0f;
            if (_levelMusic != null) _boss.outputAudioMixerGroup = _levelMusic.outputAudioMixerGroup;
            _boss.Play();

            StartCoroutine(Fade(_boss, volume * VolumeOptions.MusicVolume, null));
            if (_levelMusic != null) StartCoroutine(Fade(_levelMusic, 0f, null));
        }

        private void OnBossDied()
        {
            if (!_started || _boss == null) return;
            // fondus lancés depuis la musique du boss : ils continuent même si le boss est détruit
            BossFader f = _boss.gameObject.AddComponent<BossFader>();
            f.Run(_boss, _levelMusic, _levelVolume, fadeTime);
        }

        private IEnumerator Fade(AudioSource src, float target, System.Action done)
        {
            float start = src.volume;
            for (float t = 0f; t < fadeTime && src != null; t += Time.unscaledDeltaTime)
            {
                src.volume = Mathf.Lerp(start, target, t / fadeTime);
                yield return null;
            }
            if (src != null) src.volume = target;
            done?.Invoke();
        }
    }

    /// <summary>Éteint la musique du boss et remet celle du niveau, puis se détruit.</summary>
    public class BossFader : MonoBehaviour
    {
        public void Run(AudioSource boss, AudioSource level, float levelVolume, float time)
            => StartCoroutine(Go(boss, level, levelVolume, time));

        private IEnumerator Go(AudioSource boss, AudioSource level, float levelVolume, float time)
        {
            float b0 = boss.volume;
            float l0 = level != null ? level.volume : 0f;
            for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
            {
                float k = t / time;
                boss.volume = Mathf.Lerp(b0, 0f, k);
                if (level != null) level.volume = Mathf.Lerp(l0, levelVolume, k);
                yield return null;
            }
            if (level != null) level.volume = levelVolume;
            Destroy(gameObject);
        }
    }
}