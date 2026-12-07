// ------------------------------------------------------------
// Fichier : TeleportPower.cs
// Autrice : SD — créé le 07/12/2026
// Rôle : pouvoir de l'étage 3. Téléporte le joueur derrière
//        l'ennemi visé (≤ 10 m, cône de 60°), sinon tout droit
//        jusqu'à 10 m en s'arrêtant 0,5 m avant un mur.
//        Voir la figure 4 du TDD.
// Modifs :
// ------------------------------------------------------------
using System.Collections;
using ChaosTower.Player;
using UnityEngine;
using UnityEngine.AI;

namespace ChaosTower.Powers
{
    public class TeleportPower : Power
    {
        [Header("Retour visuel")]
        [Tooltip("Le champ de vision s'élargit un instant à l'arrivée (effet de vitesse)")]
        [Range(0f, 40f)] [SerializeField] private float fovKick = 15f;
        [Range(0.05f, 1f)] [SerializeField] private float fovKickDuration = 0.25f;

        [Header("Debug")]
        [SerializeField] private bool drawDebug = true;

        private CharacterController _body;
        private Transform _bodyTransform;
        private Camera _camera;
        private bool _hasNavMesh;

        protected override void Awake()
        {
            base.Awake();

            // Le corps à déplacer est celui qui porte le PlayerController (Player ou PlayerCamera selon la scène)
            var controller = GetComponentInParent<PlayerController>();
            _bodyTransform = controller != null ? controller.transform : transform;
            _body = _bodyTransform.GetComponent<CharacterController>();
            _camera = aimOrigin != null ? aimOrigin.GetComponent<Camera>() : null;

            // NavMesh.SamplePosition n'est utile que si un NavMesh a été calculé dans la scène
            _hasNavMesh = NavMesh.CalculateTriangulation().vertices.Length > 0;
        }

        public override bool Activate()
        {
            if (data == null || aimOrigin == null || _body == null) return false;

            // Le CharacterController est coupé pendant tout le calcul : les tests ne le touchent pas,
            // et on peut ensuite déplacer le joueur à la main
            _body.enabled = false;
            bool done = TryFindDestination(out Vector3 feet, out Transform target) && Move(feet, target);
            _body.enabled = true;

            if (done)
            {
                PlaySound(data.CastSound);
                if (_camera != null && fovKick > 0f) StartCoroutine(FovKick());
            }
            return done; // false : pas de destination valide, la charge est gardée
        }

        // ------------------------------------------------------------------ Destination

        private bool TryFindDestination(out Vector3 feet, out Transform target)
        {
            target = FindTarget();
            if (target != null)
            {
                // Derrière l'ennemi : sa position − son forward × 1,5 m (TDD)
                Vector3 behind = target.position - FlatForward(target) * data.BehindDistance;
                feet = GroundAt(behind);
                if (IsFree(feet) && !WallBetween(target.position, feet)) return true;

                // Derrière lui, c'est un mur : on se place dans son dos par rapport au joueur
                Vector3 beyond = target.position + Flat(target.position - FeetPosition()).normalized * data.BehindDistance;
                feet = GroundAt(beyond);
                if (IsFree(feet) && !WallBetween(target.position, feet)) return true;
            }

            // Aucun ennemi : tout droit, arrêt 0,5 m avant le mur (TDD)
            target = null;
            Vector3 dir = FlatForward(aimOrigin);
            Vector3 center = BodyCenter();
            float distance = data.Range;
            if (Physics.SphereCast(center, _body.radius * 0.9f, dir, out RaycastHit hit, data.Range, data.HitMask, QueryTriggerInteraction.Ignore))
                distance = Mathf.Max(0f, hit.distance - data.WallMargin);

            if (drawDebug) Debug.DrawLine(center, center + dir * distance, Color.cyan, 1f);
            if (distance < 0.5f)
            {
                feet = default;
                return false; // collé à un mur : rien à faire
            }

            feet = GroundAt(FeetPosition() + dir * distance);
            return IsFree(feet);
        }

        /// <summary>L'ennemi le plus proche, à portée, dans le cône devant le joueur et visible.</summary>
        private Transform FindTarget()
        {
            Vector3 eye = aimOrigin.position;
            Vector3 forward = FlatForward(aimOrigin);
            Transform best = null;
            float bestDistance = float.MaxValue;

            foreach (Collider c in Physics.OverlapSphere(eye, data.Range, data.HitMask, QueryTriggerInteraction.Ignore))
            {
                if (!c.enabled || c.transform.root == _bodyTransform.root) continue; // pas le joueur lui-même
                IDamageable damageable = c.GetComponentInParent<IDamageable>();
                if (damageable == null) continue;                                  // seulement ce qui peut être blessé

                Vector3 toTarget = c.bounds.center - eye;
                float distance = Flat(toTarget).magnitude;
                if (distance > data.Range || distance >= bestDistance) continue;
                if (Vector3.Angle(forward, Flat(toTarget)) > data.ConeAngle * 0.5f) continue;

                // Ligne de vue : le premier objet touché doit être la cible
                if (Physics.Raycast(eye, toTarget.normalized, out RaycastHit hit, toTarget.magnitude + 0.5f, data.HitMask, QueryTriggerInteraction.Ignore)
                    && hit.collider.GetComponentInParent<IDamageable>() != damageable) continue;

                best = c.transform;
                bestDistance = distance;
            }

            if (drawDebug && best != null) Debug.DrawLine(eye, best.position, Color.magenta, 1f);
            return best;
        }

        // ------------------------------------------------------------------ Déplacement

        private bool Move(Vector3 feet, Transform target)
        {
            // Validation par le NavMesh si la scène en a un (sinon la vérification physique suffit)
            if (_hasNavMesh)
            {
                if (!NavMesh.SamplePosition(feet, out NavMeshHit navHit, 1f, NavMesh.AllAreas)) return false;
                feet = navHit.position;
            }

            // On déplace le corps de l'écart entre ses pieds actuels et la destination
            _bodyTransform.position += feet - FeetPosition() + Vector3.up * 0.05f;

            // Derrière un ennemi, on se tourne vers lui pour l'attaquer de dos
            if (target != null)
            {
                Vector3 look = Flat(target.position - _bodyTransform.position);
                if (look.sqrMagnitude > 0.01f) _bodyTransform.rotation = Quaternion.LookRotation(look, Vector3.up);
            }

            Debug.Log(target != null ? $"[Téléportation] Derrière {target.name}" : "[Téléportation] Tout droit");
            return true;
        }

        /// <summary>Le corps du joueur tient-il à cet endroit sans toucher un mur ?</summary>
        private bool IsFree(Vector3 feet)
        {
            float r = _body.radius;
            Vector3 bottom = feet + Vector3.up * (r + 0.1f);
            Vector3 top = feet + Vector3.up * Mathf.Max(r + 0.1f, _body.height - r);
            bool free = !Physics.CheckCapsule(bottom, top, r * 0.95f, data.HitMask, QueryTriggerInteraction.Ignore);
            if (drawDebug) Debug.DrawLine(bottom, top, free ? Color.green : Color.red, 1f);
            return free;
        }

        private bool WallBetween(Vector3 from, Vector3 feet)
        {
            Vector3 a = new Vector3(from.x, feet.y + 1f, from.z);
            Vector3 b = feet + Vector3.up;
            return Physics.Linecast(a, b, out RaycastHit hit, data.HitMask, QueryTriggerInteraction.Ignore)
                   && hit.collider.GetComponentInParent<IDamageable>() == null; // l'ennemi lui-même ne compte pas
        }

        /// <summary>Le sol sous un point (le joueur reste sur un seul plan : la hauteur des pieds sinon).</summary>
        private Vector3 GroundAt(Vector3 point)
        {
            Vector3 start = new Vector3(point.x, FeetPosition().y + 1f, point.z);
            if (Physics.Raycast(start, Vector3.down, out RaycastHit hit, 3f, data.HitMask, QueryTriggerInteraction.Ignore))
                return hit.point;
            return new Vector3(point.x, FeetPosition().y, point.z);
        }

        // Calculés depuis le Transform : un CharacterController désactivé n'a plus de bounds
        private Vector3 BodyCenter() => _bodyTransform.TransformPoint(_body.center);
        private Vector3 FeetPosition() => BodyCenter() - Vector3.up * (_body.height * 0.5f);

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
        private static Vector3 FlatForward(Transform t)
        {
            Vector3 f = Flat(t.forward);
            return f.sqrMagnitude > 0.0001f ? f.normalized : Vector3.forward;
        }

        private IEnumerator FovKick()
        {
            float baseFov = _camera.fieldOfView;
            for (float t = 0f; t < fovKickDuration; t += Time.deltaTime)
            {
                _camera.fieldOfView = baseFov + fovKick * (1f - t / fovKickDuration);
                yield return null;
            }
            _camera.fieldOfView = baseFov;
        }
    }
}
