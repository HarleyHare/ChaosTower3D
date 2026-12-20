// ------------------------------------------------------------
// Fichier : VolumeOptions.cs
// Autrice : SD — créé le 19/12/2026
// Rôle    : curseur de volume général du panneau Options (menu et
//           pauses des étages). À poser sur le panneau Options :
//           il suit le panneau quand on le copie dans une pause.
//           - chaque mouvement du curseur applique le volume et
//             l'enregistre dans PlayerPrefs (« Volume_Master ») ;
//           - le volume enregistré est appliqué au lancement du jeu et
//             à chaque scène chargée, même si Options n'est jamais ouvert ;
//           - à l'ouverture du panneau, le curseur reprend la valeur
//             enregistrée.
// Le volume général passe par AudioListener.volume : il règle tous
// les sons du jeu d'un coup (musiques, ambiances, effets).
// ------------------------------------------------------------
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ChaosTower.Audio
{
    public class VolumeOptions : MonoBehaviour
    {
        public const string PrefKey = "Volume_Master";

        [Tooltip("Le curseur Volume du panneau. Vide = cherché automatiquement (curseur dont le nom ou le parent contient « Volume »)")]
        [SerializeField] private Slider volumeSlider;

        /// <summary>Volume enregistré, entre 0 et 1 (1 par défaut).</summary>
        public static float SavedVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(PrefKey, 1f));

        // Au lancement du jeu, avant la première scène
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyOnLaunch()
        {
            Apply(SavedVolume);
            SceneManager.sceneLoaded -= OnSceneLoaded; // évite un double abonnement (domain reload désactivé)
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // À chaque scène chargée (menu, étages, rechargement après une mort)
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Apply(SavedVolume);

        private static void Apply(float volume) => AudioListener.volume = Mathf.Clamp01(volume);

        /// <summary>Applique le volume (0 à 1) et l'enregistre tout de suite.</summary>
        public static void SetVolume(float volume)
        {
            volume = Mathf.Clamp01(volume);
            Apply(volume);
            PlayerPrefs.SetFloat(PrefKey, volume);
            PlayerPrefs.Save();
        }

        private void Awake()
        {
            if (volumeSlider == null) volumeSlider = FindVolumeSlider();
            if (volumeSlider == null) Debug.LogWarning("[VolumeOptions] Aucun curseur Volume trouvé : glisse-le dans le champ Volume Slider.", this);
        }

        private void OnEnable()
        {
            if (volumeSlider == null) return;
            volumeSlider.SetValueWithoutNotify(Mathf.Lerp(volumeSlider.minValue, volumeSlider.maxValue, SavedVolume));
            volumeSlider.onValueChanged.AddListener(OnSliderChanged);
        }

        private void OnDisable()
        {
            if (volumeSlider != null) volumeSlider.onValueChanged.RemoveListener(OnSliderChanged);
        }

        // normalizedValue : marche quelles que soient les bornes du curseur (0-1, 0-100…)
        private void OnSliderChanged(float _) => SetVolume(volumeSlider.normalizedValue);

        private Slider FindVolumeSlider()
        {
            foreach (Slider s in GetComponentsInChildren<Slider>(true))
            {
                bool named = s.name.ToLower().Contains("volume")
                             || (s.transform.parent != null && s.transform.parent.name.ToLower().Contains("volume"));
                if (named) return s;
            }
            return null;
        }
    }
}
