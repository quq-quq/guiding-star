using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

namespace TanShadow.MotionMatchingLab
{
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public sealed class MotionLabGuardian : MonoBehaviour
    {
        public enum Clip { Idle, Walk, Run, LeftSlash, RightSlash, JumpToBar, Hang, Stab, Dive, Rise, PalmUp }
        public event Action<MotionLabGuardian, Clip> SlashContact;
        public event Action<Vector3> SlashStarted;

        public bool HoldPalmGesture { get; set; }
        public bool PalmGuideVisible => InputEnabled && !externallyCarried && state == State.Gesture &&
                                        HoldPalmGesture && !palmReleasing && time >= .83f;
        const float PalmRaiseStart = .38f;
        const float PalmHoldAt = 1.28f;
        const float PalmLowerStart = 2.39f;
        const float PalmLowerEnd = 3.38f;
        bool palmReleasing, palmRewind;

        [SerializeField, Range(.1f, .9f)] float leftSlashContact = .46f;
        [SerializeField, Range(.1f, .9f)] float rightSlashContact = .40f;
        [SerializeField, Range(1f, 3f)] float slashPlaybackSpeed = 1f;
        enum State { Ground, Attack, Align, Jump, Hang, Stab, Dive, Rise, Gesture, IdleBridge }

        [Serializable]
        public struct Travel
        {
            public Vector3[] samples;
            public float duration;

            public Vector3 At(float time)
            {
                if (samples == null || samples.Length == 0)
                    return Vector3.zero;
                float frame = Mathf.Clamp01(time / duration) * (samples.Length - 1);
                int i = Mathf.FloorToInt(frame);
                return Vector3.Lerp(samples[i], samples[Mathf.Min(i + 1, samples.Length - 1)], frame - i);
            }
        }

        const int ClipCount = (int)Clip.PalmUp + 1;
        const float IdleBridgeDuration = .14f;
        [SerializeField] Animator visual;
        [SerializeField] Transform visualOffset, visualRoot, takeoff;
        [SerializeField] AnimationClip[] clips;
        [SerializeField] bool enableBarAction = true;
        [SerializeField] bool directionalDive;
        [SerializeField, Min(0f)] float steepSlideSpeed;
        [SerializeField, Range(0f, 89f)] float steepSlideAngle = 30f;
        [SerializeField, Min(0f)] float steepClimbSeconds = .25f;
        [SerializeField, Min(1f)] float diveWindupSpeed = 1f;
        const float DiveTakeoffTime = .33f;
        [SerializeField] Transform movementCamera;
        [SerializeField] Travel jump, dive, rise;
        [SerializeField] GuardianLocomotionData locomotion;

        readonly float[] weights = new float[ClipCount];
        readonly float[] startWeights = new float[ClipCount];
        readonly double[] times = new double[ClipCount];
        readonly AnimationClipPlayable[] playables = new AnimationClipPlayable[ClipCount];

        CharacterController capsule;
        GuardianLabCamera orbitCamera;
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        Vector3 visualBind, rootBind, spawn, journeyStart, alignFrom, velocity, acceleration;
        Vector3 lastDownhill;
        float steepClimbElapsed;
        bool slidingOnSteepGround;
        Quaternion alignRotation, spawnRotation;
        State state;
        Clip active, queuedAction;
        GuardianMotionMatcher motionMatcher;
        Gait motionGait;
        Vector3 wantedMotionVelocity, actualMotionVelocity;
        bool advanceStride;
        float time, blendTime, blendLength, pace = 1f, alignDuration, verticalSpeed, yawSpeed;

        bool externallyCarried;
        public bool Ready => graph.IsValid();
        public bool MotionMatchingReady => HasMotionMatching;
        public bool GroundStride => state == State.Ground && advanceStride && capsule && capsule.isGrounded;
        public bool IsSlashing => state == State.Attack;
        public Transform LeftToe => motionMatcher?.LeftToe;
        public Transform RightToe => motionMatcher?.RightToe;

        public void SetExternalCarry(bool carried)
        {
            if (externallyCarried == carried) return;
            externallyCarried = carried;
            if (!Ready) return;
            ResetPose();
            if (carried) Begin(State.Hang, Clip.Hang, .11f);
        }
        public bool IsDiving => state == State.Dive;
        public bool InputEnabled { get; set; } = true;
        public Transform Takeoff => takeoff;
        public string Status => state.ToString();
        public string ClipName
        {
            get
            {
                if (!Ready) return string.Empty;
                string matchedClip = state == State.Ground ? motionMatcher?.ClipName : null;
                return string.IsNullOrEmpty(matchedClip) ? clips[(int)active].name : matchedClip;
            }
        }

        bool HasMotionMatching => motionMatcher != null && motionMatcher.Ready;
        float MovementYaw => orbitCamera ? orbitCamera.Yaw
            : movementCamera ? movementCamera.eulerAngles.y : spawnRotation.eulerAngles.y;

        public void SetMovementCamera(Transform cameraTransform)
        {
            movementCamera = cameraTransform;
            orbitCamera = cameraTransform ? cameraTransform.GetComponent<GuardianLabCamera>() : null;
        }

        public void ConfigureLocomotion(GuardianLocomotionData data)
        {
            locomotion = data;
            if (Ready) InitializeMotionMatcher();
        }

        void InitializeMotionMatcher()
        {
            motionMatcher = locomotion ? new GuardianMotionMatcher(locomotion, transform, visual, visualOffset) : null;
        }

        public void Configure(Animator animator, Transform holder, Transform skeletonRoot, Transform launch,
            AnimationClip[] motions, Travel jumpPath, Travel divePath, Travel risePath)
        {
            visual = animator;
            visualOffset = holder;
            visualRoot = skeletonRoot;
            takeoff = launch;
            clips = motions;
            jump = jumpPath;
            dive = divePath;
            rise = risePath;
        }

        void OnEnable()
        {
            if (!visual || !visualOffset || !visualRoot || (enableBarAction && !takeoff) || clips == null || clips.Length != ClipCount
                || Array.Exists(clips, clip => !clip))
                return;

            capsule = GetComponent<CharacterController>();
            spawn = transform.position;
            spawnRotation = transform.rotation;
            SetMovementCamera(movementCamera);
            visualBind = visualOffset.localPosition;
            rootBind = transform.InverseTransformPoint(visualRoot.position);
            visual.applyRootMotion = false;
            visual.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            graph = PlayableGraph.Create("Guardian animations");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, ClipCount);
            for (int i = 0; i < ClipCount; i++)
            {
                playables[i] = AnimationClipPlayable.Create(graph, clips[i]);
                playables[i].SetApplyFootIK(false);
                playables[i].SetSpeed(0d);
                graph.Connect(playables[i], 0, mixer, i);
            }
            AnimationPlayableOutput.Create(graph, "Guardian", visual).SetSourcePlayable(mixer);
            graph.Play();
            InitializeMotionMatcher();
            ResetPose();
        }

        void OnDisable()
        {
            if (graph.IsValid())
                graph.Destroy();
            motionMatcher = null;
            if (visualOffset)
                visualOffset.localPosition = visualBind;
        }

        void Update()
        {
            if (!Ready)
                return;
            if (externallyCarried)
            {
                bool stab = ShadowTan.Core.Services.Services.TryGet<ShadowTan.Core.Contracts.IGameplayInputService>(out var carriedInput)
                    ? carriedInput.Pressed("Attack") : Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
                if (state == State.Hang && stab)
                    Begin(State.Stab, Clip.Stab, .07f);
                Tick(Vector2.zero, false, false, false, false, false, false, Time.deltaTime);
                return;
            }
            if (!InputEnabled)
            {
                if (state == State.Attack)
                    Tick(Vector2.zero, false, false, false, false, false, false, Time.deltaTime);
                else
                {
                    if (active != Clip.Idle || state == State.IdleBridge) Begin(State.Ground, Clip.Idle, .13f);
                    StopMovement();
                    float dt = Mathf.Min(Time.deltaTime, .05f);
                    AdvanceMotionMatching(dt);
                    Evaluate(dt);
                }
                return;
            }
            Keyboard key = Keyboard.current;
            Mouse mouse = Mouse.current;
            Gamepad pad = Gamepad.current;
            bool mouseActions = mouse != null && (!orbitCamera || orbitCamera.MouseActionsEnabled);

            Vector2 padMove = pad != null ? pad.leftStick.ReadValue() : Vector2.zero;
            bool padActive = pad != null && (padMove.sqrMagnitude > .02f
                || pad.buttonSouth.isPressed || pad.buttonEast.isPressed || pad.buttonWest.isPressed
                || pad.buttonNorth.isPressed || pad.rightShoulder.isPressed || pad.leftStickButton.isPressed);

            Vector2 move;
            bool walk, sprint, left, right, grab, dive, gesture, gestureHeld = false;
            if (ShadowTan.Core.Services.Services.TryGet<ShadowTan.Core.Contracts.IGameplayInputService>(out var savedInput))
            {
                move = savedInput.ReadVector("Move");
                walk = savedInput.Walking;
                sprint = savedInput.Held("Sprint");
                bool allowAttack = savedInput.UsingGamepad || mouseActions || movementCamera;
                left = allowAttack && savedInput.Pressed("Attack");
                right = allowAttack && savedInput.Pressed("AttackRight");
                grab = enableBarAction && savedInput.Pressed("Grab");
                dive = savedInput.Pressed("Roll");
                gesture = savedInput.Pressed("Gesture");
                gestureHeld = savedInput.Held("Gesture");
            }
            else if (padActive)
            {
                move = padMove;
                walk = padMove.magnitude < .55f;
                sprint = pad.leftStickButton.isPressed || pad.rightTrigger.isPressed;
                left = pad.buttonWest.wasPressedThisFrame;
                right = pad.buttonEast.wasPressedThisFrame;
                grab = enableBarAction && pad.rightShoulder.wasPressedThisFrame;
                dive = pad.buttonSouth.wasPressedThisFrame;
                gesture = pad.buttonNorth.wasPressedThisFrame;
                gestureHeld = pad.buttonNorth.isPressed || (key != null && key.qKey.isPressed);
            }
            else
            {
                move = key == null ? Vector2.zero : new Vector2(
                    (key.dKey.isPressed ? 1f : 0f) - (key.aKey.isPressed ? 1f : 0f),
                    (key.wKey.isPressed ? 1f : 0f) - (key.sKey.isPressed ? 1f : 0f));
                walk = key != null && (key.leftAltKey.isPressed || key.rightAltKey.isPressed);
                sprint = key != null && (key.leftShiftKey.isPressed || key.rightShiftKey.isPressed);
                left = (mouseActions && mouse.leftButton.wasPressedThisFrame)
                    || (movementCamera && key != null && key.fKey.wasPressedThisFrame);
                right = mouseActions && mouse.rightButton.wasPressedThisFrame;
                grab = enableBarAction && key != null && key.eKey.wasPressedThisFrame;
                dive = key != null && key.spaceKey.wasPressedThisFrame;
                gesture = key != null && key.qKey.wasPressedThisFrame;
                gestureHeld = key != null && key.qKey.isPressed;
            }
            if (movementCamera)
            {
                Vector3 world = Quaternion.Euler(0f, MovementYaw, 0f)
                                * new Vector3(move.x, 0f, move.y);
                move = new Vector2(world.x, world.z);
            }
            Tick(move, walk, sprint, left, right, grab, dive, Time.deltaTime, gesture, gestureHeld);
        }

        public void Tick(Vector2 move, bool walk, bool sprint, bool left, bool right, bool grab, bool divePressed, float deltaTime,
            bool gesturePressed = false, bool gestureHeld = false)
        {
            if (!Ready || deltaTime <= 0)
                return;
            float dt = Mathf.Min(deltaTime, .05f);
            Clip? contact = null;
            switch (state)
            {
                case State.Ground:
                    Locomote(move, walk, sprint, left, right, grab, divePressed,
                        HoldPalmGesture ? gestureHeld : gesturePressed, dt);
                    break;
                case State.IdleBridge:
                    if (blendTime >= blendLength) StartGroundAction(queuedAction);
                    break;
                case State.Attack:
                    float hitTime = clips[(int)active].length * (active == Clip.LeftSlash ? leftSlashContact : rightSlashContact);
                    float attackDelta = dt * slashPlaybackSpeed;
                    if (time < hitTime && time + attackDelta >= hitTime) contact = active;
                    if (Ended(attackDelta)) Begin(State.Ground, Clip.Idle, .105f);
                    break;
                case State.Gesture:
                    if (HoldPalmGesture) AdvancePalmGesture(gestureHeld, dt);
                    else if (Ended(dt)) Begin(State.Ground, Clip.Idle, .105f);
                    break;
                case State.Align:
                    Align(dt);
                    break;
                case State.Jump:
                    AdvanceTravel(jump, State.Hang, Clip.Hang, .075f, dt);
                    break;
                case State.Hang:
                    if (right) Begin(State.Stab, Clip.Stab, .07f);
                    break;
                case State.Stab:
                    if (Ended(dt)) Begin(State.Hang, Clip.Hang, .08f);
                    break;
                case State.Dive:
                    float windupStep = Mathf.Clamp((DiveTakeoffTime - time) / diveWindupSpeed, 0f, dt);
                    AdvanceTravel(dive, State.Rise, Clip.Rise, .065f, dt + windupStep * (diveWindupSpeed - 1f));
                    break;
                case State.Rise:
                    AdvanceTravel(rise, State.Ground, Clip.Idle, .105f, dt);
                    break;
            }
            AdvanceMotionMatching(dt);
            Evaluate(dt);
            if (contact.HasValue) SlashContact?.Invoke(this, contact.Value);
        }

        void AdvancePalmGesture(bool held, float dt)
        {
            if (!palmReleasing && held)
            {
                time = Mathf.Min(PalmHoldAt, time + dt * 2f);
                return;
            }
            if (!palmReleasing)
            {
                palmReleasing = true;
                palmRewind = time < PalmHoldAt;
                if (!palmRewind)
                    time = PalmLowerStart;
            }

            time += dt * (palmRewind ? -2f : 1.65f);
            if (palmRewind ? time <= PalmRaiseStart : time >= PalmLowerEnd)
                Begin(State.Ground, Clip.Idle, .105f);
        }

        public void ResetPose()
        {
            if (!Ready) return;
            state = State.Ground;
            active = queuedAction = Clip.Idle;
            time = 0f;
            steepClimbElapsed = 0f;
            slidingOnSteepGround = false;
            lastDownhill = Vector3.zero;
            StopMovement();
            motionMatcher?.Reset();
            pace = 1f;
            Array.Clear(weights, 0, ClipCount);
            Array.Clear(times, 0, ClipCount);
            weights[0] = 1f;
            blendLength = blendTime = 0f;
            Evaluate(0f);
        }

        bool TrySlideOnSlope(Vector2 input, float dt)
        {
            Vector3 center = transform.TransformPoint(capsule.center);
            float reach = capsule.bounds.extents.y + 0.24f;
            if (!Physics.Raycast(center, Vector3.down, out var ground, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                ground.collider.transform.IsChildOf(transform) ||
                Physics.GetIgnoreLayerCollision(gameObject.layer, ground.collider.gameObject.layer))
                return false;

            Vector3 wish = new Vector3(input.x, 0f, input.y);
            if (!(ground.collider is TerrainCollider) || Vector3.Angle(ground.normal, Vector3.up) <= steepSlideAngle)
            {
                // Holding uphill across the foot of the slope must not grant another climb.
                if (Vector3.Dot(wish, lastDownhill) >= -.05f)
                {
                    steepClimbElapsed = 0f;
                    slidingOnSteepGround = false;
                }
                return false;
            }

            lastDownhill = Vector3.ProjectOnPlane(Vector3.down, ground.normal).normalized;
            bool climbing = Vector3.Dot(wish, lastDownhill) < -.05f;
            if (!slidingOnSteepGround && climbing && steepClimbElapsed < steepClimbSeconds)
            {
                steepClimbElapsed += dt;
                return false;
            }

            slidingOnSteepGround = true;
            StopMovement();
            capsule.Move((lastDownhill * steepSlideSpeed + Vector3.down * 2f) * dt);
            if (active != Clip.Idle)
                Begin(State.Ground, Clip.Idle, .10f);
            return true;
        }

        void Locomote(Vector2 input, bool walk, bool sprint, bool left, bool right, bool grab, bool divePressed, bool gesturePressed,
            float dt)
        {
            if (transform.position.y < -5f)
            {
                capsule.enabled = false;
                transform.SetPositionAndRotation(spawn, enableBarAction && takeoff ? takeoff.rotation : spawnRotation);
                capsule.enabled = true;
                ResetPose();
            }
            if (steepSlideSpeed > 0f && TrySlideOnSlope(input, dt))
                return;

            if (capsule.isGrounded)
            {
                if (enableBarAction && grab && NearTakeoff())
                {
                    RequestGroundAction(Clip.JumpToBar);
                    return;
                }
                if (divePressed)
                {
                    if (directionalDive)
                    {
                        StopMovement();
                        if (input.sqrMagnitude > .001f)
                            transform.rotation = Quaternion.LookRotation(new Vector3(input.x, 0f, input.y));
                        StartGroundAction(Clip.Dive);
                    }
                    else RequestGroundAction(Clip.Dive);
                    return;
                }
                if (left || right)
                {
                    Clip slash = right ? Clip.RightSlash : Clip.LeftSlash;
                    if (slashPlaybackSpeed > 1f) StartGroundAction(slash);
                    else RequestGroundAction(slash);
                    return;
                }
                if (gesturePressed && HoldPalmGesture)
                {
                    StopMovement();
                    StartGroundAction(Clip.PalmUp);
                    return;
                }
                if (gesturePressed && (HasMotionMatching || (active == Clip.Idle && input.sqrMagnitude <= .001f)))
                {
                    RequestGroundAction(Clip.PalmUp);
                    return;
                }
            }

            Vector3 wish = Vector3.ClampMagnitude(new Vector3(input.x, 0f, input.y), 1f);
            bool moving = wish.sqrMagnitude > .001f;
            bool walking = walk && !sprint;
            Gait gait = sprint ? Gait.Sprint : walking ? Gait.Walk : Gait.Run;
            float speed = sprint ? 6.45f : walking ? 1.88f : 4.70f;
            float matchedSpeed = speed;
            float turnScale = HasMotionMatching && capsule.isGrounded
                ? motionMatcher.FaceMovement(MovementYaw, gait, velocity.magnitude, moving, dt) : 1f;
            if (moving)
            {
                if (HasMotionMatching)
                {
                    matchedSpeed = motionMatcher.MoveSpeed(gait, wish, MovementYaw);
                    speed = matchedSpeed * turnScale;
                }
                else
                {
                    float desiredYaw = Mathf.Atan2(wish.x, wish.z) * Mathf.Rad2Deg;
                    float yaw = Mathf.SmoothDampAngle(transform.eulerAngles.y, desiredYaw, ref yawSpeed, .085f, 720f, dt);
                    transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                }
                DriveOnGround(wish * speed, .115f, 36f, dt);
            }
            else
            {
                if (HasMotionMatching && velocity.sqrMagnitude > .005f)
                    DriveOnGround(Vector3.zero, .10f, 60f, dt);
                else
                    velocity = acceleration = Vector3.zero;
                yawSpeed = 0f;
            }
            verticalSpeed = capsule.isGrounded ? -2f : verticalSpeed - 18f * dt;
            Vector3 from = transform.position;
            CollisionFlags contact = capsule.Move((velocity + Vector3.up * verticalSpeed) * dt);
            Vector3 moved = (transform.position - from) / dt;
            moved.y = 0f;
            if ((contact & CollisionFlags.Sides) != 0)
                velocity = moved;

            float movedSpeed = moved.magnitude;
            advanceStride = moving && movedSpeed >= (active == Clip.Idle ? .30f : .20f);
            bool blocked = (contact & CollisionFlags.Sides) != 0 && movedSpeed < .20f;
            motionGait = moving && !blocked ? gait : Gait.Idle;
            wantedMotionVelocity = motionGait != Gait.Idle ? wish * matchedSpeed : Vector3.zero;
            actualMotionVelocity = moved;

            Clip next = !advanceStride ? Clip.Idle : walking ? Clip.Walk : Clip.Run;
            float strideSpeed = next == Clip.Walk ? 1.88f : 4.70f;
            float targetRate = next == Clip.Idle ? 1f : Mathf.Clamp(movedSpeed / strideSpeed, .5f, 1.45f);
            pace = Mathf.Lerp(pace, targetRate, 1f - Mathf.Exp(-18f * dt));
            if (active != next)
            {
                bool gaitSwitch = active != Clip.Idle && next != Clip.Idle;
                float stride = gaitSwitch ? Mathf.Repeat((float)times[(int)active] / clips[(int)active].length * 4f, 1f) : 0f;
                Play(next, gaitSwitch ? .13f : next == Clip.Idle ? .08f : .10f, clips[(int)next].length * stride / 4f);
            }
        }

        void DriveOnGround(Vector3 desired, float response, float maxAcceleration, float dt)
        {
            if (HasMotionMatching && motionMatcher.Pivoting && desired.sqrMagnitude < .001f)
            {
                velocity = Vector3.MoveTowards(velocity, Vector3.zero, 195f * dt);
                acceleration = Vector3.zero;
                return;
            }

            velocity = Vector3.SmoothDamp(velocity, desired, ref acceleration, response, maxAcceleration, dt);
        }

        void RequestGroundAction(Clip clip)
        {
            StopMovement();
            if (!HasMotionMatching)
            {
                StartGroundAction(clip);
                return;
            }

            queuedAction = clip;
            Begin(State.IdleBridge, Clip.Idle, IdleBridgeDuration);
        }

        void StartGroundAction(Clip clip)
        {
            switch (clip)
            {
                case Clip.JumpToBar:
                    alignFrom = transform.position;
                    alignRotation = transform.rotation;
                    alignDuration = Mathf.Lerp(.09f, .20f, Quaternion.Angle(alignRotation, takeoff.rotation) / 180f);
                    Begin(State.Align, Clip.JumpToBar, .085f);
                    break;
                case Clip.Dive:
                    journeyStart = transform.position;
                    Begin(State.Dive, Clip.Dive, .085f / diveWindupSpeed);
                    break;
                case Clip.LeftSlash:
                case Clip.RightSlash:
                    Begin(State.Attack, clip, .075f / slashPlaybackSpeed);
                    SlashStarted?.Invoke(transform.forward);
                    break;
                case Clip.PalmUp:
                    Begin(State.Gesture, Clip.PalmUp, .14f);
                    if (HoldPalmGesture)
                    {
                        palmReleasing = palmRewind = false;
                        time = PalmRaiseStart;
                    }
                    break;
            }
        }

        void AdvanceMotionMatching(float dt)
        {
            motionMatcher?.Advance(motionGait, wantedMotionVelocity, actualMotionVelocity, MovementYaw,
                state == State.Ground && capsule.isGrounded && InputEnabled, dt);
        }

        bool NearTakeoff()
        {
            Vector3 delta = takeoff.position - transform.position;
            return new Vector2(delta.x, delta.z).sqrMagnitude <= .82f * .82f && Mathf.Abs(delta.y) < .24f;
        }

        void StopMovement()
        {
            velocity = acceleration = Vector3.zero;
            verticalSpeed = yawSpeed = 0f;
            advanceStride = false;
            motionGait = Gait.Idle;
            wantedMotionVelocity = actualMotionVelocity = Vector3.zero;
        }

        void Align(float dt)
        {
            time += dt;
            float blend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / alignDuration));
            Vector3 position = Vector3.Lerp(alignFrom, takeoff.position, blend);
            capsule.Move(position - transform.position);
            transform.rotation = Quaternion.Slerp(alignRotation, takeoff.rotation, blend);
            if (time < alignDuration)
                return;
            if (Vector3.Distance(transform.position, takeoff.position) > .095f)
            {
                Begin(State.Ground, Clip.Idle, .10f);
                return;
            }
            journeyStart = transform.position;
            time = 0f;
            state = State.Jump;
        }

        void AdvanceTravel(Travel travel, State nextState, Clip nextClip, float blend, float dt)
        {
            float before = time;
            float length = clips[(int)active].length;
            time = Mathf.Min(time + dt, length);
            Vector3 next = journeyStart + transform.rotation * travel.At(time);
            CollisionFlags hit = capsule.Move(next - transform.position);
            if (state == State.Jump && (hit & (CollisionFlags.Sides | CollisionFlags.Above)) != 0
                && Vector3.Distance(transform.position, next) > .075f)
            {
                Begin(State.Ground, Clip.Idle, .10f);
                return;
            }
            times[(int)active] = before;
            if (time >= length - .001f)
            {
                journeyStart = transform.position;
                Begin(nextState, nextClip, blend);
            }
        }

        bool Ended(float dt)
        {
            time += dt;
            return time >= clips[(int)active].length - .005f;
        }

        void Begin(State next, Clip clip, float blend)
        {
            state = next;
            if (next != State.IdleBridge) queuedAction = Clip.Idle;
            time = 0f;
            Play(clip, blend, 0f);
        }

        void Play(Clip clip, float duration, float offset)
        {
            Array.Copy(weights, startWeights, ClipCount);
            active = clip;
            if (weights[(int)clip] < .08f || (slashPlaybackSpeed > 1f && clip is Clip.LeftSlash or Clip.RightSlash))
                times[(int)clip] = offset;
            blendLength = duration;
            blendTime = 0f;
        }

        void Evaluate(float dt)
        {
            blendTime += dt;
            float blend = blendLength <= 0f ? 1f : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(blendTime / blendLength));
            for (int i = 0; i < ClipCount; i++)
            {
                bool target = i == (int)active;
                weights[i] = Mathf.Lerp(startWeights[i], target ? 1f : 0f, blend);
                mixer.SetInputWeight(i, weights[i]);
                if (weights[i] <= .0001f)
                    continue;
                Clip clip = (Clip)i;
                bool gait = clip is Clip.Walk or Clip.Run;
                bool loop = gait || clip is Clip.Idle or Clip.Hang;
                if (target && state == State.Dive && diveWindupSpeed > 1f)
                    times[i] = time;
                else if (target && state == State.Gesture && HoldPalmGesture)
                    times[i] = time;
                else if (!(target && state == State.Align) && (!gait || advanceStride))
                    times[i] += dt * (gait ? pace : (clip is Clip.LeftSlash or Clip.RightSlash ? slashPlaybackSpeed : 1f));
                times[i] = loop ? times[i] % clips[i].length : Math.Min(times[i], clips[i].length);
                playables[i].SetTime(times[i]);
            }
            visualOffset.localPosition = visualBind;
            graph.Evaluate(0f);
            // More than one top-level bone carries the translation in the FBX.
            // Cancel it on their shared model parent so no skinned branches can separate.
            visualOffset.localPosition = visualBind + rootBind - transform.InverseTransformPoint(visualRoot.position);
            motionMatcher?.ApplyPose();
        }
    }
}
