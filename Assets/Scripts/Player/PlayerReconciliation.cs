using System.Collections.Generic;
using FinalProject.Combat;
using FinalProject.Core;
using FinalProject.Flag;
using FinalProject.Game;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FinalProject.Player
{
    public sealed class PlayerReconciliation : NetworkBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerNetwork playerNetwork;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private PlayerCamera playerCamera;
        [SerializeField] private AnticipatedNetworkTransform anticipatedTransform;
        [SerializeField] private PlayerStun playerStun;

        [Header("Reconciliation")]
        [SerializeField] private int maxBufferedInputs = GameConstants.MaxBufferedInputs;
        [SerializeField] private int maxCatchUpPerTick = GameConstants.MaxCatchUpPerTick;

        private readonly InputBuffer _buffer = new InputBuffer();
        private readonly List<InputSample> _pending = new List<InputSample>();
        private readonly InputSample[] _sendPayload = new InputSample[3];
        private int _lastReceivedTick = -1;
        private int _lastSentTick = -1;
        private int _corrections;
        private int _snaps;
        private bool _smoothing;
        private float _smoothEndTime;

        public int Corrections => _corrections;
        public int Snaps => _snaps;

        public bool IsSmoothing => _smoothing;

        private void Update()
        {
            if (!_smoothing || Time.time < _smoothEndTime)
            {
                return;
            }

            FinishSmoothCorrection();
        }

        private void Awake()
        {
            if (playerNetwork == null)
            {
                playerNetwork = GetComponent<PlayerNetwork>();
            }

            if (motor == null)
            {
                motor = GetComponent<PlayerMotor>();
            }

            if (inputReader == null)
            {
                inputReader = GetComponent<PlayerInputReader>();
            }

            if (anticipatedTransform == null)
            {
                anticipatedTransform = GetComponent<AnticipatedNetworkTransform>();
            }

            if (playerStun == null)
            {
                playerStun = GetComponent<PlayerStun>();
            }
        }

        public override void OnNetworkSpawn()
        {
            var networkManager = NetworkManager.Singleton;
            if (networkManager == null || networkManager.NetworkTickSystem == null)
            {
                return;
            }

            if (IsServer)
            {
                networkManager.NetworkTickSystem.Tick += HandleServerTick;
                if (IsOwner && inputReader != null)
                {
                    inputReader.SetInputEnabled(true);
                }
            }
            else if (IsOwner)
            {
                networkManager.NetworkTickSystem.Tick += HandleOwnerTick;
                if (inputReader != null)
                {
                    inputReader.SetInputEnabled(true);
                }
            }

            if (playerStun != null)
            {
                playerStun.IsStunned.OnValueChanged += HandleStunChanged;
            }
        }

        private void HandleStunChanged(bool previous, bool current)
        {
            if (!current)
            {
                return;
            }

            _buffer.Clear();
            _pending.Clear();
            if (motor != null)
            {
                motor.ResetVerticalVelocity();
            }
        }

        public override void OnNetworkDespawn()
        {
            var networkManager = NetworkManager.Singleton;
            if (networkManager != null && networkManager.NetworkTickSystem != null)
            {
                networkManager.NetworkTickSystem.Tick -= HandleServerTick;
                networkManager.NetworkTickSystem.Tick -= HandleOwnerTick;
            }

            if (inputReader != null)
            {
                inputReader.SetInputEnabled(false);
            }

            if (playerStun != null)
            {
                playerStun.IsStunned.OnValueChanged -= HandleStunChanged;
            }

            if (_smoothing)
            {
                _smoothing = false;
                var character = motor != null ? motor.Controller : null;
                if (character != null && !character.enabled)
                {
                    character.enabled = true;
                }
            }

            _buffer.Clear();
        }

        private void HandleOwnerTick()
        {
            if (!IsOwner || IsServer)
            {
                return;
            }

            if (_smoothing)
            {
                if (inputReader != null)
                {
                    inputReader.ConsumeJump();
                }

                return;
            }

            if (!IsMovementAllowed())
            {
                if (inputReader != null)
                {
                    inputReader.ConsumeJump();
                }

                return;
            }

            var networkManager = NetworkManager.Singleton;
            var tick = networkManager.LocalTime.Tick;
            if (tick <= _lastSentTick)
            {
                return;
            }

            var worldMove = SampleWorldMove();
            var jump = inputReader != null && inputReader.ConsumeJump();
            var speed = CurrentSpeed();

            motor.Step(worldMove, jump, GameConstants.NetworkTickDelta, speed);

            var state = new AnticipatedNetworkTransform.TransformState
            {
                Position = transform.position,
                Rotation = transform.rotation,
                Scale = transform.localScale
            };
            anticipatedTransform.AnticipateState(state);

            _buffer.Add(new InputSample
            {
                Tick = tick,
                Move = new Vector2(worldMove.x, worldMove.z),
                Jump = jump,
                Speed = speed
            });

            if (_buffer.Count > maxBufferedInputs)
            {
                _buffer.DiscardOldest(maxBufferedInputs);
            }

            _lastSentTick = tick;
            _buffer.FillRecent(_sendPayload);
            SubmitInputRpc(_sendPayload);
        }

        private void HandleServerTick()
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            if (!IsMovementAllowed())
            {
                _buffer.Clear();
                return;
            }

            if (IsOwner)
            {
                var worldMove = SampleWorldMove();
                var jump = inputReader != null && inputReader.ConsumeJump();
                motor.Step(worldMove, jump, GameConstants.NetworkTickDelta, CurrentSpeed());
                playerNetwork.LastProcessedTick.Value = NetworkManager.Singleton.LocalTime.Tick;
                return;
            }

            var lastProcessed = playerNetwork.LastProcessedTick.Value;

            if (_buffer.Count > maxBufferedInputs)
            {
                var discardedTick = _buffer.DiscardOldest(maxBufferedInputs);
                if (discardedTick > lastProcessed)
                {
                    lastProcessed = discardedTick;
                }
            }

            var applied = 0;
            while (applied < maxCatchUpPerTick && _buffer.TryDequeue(out var sample))
            {
                if (sample.Tick <= lastProcessed)
                {
                    continue;
                }

                var worldMove = new Vector3(sample.Move.x, 0f, sample.Move.y);
                motor.Step(worldMove, sample.Jump, GameConstants.NetworkTickDelta, CurrentSpeed());
                lastProcessed = sample.Tick;
                applied++;
            }

            if (lastProcessed > playerNetwork.LastProcessedTick.Value)
            {
                playerNetwork.LastProcessedTick.Value = lastProcessed;
            }
        }

        [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Owner)]
        private void SubmitInputRpc(InputSample[] samples)
        {
            if (!IsServer || samples == null)
            {
                return;
            }

            for (var index = 0; index < samples.Length; index++)
            {
                var sample = samples[index];
                if (sample.Tick < 0 || sample.Tick <= _lastReceivedTick)
                {
                    continue;
                }

                if (float.IsNaN(sample.Move.x) || float.IsNaN(sample.Move.y) ||
                    float.IsInfinity(sample.Move.x) || float.IsInfinity(sample.Move.y))
                {
                    continue;
                }

                sample.Move = Vector2.ClampMagnitude(sample.Move, 1f);
                _buffer.Add(sample);
                _lastReceivedTick = sample.Tick;
            }
        }

        public override void OnReanticipate(double lastRoundTripTime)
        {
            if (!IsSpawned || anticipatedTransform == null || !anticipatedTransform.ShouldReanticipate)
            {
                return;
            }

            var previous = anticipatedTransform.PreviousAnticipatedState;
            var authoritative = anticipatedTransform.AuthoritativeState;

            if (Vector3.Distance(previous.Position, authoritative.Position) >
                GameConstants.AuthoritativeTeleportThreshold)
            {
                ApplyAuthoritativeTeleport(authoritative);
                return;
            }

            if (!IsOwner)
            {
                if (Vector3.SqrMagnitude(previous.Position - authoritative.Position) > 0.0001f)
                {
                    anticipatedTransform.Smooth(previous, authoritative, GameConstants.RemoteSmoothSeconds);
                }

                return;
            }

            if (IsServer)
            {
                return;
            }

            var acknowledged = playerNetwork.LastProcessedTick.Value;
            _buffer.RemoveUpTo(acknowledged);

            if (_buffer.Count == 0)
            {
                return;
            }

            _buffer.CopyPendingTo(_pending);
            var position = authoritative.Position;
            var rotation = authoritative.Rotation;

            for (var index = 0; index < _pending.Count; index++)
            {
                var sample = _pending[index];
                var worldMove = new Vector3(sample.Move.x, 0f, sample.Move.y);
                var speed = sample.Speed > 0f
                    ? Mathf.Clamp(sample.Speed, GameConstants.PlayerSpeed * GameConstants.FlagCarrierSpeedMultiplier,
                        GameConstants.PlayerSpeed)
                    : GameConstants.PlayerSpeed;
                position = PlayerMotor.PredictHorizontal(position, worldMove, speed,
                    GameConstants.NetworkTickDelta);

                if (worldMove.sqrMagnitude > 0.0001f)
                {
                    rotation = Quaternion.LookRotation(worldMove.normalized, Vector3.up);
                }
            }

            var replayed = new AnticipatedNetworkTransform.TransformState
            {
                Position = position,
                Rotation = rotation,
                Scale = authoritative.Scale
            };

            var error = Vector3.Distance(previous.Position, replayed.Position);

            if (error < GameConstants.ReconciliationThreshold)
            {
                anticipatedTransform.AnticipateState(replayed);
            }
            else if (error < GameConstants.ReconciliationSnapThreshold)
            {
                _corrections++;
                BeginSmoothCorrection(previous, replayed);
                if (_corrections <= 5 || _corrections % 30 == 0)
                {
                    Debug.Log("[PlayerReconciliation] Corrected " + error.ToString("F3") + " m with " +
                              _pending.Count + " pending inputs.");
                }
            }
            else
            {
                _snaps++;
                ApplyAuthoritativeTeleport(authoritative);
                Debug.LogWarning("[PlayerReconciliation] Large correction of " + error.ToString("F2") +
                                 " m; snapped to the authoritative state.");
            }
        }

        private void BeginSmoothCorrection(AnticipatedNetworkTransform.TransformState previous,
            AnticipatedNetworkTransform.TransformState replayed)
        {
            var character = motor != null ? motor.Controller : null;
            if (character != null)
            {
                if (character.enabled)
                {
                    character.enabled = false;
                }

                _smoothing = true;
                _smoothEndTime = Time.time + GameConstants.ReconciliationSmoothSeconds;
            }

            anticipatedTransform.Smooth(previous, replayed, GameConstants.ReconciliationSmoothSeconds);
        }

        private void FinishSmoothCorrection()
        {
            _smoothing = false;

            var character = motor != null ? motor.Controller : null;
            if (character != null && !character.enabled)
            {
                character.enabled = true;
            }

            if (motor != null)
            {
                motor.ResetVerticalVelocity();
            }

            Debug.Log("[PlayerReconciliation] Correction smoothing finished; controller resynchronised at " +
                      transform.position + ".");
        }

        private void ApplyAuthoritativeTeleport(AnticipatedNetworkTransform.TransformState state)
        {
            var character = motor != null ? motor.Controller : null;
            var wasEnabled = character != null && (character.enabled || _smoothing);
            _smoothing = false;

            if (character != null && character.enabled)
            {
                character.enabled = false;
            }

            anticipatedTransform.AnticipateState(state);

            if (wasEnabled && character != null)
            {
                character.enabled = true;
            }

            if (motor != null)
            {
                motor.ResetVerticalVelocity();
            }

            _buffer.Clear();
            _pending.Clear();

            Debug.Log("[PlayerReconciliation] Authoritative teleport to " + state.Position +
                      " applied on client " + OwnerClientId + ".");
        }

        private bool IsMovementAllowed()
        {
            if (SceneManager.GetActiveScene().name != SceneNames.Arena)
            {
                return false;
            }

            if (playerNetwork == null || !playerNetwork.ArenaReady.Value)
            {
                return false;
            }

            if (MatchManager.Instance == null || MatchManager.Instance.Phase.Value != MatchPhase.Playing)
            {
                return false;
            }

            if (playerStun != null && playerStun.IsStunned.Value)
            {
                return false;
            }

            return transform.position.y > -5f;
        }

        private float CurrentSpeed()
        {
            var flag = FlagNetwork.Instance;
            if (flag != null && flag.IsCarriedBy(OwnerClientId))
            {
                return GameConstants.PlayerSpeed * GameConstants.FlagCarrierSpeedMultiplier;
            }

            return GameConstants.PlayerSpeed;
        }

        private Vector3 SampleWorldMove()
        {
            if (inputReader == null)
            {
                return Vector3.zero;
            }

            if (inputReader.HasAutomationMove)
            {
                return Vector3.ClampMagnitude(inputReader.AutomationMove, 1f);
            }

            var raw = inputReader.Move;
            if (raw.sqrMagnitude < 0.0001f)
            {
                return Vector3.zero;
            }

            var yaw = playerCamera != null ? playerCamera.Yaw : transform.eulerAngles.y;
            var world = Quaternion.Euler(0f, yaw, 0f) * new Vector3(raw.x, 0f, raw.y);
            return Vector3.ClampMagnitude(world, 1f);
        }
    }
}
