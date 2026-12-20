// ------------------------------------------------------------
// Fichier : UIButtonSounds.cs
// Autrice : SD — créé le 20/12/2026
// Rôle    : son de clic sur tous les boutons de l'interface (menu,
//           pause, options, fin d'étage, game over), sans rien régler
//           dans les scènes. Au chargement de chaque scène, ajoute le
//           son à chaque bouton (même ceux des panneaux cachés).
//           Réglage : Data/Resources/UISounds.asset (son et volume).
//           Le son suit le curseur « Effets » des options
//           (AudioListener.volume) et joue aussi pendant la pause.
// ------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ChaosTower.Audio
{
    [CreateAssetMenu(fileName = "UISounds", menuName = "ChaosTower/UI Sounds")]
    public class UIButtonSounds : ScriptableObject
    {
        [Tooltip("Son joué à chaque clic sur un bouton (SFX_UI_Click)")]
        [SerializeField] private AudioClip click;
        [Range(0f, 1f)] [SerializeField] private float volume = 0.8f;

        private static UIButtonSounds _settings;
        private static AudioSource _source;
        private static readonly HashSet<Button> _hooked = new HashSet<Button>();

        // Après le chargement de la première scène du jeu
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            _settings = Resources.Load<UIButtonSounds>("UISounds");
            _hooked.Clear();
            if (_settings == null || _settings.click == null) return;

            SceneManager.sceneLoaded -= OnSceneLoaded; // évite un double abonnement (domain reload désactivé)
            SceneManager.sceneLoaded += OnSceneLoaded;
            HookButtons();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => HookButtons();

        private static void HookButtons()
        {
            _hooked.RemoveWhere(b => b == null); // boutons des scènes déchargées
            foreach (Button button in Object.FindObjectsByType<Button>(FindObjectsInactive.Include))
            {
                if (!_hooked.Add(button)) continue; // déjà équipé
                button.onClick.AddListener(PlayClick);
            }
        }

        private static void PlayClick()
        {
            if (_settings == null || _settings.click == null) return;
            if (_source == null)
            {
                var go = new GameObject("UIClickSound");
                Object.DontDestroyOnLoad(go);
                _source = go.AddComponent<AudioSource>();
                _source.playOnAwake = false;
                _source.spatialBlend = 0f;          // son 2D
                _source.ignoreListenerPause = true; // audible dans le menu pause
            }
            _source.PlayOneShot(_settings.click, _settings.volume);
        }
    }
}
