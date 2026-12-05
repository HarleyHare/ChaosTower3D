// ------------------------------------------------------------
// Fichier : SpriteFlipbook.cs
// Autrice : SS — créé le 05/12/2026
// Rôle    : joue une suite d'images sur un SpriteRenderer (fiole qui
//           tourne en vol, explosion…). Peut boucler, ou détruire
//           l'objet à la fin de l'animation.
// ------------------------------------------------------------
using UnityEngine;

namespace ChaosTower.Powers
{
    public class SpriteFlipbook : MonoBehaviour
    {
        [Tooltip("Les images, dans l'ordre.")]
        [SerializeField] private Sprite[] frames;
        [Tooltip("Images par seconde.")]
        [Range(1f, 60f)] [SerializeField] private float fps = 14f;
        [Tooltip("Cochée : recommence au début (fiole en vol). Décochée : s'arrête sur la dernière image.")]
        [SerializeField] private bool loop = true;
        [Tooltip("Détruit l'objet (la racine du prefab) quand l'animation est finie. Pour l'explosion.")]
        [SerializeField] private bool destroyWhenDone;
        [Tooltip("Vide = le SpriteRenderer de cet objet.")]
        [SerializeField] private SpriteRenderer target;

        private float _time;

        private void Awake()
        {
            if (target == null) target = GetComponent<SpriteRenderer>();
            if (target != null && frames != null && frames.Length > 0) target.sprite = frames[0];
        }

        private void Update()
        {
            if (target == null || frames == null || frames.Length == 0) return;
            _time += Time.deltaTime;
            int i = Mathf.FloorToInt(_time * fps);
            if (i >= frames.Length)
            {
                if (destroyWhenDone) { Destroy(transform.root.gameObject); return; }
                i = loop ? i % frames.Length : frames.Length - 1;
            }
            target.sprite = frames[i];
        }
    }
}
