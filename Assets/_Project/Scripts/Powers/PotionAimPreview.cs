// ------------------------------------------------------------
// Fichier : PotionAimPreview.cs
// Autrice : SS — créé le 05/12/2026
// Rôle    : aperçu du lancer de la potion. On ne choisit pas où elle
//           tombe (toujours la même courbe devant soi), mais on voit :
//           - la trajectoire en pointillés (facultatif)
//           - un cercle au sol, de la taille de l'explosion, là où
//             elle va tomber (ou contre le mur qu'elle va toucher).
//           Même calcul que le vrai lancer (PotionPower.GetLaunch).
//           Caché quand il n'y a plus de charge.
// À mettre sur le Player, à côté de PotionPower.
// ------------------------------------------------------------
using System.Collections.Generic;
using ChaosTower.Player;
using UnityEngine;

namespace ChaosTower.Powers
{
    public class PotionAimPreview : MonoBehaviour
    {
        [Tooltip("Le pouvoir dont on montre le lancer (trouvé tout seul si vide).")]
        [SerializeField] private PotionPower potion;
        [Tooltip("Trouvé tout seul si vide : sert à cacher l'aperçu quand il n'y a plus de charge.")]
        [SerializeField] private PowerManager powerManager;

        [Header("Affichage")]
        [Tooltip("Cache l'aperçu pendant que la fiole vole, pour bien la voir.")]
        [SerializeField] private bool hideWhileFlying = true;
        [Tooltip("Montrer la courbe en plus du cercle d'arrivée.")]
        [SerializeField] private bool showArc = true;
        [SerializeField] private Color arcColor = new Color(0.75f, 0.45f, 1f, 0.6f);
        [SerializeField] private Color circleColor = new Color(0.75f, 0.45f, 1f, 0.8f);
        [Range(0.01f, 0.1f)] [SerializeField] private float lineWidth = 0.04f;
        [Tooltip("Rayon du cercle au sol, en mètres. 0 = la vraie zone de l'explosion (Radius du PowerData).")]
        [Range(0f, 6f)] [SerializeField] private float circleRadius = 0.8f;
        [Tooltip("Rayon de la fiole, pour savoir quand elle touche (le même que son collider).")]
        [Range(0.02f, 0.5f)] [SerializeField] private float flaskRadius = 0.1f;

        private const float Step = 0.03f;      // pas de la simulation, en secondes
        private const float MaxTime = 5f;      // la fiole explose seule après 5 s
        private const int CirclePoints = 40;

        private LineRenderer _arc, _circle;
        private readonly List<Vector3> _points = new List<Vector3>();
        private Transform _playerRoot;

        private void Awake()
        {
            if (potion == null) potion = GetComponentInChildren<PotionPower>();
            if (powerManager == null) powerManager = GetComponentInParent<PowerManager>();
            if (powerManager == null) powerManager = GetComponentInChildren<PowerManager>();
            _playerRoot = transform.root;
            var mat = new Material(Shader.Find("Sprites/Default"));   // couleur unie, sans lumière
            _arc = MakeLine("Apercu_Courbe", mat, arcColor);
            _circle = MakeLine("Apercu_Cercle", mat, circleColor);
            _circle.loop = true;
            _circle.positionCount = CirclePoints;
        }

        private LineRenderer MakeLine(string name, Material mat, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(null);                               // en coordonnées du monde
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = mat;
            line.startColor = line.endColor = color;
            line.widthMultiplier = lineWidth;
            line.useWorldSpace = true;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.numCornerVertices = 2;
            return line;
        }

        private void OnDestroy()
        {
            if (_arc != null) Destroy(_arc.gameObject);
            if (_circle != null) Destroy(_circle.gameObject);
        }

        private void LateUpdate()
        {
            bool visible = potion != null && potion.isActiveAndEnabled
                           && (powerManager == null || powerManager.Charges > 0)
                           && Time.timeScale > 0f
                           && !(hideWhileFlying && PotionProjectile.InFlight > 0);
            PlayerHealth health = _playerRoot.GetComponentInChildren<PlayerHealth>();
            if (health != null && health.IsDead) visible = false;

            if (!visible || !potion.GetLaunch(out Vector3 pos, out Vector3 vel)) { Show(false); return; }

            // on suit la fiole pas à pas, comme le moteur physique le fera
            _points.Clear();
            _points.Add(pos);
            bool hitSomething = false;
            RaycastHit hit = default;
            for (float t = 0f; t < MaxTime; t += Step)
            {
                Vector3 next = pos + vel * Step + 0.5f * Physics.gravity * Step * Step;
                vel += Physics.gravity * Step;
                Vector3 seg = next - pos;
                if (SphereCastIgnoringPlayer(pos, seg, out hit))
                {
                    _points.Add(hit.point);
                    hitSomething = true;
                    break;
                }
                _points.Add(next);
                pos = next;
            }

            Show(true);
            _arc.enabled = showArc;
            if (showArc) { _arc.positionCount = _points.Count; _arc.SetPositions(_points.ToArray()); }

            // cercle de l'explosion, posé à plat sur ce qui est touché (sol ou mur)
            Vector3 center = hitSomething ? hit.point : _points[_points.Count - 1];
            Vector3 normal = hitSomething ? hit.normal : Vector3.up;
            float radius = circleRadius > 0f ? circleRadius : (potion.Data != null ? potion.Data.Radius : 4f);
            Vector3 a = Vector3.Cross(normal, Mathf.Abs(normal.y) > 0.9f ? Vector3.forward : Vector3.up).normalized;
            Vector3 b = Vector3.Cross(normal, a);
            for (int i = 0; i < CirclePoints; i++)
            {
                float ang = i * Mathf.PI * 2f / CirclePoints;
                _circle.SetPosition(i, center + normal * 0.03f + (a * Mathf.Cos(ang) + b * Mathf.Sin(ang)) * radius);
            }
        }

        private bool SphereCastIgnoringPlayer(Vector3 from, Vector3 seg, out RaycastHit best)
        {
            best = default;
            float bestDist = float.MaxValue;
            LayerMask mask = potion.Data != null ? potion.Data.HitMask : (LayerMask)~0;
            foreach (var h in Physics.SphereCastAll(from, flaskRadius, seg.normalized, seg.magnitude, mask, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.transform.root == _playerRoot) continue;   // la fiole ne touche pas celui qui la lance
                if (h.distance < bestDist && h.distance > 0f) { bestDist = h.distance; best = h; }
            }
            return bestDist < float.MaxValue;
        }

        private void Show(bool on)
        {
            if (_arc != null) _arc.enabled = on && showArc;
            if (_circle != null) _circle.enabled = on;
        }
    }
}
