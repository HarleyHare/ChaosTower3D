// ------------------------------------------------------------
// Fichier : SecretWall.cs
// Autrice : SS — créé le 11/11/2026, modifié le 03/12/2026
// Rôle    : mur secret façon Wolfenstein. Il ressemble aux murs de la
//           salle ; quand le joueur appuie sur Interact devant lui, il
//           recule lentement de 3 cases et ouvre le passage. Les murs
//           secrets rencontrés en chemin sont poussés avec lui (passage
//           « jaune, sol, jaune » caché des deux côtés). Une seule fois.
// 03/12 : les murs du « train » avancent ensemble dans une seule
//         animation, et la place libre est vérifiée en ignorant les
//         murs du train (avant, le 2e mur pouvait bloquer le 1er).
// 07/12 : Used, lu par l'écran de fin (% de secrets découverts).
// Posé automatiquement par le LevelBuilder sur les cases jaunes.
// ------------------------------------------------------------
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ChaosTower.Level
{
    [RequireComponent(typeof(Collider))]
    public class SecretWall : MonoBehaviour, IInteractable
    {
        [Tooltip("Nombre de cases parcourues.")]
        [Range(1, 4)] public int cells = 3;
        [Tooltip("Temps pour avancer d'une case, en secondes.")]
        [Range(0.3f, 3f)] public float secondsPerCell = 1f;
        [Tooltip("Son quand le mur se met à glisser (facultatif).")]
        public AudioClip pushSound;
        [Tooltip("Écrit dans la Console ce qui arrête le mur (pour régler la carte).")]
        public bool debugLog = true;

        private static readonly List<SecretWall> All = new List<SecretWall>();
        private bool _used;
        private Collider _collider;

        // aucun texte : le joueur ne doit pas savoir que c'est un passage secret
        public string Prompt => "";

        /// <summary>Le mur a été poussé (ou entraîné par un autre) : secret découvert.</summary>
        public bool Used => _used;

        private void Awake() => _collider = GetComponent<Collider>();
        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public void Interact(GameObject player)
        {
            if (_used) return;

            // le mur recule dans la direction où le pousse le joueur, alignée sur la grille
            Vector3 away = transform.position - player.transform.position;
            away.y = 0f;
            Vector3 dir = Mathf.Abs(away.x) >= Mathf.Abs(away.z)
                ? new Vector3(Mathf.Sign(away.x), 0f, 0f)
                : new Vector3(0f, 0f, Mathf.Sign(away.z));

            _used = true;
            if (pushSound != null) AudioSource.PlayClipAtPoint(pushSound, transform.position);
            StartCoroutine(Push(dir));
        }

        private IEnumerator Push(Vector3 dir)
        {
            float cell = _collider.bounds.size.x;            // une case = largeur du mur
            var train = new List<SecretWall> { this };       // du dernier (celui poussé) au premier (devant)

            for (int step = 0; step < cells; step++)
            {
                // un mur secret juste devant le premier du train ? il rejoint le train
                SecretWall front = train[train.Count - 1];
                SecretWall next;
                while ((next = WallAt(front.transform.position + dir * cell, cell)) != null && !train.Contains(next))
                {
                    next._used = true;
                    train.Add(next);
                    front = next;
                }

                // la case devant le premier doit être libre (on ignore les murs du train)
                Physics.SyncTransforms();
                Collider blocker = Blocker(front.transform.position + dir * cell, train);
                if (blocker != null)
                {
                    if (debugLog) Debug.Log($"[SecretWall] {name} s'arrête après {step} case(s) : bloqué par {blocker.name}");
                    yield break;
                }

                // tout le train avance d'une case en même temps
                var from = new Vector3[train.Count];
                for (int i = 0; i < train.Count; i++) from[i] = train[i].transform.position;
                float t = 0f;
                while (t < 1f)
                {
                    t = Mathf.Min(1f, t + Time.deltaTime / secondsPerCell);
                    for (int i = 0; i < train.Count; i++)
                        train[i].transform.position = Vector3.Lerp(from[i], from[i] + dir * cell, t);
                    yield return null;
                }
            }
        }

        /// <summary>Le mur secret dont le centre est sur cette case, s'il y en a un.</summary>
        private static SecretWall WallAt(Vector3 center, float cell)
        {
            foreach (var w in All)
            {
                Vector3 d = w.transform.position - center; d.y = 0f;
                if (d.sqrMagnitude < cell * cell * 0.1f) return w;
            }
            return null;
        }

        private Collider Blocker(Vector3 center, List<SecretWall> train)
        {
            // un peu plus petit que la case pour ne toucher ni le sol, ni le plafond, ni les murs voisins
            Vector3 half = _collider.bounds.extents * 0.9f;
            foreach (var hit in Physics.OverlapBox(center, half, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
            {
                var wall = hit.GetComponentInParent<SecretWall>();
                if (wall != null && train.Contains(wall)) continue;
                return hit;
            }
            return null;
        }
    }
}
