// ------------------------------------------------------------
// Fichier : EnemyAI.cs
// Autrice : EL — créé le 12/12/2026
// Modifs  : 20/12/2026 SD — bruits de pas pendant la patrouille et la poursuite
// Rôle    : IA commune à tous les ennemis (MGDD) :
//           garde ou patrouille → alerte (vue, tir entendu, blessure)
//           → poursuite → attaque → mort.
//           Ouvre les portes normales sur son chemin.
//           Peut être figé par le pouvoir de l'étage 3 (IFreezable).
// À mettre sur la racine du prefab, avec NavMeshAgent et EnemyHealth.
// Le champ Patrol est rempli par le LevelBuilder (cases cyan).
// ------------------------------------------------------------
using ChaosTower.Level;
using ChaosTower.Player;
using ChaosTower.Weapons;
using UnityEngine;
using UnityEngine.AI;

namespace ChaosTower.Enemies
{
    public enum EnemyState { Guard, Patrol, Chase, Attack, Dead }

    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(EnemyHealth))]
    public class EnemyAI : MonoBehaviour, IFreezable
    {
        [Tooltip("Rempli tout seul par le LevelBuilder (cases cyan). Vide = l'ennemi garde son poste.")]
        [SerializeField] private PatrolPath patrol;
        [Tooltip("Distance à laquelle il repère une porte fermée devant lui, en mètres.")]
        [Range(0.5f, 3f)] [SerializeField] private float doorCheckDistance = 1.2f;
        [Tooltip("Écrit dans la Console chaque changement d'état (pour régler).")]
        [SerializeField] private bool debugLog;

        public EnemyState State { get; private set; }
        public bool IsFrozen => Time.time < _frozenUntil;

        private NavMeshAgent _agent;
        private EnemyHealth _health;
        private EnemyData _data;
        private EnemyView _view;
        private Transform _player;
        private PlayerHealth _playerHealth;

        private int _waypoint;
        private int _step = 1;
        private bool _alerted;
        private bool _wantMove;
        private bool _doorBlocked;
        private float _nextThink;
        private float _nextAttack;
        private float _frozenUntil;
        private AudioSource _audio;
        private float _nextStep;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _health = GetComponent<EnemyHealth>();
            _data = _health.Data;
            _view = GetComponentInChildren<EnemyView>();
            _audio = GetComponent<AudioSource>();
        }

        private void OnEnable()
        {
            Weapon.NoiseMade += OnNoise;
            _health.Damaged += Alert;
            _health.Died += OnDied;
        }

        private void OnDisable()
        {
            Weapon.NoiseMade -= OnNoise;
            _health.Damaged -= Alert;
            _health.Died -= OnDied;
        }

        private void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) { _player = p.transform; _playerHealth = p.GetComponent<PlayerHealth>(); }

            _agent.speed = _data.patrolSpeed;
            _agent.stoppingDistance = 0.2f;
            State = EnemyState.Guard;

            if (!_agent.isOnNavMesh)
            {
                Debug.LogWarning($"[EnemyAI] {name} n'est pas sur le NavMesh : as-tu cliqué sur Bake ?", this);
                return;
            }
            FaceOpenSpace();
            if (patrol != null && patrol.waypoints.Count > 1)
            {
                State = EnemyState.Patrol;
                _waypoint = 1;                                   // le point 0 est sa case de départ
                _agent.SetDestination(patrol.waypoints[1].position);
            }
        }

        private void Update()
        {
            if (State == EnemyState.Dead || _player == null || !_agent.isOnNavMesh) return;

            if (_frozenUntil > 0f && !IsFrozen)                  // fin du gel
            {
                _frozenUntil = 0f;
                if (_view != null) _view.SetFrozen(false);
            }

            bool playerDead = _playerHealth != null && _playerHealth.IsDead;
            if (!IsFrozen && !playerDead)
            {
                if (Time.time >= _nextThink) { _nextThink = Time.time + 0.2f; Think(); }  // 5 fois par seconde suffit
                if (State == EnemyState.Attack) FacePlayer();
                CheckDoorAhead();
            }

            _agent.isStopped = IsFrozen || playerDead || !_wantMove || _doorBlocked;
            if (_view != null) _view.SetMoving(!_agent.isStopped && _agent.velocity.sqrMagnitude > 0.05f);
            UpdateFootsteps();
        }

        // Bruits de pas (MGDD « Pas et patrouille ») : en 3D, plus rapprochés quand il court.
        // Rien quand il est arrêté, figé ou mort.
        private void UpdateFootsteps()
        {
            AudioClip clip = Audio.DefaultSounds.EnemyFootstep;
            if (clip == null || _audio == null) return;

            float speed = _agent.velocity.magnitude;
            if (_agent.isStopped || speed < 0.5f) { _nextStep = 0f; return; }
            if (Time.time < _nextStep) return;

            _nextStep = Time.time + Mathf.Clamp(1.8f / speed, 0.25f, 0.6f);
            _audio.PlayOneShot(clip, Audio.DefaultSounds.EnemyFootstepVolume);
        }

        private void Think()
        {
            bool sees = CanSeePlayer();
            if (sees) Alert();
            float dist = Vector3.Distance(transform.position, _player.position);

            switch (State)
            {
                case EnemyState.Guard:
                    _wantMove = false;
                    break;

                case EnemyState.Patrol:
                    _wantMove = true;
                    if (!_agent.pathPending && _agent.remainingDistance <= 0.3f)
                    {
                        // va-et-vient : au bout du trajet, il repart dans l'autre sens
                        int count = patrol.waypoints.Count;
                        if (_waypoint + _step < 0 || _waypoint + _step >= count) _step = -_step;
                        _waypoint += _step;
                        _agent.SetDestination(patrol.waypoints[_waypoint].position);
                    }
                    break;

                case EnemyState.Chase:
                    _wantMove = true;
                    _agent.SetDestination(_player.position);
                    if (sees && dist <= _data.attackRange) SetState(EnemyState.Attack);
                    break;

                case EnemyState.Attack:
                    _wantMove = false;
                    if (!sees || dist > _data.attackRange * 1.2f) { SetState(EnemyState.Chase); break; }
                    if (Time.time >= _nextAttack)
                    {
                        _nextAttack = Time.time + _data.attackCooldown;
                        Attack(dist);
                    }
                    break;
            }
        }

        private bool CanSeePlayer()
        {
            Vector3 eye = transform.position + Vector3.up * 1.5f;
            Vector3 target = _player.position + Vector3.up * 1.5f;
            Vector3 toPlayer = target - eye;
            if (toPlayer.magnitude > _data.sightRange) return false;

            Vector3 flat = new Vector3(toPlayer.x, 0f, toPlayer.z);
            if (!_alerted && Vector3.Angle(transform.forward, flat) > _data.fieldOfView * 0.5f) return false;

            // un mur, une porte ou un décor bloquant entre les deux = il ne voit pas
            if (Physics.Linecast(eye, target, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
                return hit.transform == _player || hit.transform.IsChildOf(_player);
            return true;
        }

        private void Alert()
        {
            if (_alerted || State == EnemyState.Dead) return;
            _alerted = true;
            _agent.speed = _data.chaseSpeed;
            _nextAttack = Time.time + 0.5f;                      // petit temps de réaction avant le 1er tir
            _health.Play(_data.alertSound);
            SetState(EnemyState.Chase);
        }

        private void OnNoise(Vector3 position, float radius)
        {
            if (State == EnemyState.Dead) return;
            if ((position - transform.position).sqrMagnitude <= radius * radius) Alert();
        }

        private void Attack(float dist)
        {
            if (_view != null) _view.PlayAttack();
            _health.Play(_data.attackSound);

            // précision qui baisse avec la distance (MGDD)
            float chance = Mathf.Lerp(_data.accuracyNear, _data.accuracyFar, dist / _data.attackRange);
            if (_playerHealth != null && Random.value <= chance)
                _playerHealth.TakeDamage(_data.damage * Difficulty.DamageMultiplier, transform.position);

            if (_data.shotNoiseRadius > 0f) Weapon.MakeNoise(transform.position, _data.shotNoiseRadius);
        }

        /// <summary>Se tourne vers la direction la plus dégagée (8 directions testées), pour regarder la salle.</summary>
        private void FaceOpenSpace()
        {
            Vector3 eye = transform.position + Vector3.up * 1.5f;
            float best = -1f;
            Vector3 bestDir = transform.forward;
            for (int i = 0; i < 8; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
                float d = Physics.Raycast(eye, dir, out RaycastHit hit, 50f, ~0, QueryTriggerInteraction.Ignore) ? hit.distance : 50f;
                if (d > best) { best = d; bestDir = dir; }
            }
            transform.rotation = Quaternion.LookRotation(bestDir);
        }
        
        private void FacePlayer()
        {
            Vector3 d = _player.position - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 10f * Time.deltaTime);
        }

        /// <summary>Le NavMesh passe sous les portes : l'ennemi s'arrête devant une porte fermée et l'ouvre.</summary>
        private void CheckDoorAhead()
        {
            _doorBlocked = false;
            if (!_wantMove) return;
            Vector3 dir = _agent.steeringTarget - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return;
            if (!Physics.Raycast(transform.position + Vector3.up, dir.normalized, out RaycastHit hit, doorCheckDistance, ~0, QueryTriggerInteraction.Ignore)) return;

            Door door = hit.collider.GetComponentInParent<Door>();
            if (door == null || door.IsOpen) return;
            _doorBlocked = true;                                 // il attend qu'elle s'ouvre
            if (!door.locked) door.Interact(gameObject);         // une porte verrouillée reste fermée pour lui
        }

        public void Freeze(float duration)
        {
            if (State == EnemyState.Dead) return;
            _frozenUntil = Mathf.Max(_frozenUntil, Time.time + duration);
            if (_view != null) _view.SetFrozen(true);
        }

        private void OnDied()
        {
            SetState(EnemyState.Dead);
            if (_agent.isOnNavMesh) _agent.isStopped = true;
            _agent.enabled = false;
            if (_view != null) _view.SetFrozen(false);
        }

        private void SetState(EnemyState next)
        {
            if (debugLog && next != State) Debug.Log($"[EnemyAI] {name} : {State} → {next}", this);
            State = next;
        }
    }
}