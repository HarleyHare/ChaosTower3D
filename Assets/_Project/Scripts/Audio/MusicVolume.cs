// ------------------------------------------------------------
// Fichier : MusicVolume.cs
// Autrice : EL — créé le 20/12/2026
// Rôle    : à mettre sur chaque source de musique ou d'ambiance
//           (objets Musique, Ambiance, MusiqueVictoire, musique du menu).
//           La source ignore le curseur « sound effects » et suit
//           seulement le curseur « music » des Options.
//           Le volume réglé dans l'Inspector reste le volume à 100 %.
// ------------------------------------------------------------
using UnityEngine;

namespace ChaosTower.Audio
{
    [RequireComponent(typeof(AudioSource))]
    public class MusicVolume : MonoBehaviour
    {
        private AudioSource _source;
        private float _baseVolume;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _baseVolume = _source.volume;
            _source.ignoreListenerVolume = true;   // pas touchée par le volume des effets
            Apply(VolumeOptions.MusicVolume);
        }

        private void OnEnable() => VolumeOptions.MusicVolumeChanged += Apply;
        private void OnDisable() => VolumeOptions.MusicVolumeChanged -= Apply;

        private void Apply(float music) => _source.volume = _baseVolume * music;
    }
}