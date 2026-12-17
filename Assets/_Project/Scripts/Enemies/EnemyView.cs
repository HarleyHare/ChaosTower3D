// ------------------------------------------------------------
// Fichier : EnemyView.cs
// Autrice : EL — créé le 12/12/2026
// Modifs  : 13/12/2026 EL — 8 directions selon l'angle de vue
// Rôle    : choisit l'image de l'ennemi selon ce qu'il fait
//           (debout, marche, tir, touché, mort) et selon l'angle
//           sous lequel on le voit (8 colonnes de la planche), et le
//           teinte en bleu quand il est figé. Images : EnemyData.frames.
// À mettre sur l'enfant « Sprite » du prefab (avec SpriteRenderer
// et Billboard).
// ------------------------------------------------------------
using UnityEngine;

namespace ChaosTower.Enemies
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class EnemyView : MonoBehaviour
    {
        // disposition des planches : 8 colonnes = 8 directions
        private const int Directions = 8;
        private const int WalkRows = 4;                       // lignes 2 à 5
        private const int DeathStart = 40, DeathCount = 5;    // ligne 6
        private const int AttackStart = 45, AttackCount = 3;  // ligne 7
        private const int HurtFrame = 40;                     // 1re image de mort

        [Tooltip("Couleur quand il est figé par le pouvoir de l'étage 3.")]
        [SerializeField] private Color frozenColor = new Color(0.4f, 0.75f, 1f);
        [Tooltip("Durée de l'image « touché », en secondes.")]
        [Range(0.05f, 0.5f)] [SerializeField] private float hurtTime = 0.2f;

        private enum Anim { Idle, Walk, Attack, Hurt, Death }

        private SpriteRenderer _renderer;
        private EnemyData _data;
        private Transform _body;
        private Anim _anim = Anim.Idle;
        private float _time;
        private bool _moving;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _data = GetComponentInParent<EnemyHealth>().Data;
            _body = transform.parent != null ? transform.parent : transform;   // la racine, qui tourne avec l'ennemi
            Show(Frame(0));
        }

        public void SetMoving(bool moving) => _moving = moving;
        public void PlayAttack() { if (_anim != Anim.Death) Begin(Anim.Attack); }
        public void PlayHurt() { if (_anim != Anim.Death) Begin(Anim.Hurt); }
        public void PlayDeath() => Begin(Anim.Death);
        public void SetFrozen(bool frozen) => _renderer.color = frozen ? frozenColor : Color.white;

        private void Begin(Anim anim)
        {
            _anim = anim;
            _time = 0f;
        }

        private void Update()
        {
            _time += Time.deltaTime;
            int i = Mathf.FloorToInt(_time * _data.animFps);

            switch (_anim)
            {
                case Anim.Death:                                  // s'arrête sur la dernière image (le corps au sol)
                    Show(Frame(DeathStart + Mathf.Min(i, DeathCount - 1)));
                    return;
                case Anim.Attack:
                    if (i < AttackCount) { Show(Frame(AttackStart + i)); return; }
                    break;                                        // fini : retour à debout / marche
                case Anim.Hurt:
                    if (_time < hurtTime) { Show(Frame(HurtFrame)); return; }
                    break;
            }

            _anim = _moving ? Anim.Walk : Anim.Idle;
            int dir = Direction();
            if (_moving) Show(Frame((1 + i % WalkRows) * Directions + dir));
            else Show(Frame(dir));
        }

        /// <summary>Colonne de la planche selon l'endroit d'où la caméra regarde l'ennemi (0 = de face).</summary>
        private int Direction()
        {
            Camera cam = Camera.main;
            if (cam == null) return 0;
            Vector3 toCam = cam.transform.position - _body.position;
            toCam.y = 0f;
            if (toCam.sqrMagnitude < 0.0001f) return 0;
            float angle = Vector3.SignedAngle(_body.forward, toCam, Vector3.up);
            return ((Mathf.RoundToInt(-angle / 45f) % Directions) + Directions) % Directions;
        }

        private Sprite Frame(int index)
        {
            Sprite[] f = _data.frames;
            return f != null && index >= 0 && index < f.Length ? f[index] : null;
        }

        private void Show(Sprite sprite)
        {
            if (sprite != null) _renderer.sprite = sprite;
        }
    }
}