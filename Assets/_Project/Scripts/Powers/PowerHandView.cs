// ------------------------------------------------------------
// Fichier : PowerHandView.cs
// Autrice : SS — créé le 05/12/2026
// Rôle    : la main gauche qui tient le pouvoir en bas à gauche de
//           l'écran (à partir de l'EP02), à côté de l'arme en main.
//           - [0] repos : la main tient la potion
//           - [1], [2]… : l'animation du lancer, jouée à chaque pouvoir utilisé
//           - dernière image : la main vide, affichée tant qu'il n'y a
//             plus aucune charge
//           Se balance en marchant comme l'arme, disparaît à la mort,
//           et reste cachée s'il n'y a pas de pouvoir (EP01).
// Écoute PowerManager.PowerUsed et ChargesChanged.
// À mettre sur un objet UI Image dans le Canvas du HUD.
// ------------------------------------------------------------
using System.Collections;
using ChaosTower.Player;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosTower.Powers
{
    [RequireComponent(typeof(Image))]
    public class PowerHandView : MonoBehaviour
    {
        [Tooltip("Images de la main : [0] repos avec la potion, puis le lancer ; la dernière = main vide.")]
        [SerializeField] private Sprite[] frames;
        [Tooltip("Durée d'une image du lancer, en secondes.")]
        [Range(0.03f, 0.3f)] [SerializeField] private float frameTime = 0.08f;

        [Header("Balancement (mêmes valeurs que l'arme pour que les deux mains bougent ensemble)")]
        [Range(0f, 40f)] [SerializeField] private float bobAmount = 14f;
        [Range(0.5f, 4f)] [SerializeField] private float bobSpeed = 1.8f;
        [Range(1f, 2f)] [SerializeField] private float sprintMultiplier = 1.4f;

        private Image _image;
        private RectTransform _rect;
        private Vector2 _basePos;
        private PowerManager _powers;
        private PlayerController _controller;
        private PlayerHealth _health;
        private Coroutine _anim;
        private float _bobTime, _bobBlend;

        private void Awake()
        {
            _image = GetComponent<Image>();
            _rect = (RectTransform)transform;
            _basePos = _rect.anchoredPosition;
            _image.preserveAspect = true;
            _image.raycastTarget = false;

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                _powers = player.GetComponentInChildren<PowerManager>();
                _controller = player.GetComponentInChildren<PlayerController>();
                _health = player.GetComponentInChildren<PlayerHealth>();
            }
        }

        private void OnEnable()
        {
            if (_powers == null) return;
            _powers.PowerUsed += OnPowerUsed;
            _powers.ChargesChanged += OnChargesChanged;
        }

        private void OnDisable()
        {
            if (_powers == null) return;
            _powers.PowerUsed -= OnPowerUsed;
            _powers.ChargesChanged -= OnChargesChanged;
        }

        private void Start() => ShowRest();

        private bool HasPower => _powers != null && _powers.ActivePower != null && frames != null && frames.Length > 0;

        private void OnPowerUsed(Power power)
        {
            if (!HasPower) return;
            if (_anim != null) StopCoroutine(_anim);
            _anim = StartCoroutine(Throw());
        }

        // une charge revient : la main reprend une potion (sauf pendant le lancer)
        private void OnChargesChanged(int charges, int max)
        {
            if (_anim == null) ShowRest();
        }

        private IEnumerator Throw()
        {
            for (int i = 1; i < frames.Length; i++)
            {
                Show(i);
                yield return new WaitForSeconds(frameTime);
            }
            _anim = null;
            ShowRest();
        }

        /// <summary>Main avec la potion s'il reste une charge, sinon main vide.</summary>
        private void ShowRest()
        {
            if (!HasPower) { _image.enabled = false; return; }
            Show(_powers.Charges > 0 ? 0 : frames.Length - 1);
        }

        private void Show(int index)
        {
            bool ok = frames != null && index >= 0 && index < frames.Length && frames[index] != null;
            _image.enabled = ok;
            if (ok) _image.sprite = frames[index];
        }

        private void LateUpdate()
        {
            if (_health != null && _health.IsDead) { _image.enabled = false; return; }

            // même balancement que l'arme, en décalé, pour un pas naturel
            bool moving = _controller != null && _controller.IsMoving;
            float speed = _controller != null && _controller.IsSprinting ? sprintMultiplier : 1f;
            _bobBlend = Mathf.MoveTowards(_bobBlend, moving ? 1f : 0f, Time.deltaTime * 4f);
            if (moving) _bobTime += Time.deltaTime * bobSpeed * speed;
            float amp = bobAmount * _bobBlend * speed;
            float x = Mathf.Sin(_bobTime * Mathf.PI * 2f + Mathf.PI) * amp;
            float y = -Mathf.Abs(Mathf.Cos(_bobTime * Mathf.PI * 2f + Mathf.PI)) * amp * 0.6f;
            _rect.anchoredPosition = _basePos + new Vector2(x, y);
        }
    }
}
