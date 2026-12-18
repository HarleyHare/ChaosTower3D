// ------------------------------------------------------------
// Fichier : PlayerDeath.cs
// Autrice : EL — créé le 18/12/2026
// Rôle    : mort du joueur (MGDD §8). Écran rouge + son, puis :
//           il reste des vies → on recommence le niveau en cours
//           (100 PV, armes de base, score gardé) ;
//           plus de vies → écran GAME OVER (GameEndScreen).
// À mettre sur le Canvas de chaque étage.
// ------------------------------------------------------------
using System.Collections;
using ChaosTower.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ChaosTower.Player
{
    public class PlayerDeath : MonoBehaviour
    {
        [Header("Écran de mort")]
        [Tooltip("Image plein écran qui se colore en rouge à la mort")]
        [SerializeField] private Image fadeImage;
        [SerializeField] private Color fadeColor = new Color(0.55f, 0f, 0f, 0.85f);
        [Tooltip("Texte « YOU DIED » + vies restantes (caché au départ)")]
        [SerializeField] private TMP_Text messageText;
        [Tooltip("Secondes avant de recommencer le niveau ou d'afficher le GAME OVER")]
        [Range(0.5f, 5f)] [SerializeField] private float delay = 2.5f;

        [Header("Fin de partie")]
        [Tooltip("Écran GAME OVER du Canvas (GameEndScreen)")]
        [SerializeField] private GameEndScreen gameEndScreen;

        [Header("Sons")]
        [Tooltip("SFX_Player_LifeLost")]
        [SerializeField] private AudioClip lifeLostSound;
        [Tooltip("MUS_GameOver")]
        [SerializeField] private AudioClip gameOverMusic;
        [Tooltip("Sons du niveau à couper à la mort (Musique, Ambiance)")]
        [SerializeField] private AudioSource[] stopOnDeath;

        private bool _handling;
        private AudioSource _audio;

        private void Awake()
        {
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0f;
            if (fadeImage != null)
            {
                fadeImage.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, 0f);
                fadeImage.raycastTarget = false;
            }
            if (messageText != null) messageText.gameObject.SetActive(false);
        }

        private void OnEnable() => PlayerHealth.PlayerDied += OnPlayerDied;
        private void OnDisable() => PlayerHealth.PlayerDied -= OnPlayerDied;

        private void OnPlayerDied()
        {
            if (_handling) return;
            _handling = true;
            StartCoroutine(DeathSequence());
        }

        private IEnumerator DeathSequence()
        {
            GameObject player = GameObject.FindWithTag("Player");
            PlayerScore score = player != null ? player.GetComponent<PlayerScore>() : null;
            // une vie en moins ; s'il n'en reste plus, c'est le GAME OVER
            bool livesLeft = score != null && score.LoseLife() && score.Lives > 0;

            foreach (AudioSource s in stopOnDeath) if (s != null) s.Stop();
            AudioClip clip = livesLeft ? lifeLostSound : gameOverMusic;
            if (clip != null) _audio.PlayOneShot(clip);

            if (messageText != null && livesLeft)
            {
                messageText.text = $"YOU DIED\n{score.Lives} {(score.Lives > 1 ? "LIVES" : "LIFE")} LEFT";
                messageText.gameObject.SetActive(true);
            }

            // l'écran rougit (temps réel : marche même si le jeu est figé)
            for (float t = 0f; t < delay; t += Time.unscaledDeltaTime)
            {
                if (fadeImage != null)
                {
                    Color c = fadeColor;
                    c.a = fadeColor.a * Mathf.Clamp01(t / (delay * 0.6f));
                    fadeImage.color = c;
                }
                yield return null;
            }

            if (livesLeft)
            {
                score.CarryToNextLevel();                  // score, vies et temps gardés
                LevelIntroScreen.SkipNext = true;          // pas de page d'entrée à la réapparition
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);   // même niveau : 100 PV, armes de base
            }
            else if (gameEndScreen != null) gameEndScreen.ShowGameOver();
            else Debug.LogWarning("[PlayerDeath] Aucun écran GAME OVER (GameEndScreen) relié.");
        }
    }
}