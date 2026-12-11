// ------------------------------------------------------------
// Fichier : FreezePower.cs
// Autrice : SD — créé le 11/12/2026
// Rôle : pouvoir de l'étage 3. Fige pendant quelques secondes
//        l'ennemi le plus proche devant le joueur (≤ 10 m, cône
//        de 60°, visible). Il ne bouge plus et n'attaque plus,
//        mais peut toujours être blessé (voir IFreezable).
//        Remplace l'ancienne téléportation.
// Modifs :
// ------------------------------------------------------------
using UnityEngine;

namespace ChaosTower.Powers
{
    public class FreezePower : Power
    {
        [Header("Debug")]
        [SerializeField] private bool drawDebug = true;

        public override bool Activate()
        {
            if (data == null || aimOrigin == null) return false;

            IFreezable target = FindTarget(out Component targetComponent);
            if (target == null) return false; // personne à figer : la charge est gardée

            target.Freeze(data.FreezeDuration);
            PlaySound(data.CastSound);
            Debug.Log($"[Gel] {targetComponent.name} figé pendant {data.FreezeDuration:0.#} s", targetComponent);
            return true;
        }

        /// <summary>L'objet figeable le plus proche, à portée, dans le cône devant le joueur et visible.</summary>
        private IFreezable FindTarget(out Component targetComponent)
        {
            Vector3 eye = aimOrigin.position;
            Vector3 forward = Flat(aimOrigin.forward).normalized;
            Transform playerRoot = transform.root;
            IFreezable best = null;
            targetComponent = null;
            float bestDistance = float.MaxValue;

            foreach (Collider c in Physics.OverlapSphere(eye, data.Range, data.HitMask, QueryTriggerInteraction.Ignore))
            {
                if (!c.enabled || c.transform.root == playerRoot) continue; // pas le joueur lui-même
                IFreezable freezable = c.GetComponentInParent<IFreezable>();
                if (freezable == null) continue;

                Vector3 toTarget = c.bounds.center - eye;
                float distance = Flat(toTarget).magnitude;
                if (distance > data.Range || distance >= bestDistance) continue;
                if (Vector3.Angle(forward, Flat(toTarget)) > data.ConeAngle * 0.5f) continue;

                // Ligne de vue : le premier objet touché doit être la cible, pas un mur
                if (Physics.Raycast(eye, toTarget.normalized, out RaycastHit hit, toTarget.magnitude + 0.5f, data.HitMask, QueryTriggerInteraction.Ignore)
                    && hit.collider.GetComponentInParent<IFreezable>() != freezable) continue;

                best = freezable;
                targetComponent = (Component)freezable;
                bestDistance = distance;
            }

            if (drawDebug && targetComponent != null) Debug.DrawLine(eye, targetComponent.transform.position, Color.cyan, 1f);
            return best;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
