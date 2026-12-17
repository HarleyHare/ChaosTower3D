// ------------------------------------------------------------
// Fichier : PlayWhenShown.cs
// Autrice : EL — créé le 14/12/2026
// Rôle    : joue le son de cet objet (ex. MUS_Victory) quand le
//           niveau est terminé, au même moment que l'écran de fin
//           (LevelExit.LevelCompleted). On peut choisir la sortie :
//           toutes, la principale ou l'optionnelle.
// À mettre sur n'importe quel objet de la scène, avec son Audio Source.
// ------------------------------------------------------------
using ChaosTower.Level;
using UnityEngine;

namespace ChaosTower.Audio
{
    [RequireComponent(typeof(AudioSource))]
    public class PlayWhenShown : MonoBehaviour
    {
        public enum Exit { Toutes, Principale, Optionnelle }

        [Tooltip("Pour quelle sortie le son se déclenche.")]
        [SerializeField] private Exit exit = Exit.Toutes;
        [Tooltip("Sons du niveau à couper à ce moment-là (vide = la musique du niveau continue).")]
        [SerializeField] private AudioSource[] stopOnShow;

        private AudioSource _audio;

        private void Awake()
        {
            _audio = GetComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.Stop();
        }

        private void OnEnable() => LevelExit.LevelCompleted += OnLevelCompleted;
        private void OnDisable() => LevelExit.LevelCompleted -= OnLevelCompleted;

        private void OnLevelCompleted()
        {
            if (exit == Exit.Principale && LevelExit.ByOptionalExit) return;
            if (exit == Exit.Optionnelle && !LevelExit.ByOptionalExit) return;

            foreach (AudioSource s in stopOnShow) if (s != null) s.Stop();
            _audio.Play();
        }
    }
}