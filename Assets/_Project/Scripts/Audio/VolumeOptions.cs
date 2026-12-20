// ------------------------------------------------------------
// Fichier : VolumeOptions.cs
// Autrice : SD — créé le 19/12/2026
// Modifié : EL — 20/12/2026 : deux curseurs (musique / effets) et
//           bouton « Reset default parameters ».
// Rôle    : curseurs de volume du panneau Options (menu et pauses
//           des étages). À poser sur le panneau Options.
//           - Effets : AudioListener.volume (tous les sons du jeu) ;
//           - Musique : les sources qui portent MusicVolume (Musique,
//             Ambiance…) ignorent le volume des effets et suivent
//             seulement le curseur Musique ;
//           - chaque mouvement de curseur applique le volume et
//             l'enregistre dans PlayerPrefs ;
//           - le volume enregistré est appliqué au lancement du jeu et
//             à chaque scène chargée, même si Options n'est jamais ouvert ;
//           - à l'ouverture du panneau, les curseurs reprennent les
//             valeurs enregistrées ;
//           - ResetToDefault() (bouton Reset) remet tout à 100 %.
// ------------------------------------------------------------
using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ChaosTower.Audio
{
    public class VolumeOptions : MonoBehaviour
    {
        public const string MusicKey = "Volume_Music";
        public const string SfxKey = "Volume_SFX";
        private const string OldKey = "Volume_Master";   // ancienne version : un seul curseur

        [Tooltip("Curseur « music ». Vide = 1er curseur trouvé sous un objet « Volume »")]
        [SerializeField] private Slider musicSlider;
        [Tooltip("Curseur « sound effects ». Vide = 2e curseur trouvé sous un objet « Volume »")]
        [SerializeField] private Slider sfxSlider;

        /// <summary>Prévient les sources de musique (MusicVolume) quand le volume musique change.</summary>
        public static event Action<float> MusicVolumeChanged;

        /// <summary>Volume musique enregistré, entre 0 et 1 (1 par défaut).</summary>
        public static float MusicVolume =>
            Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, PlayerPrefs.GetFloat(OldKey, 1f)));

        /// <summary>Volume des effets enregistré, entre 0 et 1 (1 par défaut).</summary>
        public static float SfxVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, 1f));

        // Au lancement du jeu, avant la première scène
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyOnLaunch()
        {
            AudioListener.volume = SfxVolume;
            SceneManager.sceneLoaded -= OnSceneLoaded; // évite un double abonnement (domain reload désactivé)
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // À chaque scène chargée (menu, étages, rechargement après une mort)
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => AudioListener.volume = SfxVolume;

        public static void SetMusicVolume(float v)
        {
            v = Mathf.Clamp01(v);
            PlayerPrefs.SetFloat(MusicKey, v);
            PlayerPrefs.Save();
            MusicVolumeChanged?.Invoke(v);
        }

        public static void SetSfxVolume(float v)
        {
            v = Mathf.Clamp01(v);
            AudioListener.volume = v;
            PlayerPrefs.SetFloat(SfxKey, v);
            PlayerPrefs.Save();
        }

        /// <summary>Bouton « Reset default parameters » : tout à 100 %.</summary>
        public void ResetToDefault()
        {
            SetMusicVolume(1f);
            SetSfxVolume(1f);
            ShowSaved();
        }

        private void Awake()
        {
            if (musicSlider == null || sfxSlider == null)
            {
                Slider[] found = FindVolumeSliders();
                if (musicSlider == null && found.Length > 0) musicSlider = found[0];
                if (sfxSlider == null && found.Length > 1) sfxSlider = found[1];
            }
            if (musicSlider == null) Debug.LogWarning("[VolumeOptions] Curseur musique introuvable : glisse-le dans Music Slider.", this);
            if (sfxSlider == null) Debug.LogWarning("[VolumeOptions] Curseur effets introuvable : glisse-le dans Sfx Slider.", this);
        }

        private void OnEnable()
        {
            ShowSaved();
            if (musicSlider != null) musicSlider.onValueChanged.AddListener(OnMusicChanged);
            if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        }

        private void OnDisable()
        {
            if (musicSlider != null) musicSlider.onValueChanged.RemoveListener(OnMusicChanged);
            if (sfxSlider != null) sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
        }

        // normalizedValue : marche quelles que soient les bornes du curseur (0-1, 0-100…)
        private void OnMusicChanged(float _) => SetMusicVolume(musicSlider.normalizedValue);
        private void OnSfxChanged(float _) => SetSfxVolume(sfxSlider.normalizedValue);

        // les curseurs reprennent les valeurs enregistrées
        private void ShowSaved()
        {
            if (musicSlider != null)
                musicSlider.SetValueWithoutNotify(Mathf.Lerp(musicSlider.minValue, musicSlider.maxValue, MusicVolume));
            if (sfxSlider != null)
                sfxSlider.SetValueWithoutNotify(Mathf.Lerp(sfxSlider.minValue, sfxSlider.maxValue, SfxVolume));
        }

        // curseurs dont le nom ou le parent contient « Volume », dans l'ordre de la Hierarchy
        private Slider[] FindVolumeSliders()
        {
            var list = new System.Collections.Generic.List<Slider>();
            foreach (Slider s in GetComponentsInChildren<Slider>(true))
            {
                bool named = s.name.ToLower().Contains("volume")
                             || (s.transform.parent != null && s.transform.parent.name.ToLower().Contains("volume"));
                if (named) list.Add(s);
            }
            return list.ToArray();
        }
    }
}