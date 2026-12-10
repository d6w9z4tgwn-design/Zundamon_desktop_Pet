using Live2D.Cubism.Core;
using UnityEngine;

namespace ZundamonDesktopPet
{
    [DisallowMultipleComponent]
    public sealed class ZundamonNaturalBehavior : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform modelRoot;
        [SerializeField] private ZundamonHitArea hitArea;
        [SerializeField] private ZundamonDragController dragController;

        [Header("Look - reaction delay")]
        [SerializeField] private float eyeSmoothTime = 0.045f;
        [SerializeField] private float faceSmoothTime = 0.18f;
        [SerializeField] private float bodySmoothTime = 0.42f;
        [SerializeField] private float lookDistancePixels = 520f;
        [SerializeField] private float maxFaceX = 24f;
        [SerializeField] private float maxFaceY = 18f;
        [SerializeField] private float maxFaceZ = 6f;
        [SerializeField] private float maxBodyX = 7f;
        [SerializeField] private float maxBodyY = 4f;
        [SerializeField] private float maxBodyZ = 4f;

        [Header("Petting")]
        [SerializeField] private float petMinSpeed = 80f;
        [SerializeField] private float petMaxSpeed = 1450f;
        [SerializeField, Range(0.5f, 4f)] private float petThreshold = 1.45f;
        [SerializeField] private float petDecayPerSecond = 0.62f;
        [SerializeField] private float happyHoldSeconds = 1.7f;

        [Header("Surprise")]
        [SerializeField] private float surpriseSpeed = 2050f;
        [SerializeField] private float surpriseDistance = 470f;
        [SerializeField] private float surpriseDuration = 0.72f;
        [SerializeField] private float surpriseCooldown = 2.2f;

        [Header("Idle")]
        [SerializeField] private float wanderAfterSeconds = 7.5f;
        [SerializeField] private float sleepyAfterSeconds = 70f;
        [SerializeField] private float verySleepyAfterSeconds = 210f;

        [Header("Blink")]
        [SerializeField] private Vector2 blinkIntervalSeconds = new Vector2(2.2f, 5.4f);
        [SerializeField, Range(0f, 1f)] private float doubleBlinkChance = 0.16f;
        [SerializeField, Range(0f, 0.03f)] private float maxBlinkEyeOffsetSeconds = 0.012f;
        [SerializeField, Range(1f, 2f)] private float focusedBlinkIntervalMultiplier = 1.30f;
        [SerializeField, Range(0f, 1f)] private float gazeShiftBlinkChance = 0.38f;

        [Header("Autonomous gestures")]
        [Tooltip("How long the cursor must stay still before an idle gesture may begin.")]
        [SerializeField] private float gestureStillSeconds = 7.5f;
        [SerializeField] private Vector2 gestureIntervalSeconds = new Vector2(8f, 15f);
        [SerializeField] private Vector2 nodDurationSeconds = new Vector2(0.65f, 0.95f);
        [SerializeField] private Vector2 listeningTiltDurationSeconds = new Vector2(1.0f, 1.6f);
        [SerializeField] private Vector2 weightShiftDurationSeconds = new Vector2(1.15f, 1.8f);
        [SerializeField] private Vector2 glanceDurationSeconds = new Vector2(0.8f, 1.25f);
        [SerializeField] private Vector2 stretchDurationSeconds = new Vector2(1.6f, 2.5f);
        [SerializeField, Range(0f, 1.5f)] private float gestureIntensity = 0.72f;
        [SerializeField] private bool enableSleepyNod = true;

        [Header("Human-like idle posture")]
        [SerializeField, Range(0f, 2f)] private float idlePostureIntensity = 0.55f;

        [Header("Torso reactions")]
        [SerializeField, Range(0f, 2f)] private float torsoReactionIntensity = 1f;
        [SerializeField, Range(0f, 2f)] private float torsoBreathAmplitude = 0.65f;
        [SerializeField, Range(0f, 1f)] private float shoulderReactionIntensity = 0.55f;
        private CubismParameter _shrug;
        private float _baseShrug;
        private float _shoulderWeight;

        [Header("Expression detail")]
        [SerializeField, Range(0f, 2f)] private float expressionDetailIntensity = 0.65f;

        [Header("Emotional transitions (artistic timing, not measured physiology)")]
        [SerializeField, Min(0.01f)] private float smileRiseSeconds = 0.28f;
        [SerializeField, Min(0.01f)] private float smileFadeSeconds = 1.2f;
        [SerializeField, Min(0.01f)] private float wakeSeconds = 0.85f;
        [SerializeField, Min(1f)] private float surpriseRecoverySeconds = 24f;
        [SerializeField, Range(0f, 0.8f)] private float surpriseHabituationStrength = 0.55f;

        private float _happyEmotion;
        private float _surpriseEmotion;
        private float _sleepyEmotion;
        private float _smileEyes;
        private float _smileCheeks;
        private float _heartWeight;
        private Vector3 _gestureExpression;
        private float _surpriseHabituation;
        private float _surpriseAmplitude = 1f;
        private bool _surpriseArmed = true;
        private bool _gestureWasBlocked;

        private Vector2 _mouse;
        private Vector2 _previousMouse;
        private Vector2 _mouseVelocity;
        private float _mouseSpeed;
        private float _stillSeconds;
        private bool _mouseInitialized;

        private Vector2 _idleLookOffset;
        private float _nextIdleLookTime;
        private Vector2 _microSaccade;
        private float _nextSaccadeTime;

        private float _petEnergy;
        private int _lastPetDirection;
        private float _happyUntil;
        private float _heartUntil;

        private float _surpriseStartedAt = -999f;
        private float _lastSurpriseAt = -999f;

        private float _nextBlinkAt;
        private float _blinkStartedAt = -999f;
        private int _blinkCount = 1;
        private float _blinkCloseSeconds = 0.055f;
        private float _blinkOpenSeconds = 0.095f;
        private float _blinkGapSeconds = 0.070f;
        private float _blinkRightEyeOffsetSeconds;
        private float _pendingEventBlinkAt = -999f;

        private float _nextGestureAt;
        private float _gestureStartedAt = -999f;
        private float _gestureDuration;
        private int _gestureKind;
        private float _gestureDirection;
        private float _motionSeed;

        private float _eyeX;
        private float _eyeY;
        private float _faceX;
        private float _faceY;
        private float _faceZ;
        private float _bodyX;
        private float _bodyY;
        private float _bodyZ;

        private float _eyeXVelocity;
        private float _eyeYVelocity;
        private float _faceXVelocity;
        private float _faceYVelocity;
        private float _faceZVelocity;
        private float _bodyXVelocity;
        private float _bodyYVelocity;
        private float _bodyZVelocity;

        private CubismParameter _angleX;
        private CubismParameter _angleY;
        private CubismParameter _angleZ;
        private CubismParameter _bodyAngleX;
        private CubismParameter _bodyAngleY;
        private CubismParameter _bodyAngleZ;
        private CubismParameter _eyeBallX;
        private CubismParameter _eyeBallY;
        private CubismParameter _eyeLOpen;
        private CubismParameter _eyeROpen;
        private CubismParameter _eyeLSmile;
        private CubismParameter _eyeRSmile;
        private CubismParameter _mouthForm;
        private CubismParameter _mouthOpen;
        private CubismParameter _cheek;
        private CubismParameter _cheek2;
        private CubismParameter _heart;
        private CubismParameter _sweat;
        private CubismParameter _edamame;
        private CubismParameter _edamame2;
        private CubismParameter _browLY;
        private CubismParameter _browRY;
        private CubismParameter _browLForm;
        private CubismParameter _browRForm;
        private CubismParameter _breath;

        private float _baseAngleX;
        private float _baseAngleY;
        private float _baseAngleZ;
        private float _baseBodyX;
        private float _baseBodyY;
        private float _baseBodyZ;
        private float _baseEyeBallX;
        private float _baseEyeBallY;
        private float _baseEyeLOpen;
        private float _baseEyeROpen;
        private float _baseEyeLSmile;
        private float _baseEyeRSmile;
        private float _baseMouthForm;
        private float _baseMouthOpen;
        private float _baseCheek;
        private float _baseCheek2;
        private float _baseHeart;
        private float _baseSweat;
        private float _baseEdamame;
        private float _baseEdamame2;
        private float _baseBrowLY;
        private float _baseBrowRY;
        private float _baseBrowLForm;
        private float _baseBrowRForm;
        private float _baseBreath;

        private void Awake()
        {
            if (modelRoot == null) modelRoot = transform;
            if (hitArea == null) hitArea = GetComponent<ZundamonHitArea>();
            if (dragController == null) dragController = GetComponent<ZundamonDragController>();

            ResolveParameters();
            CaptureBaseValues();

            _nextBlinkAt = Time.unscaledTime + Random.Range(blinkIntervalSeconds.x, blinkIntervalSeconds.y);
            _nextIdleLookTime = Time.unscaledTime + Random.Range(1.2f, 2.6f);
            _nextSaccadeTime = Time.unscaledTime + Random.Range(0.35f, 1.1f);
            _nextGestureAt = Time.unscaledTime + Random.Range(gestureIntervalSeconds.x, gestureIntervalSeconds.y);
            _motionSeed = Random.Range(10f, 1000f);
        }

        /// <summary>
        /// Applies the restrained timing and amplitudes used by this package's human-like idle behaviour.
        /// Useful for scenes that were saved before these defaults were introduced.
        /// </summary>
        public void ApplyHumanLikeTuning()
        {
            eyeSmoothTime = 0.045f;
            faceSmoothTime = 0.18f;
            bodySmoothTime = 0.42f;
            wanderAfterSeconds = 7.5f;
            sleepyAfterSeconds = 70f;
            verySleepyAfterSeconds = 210f;

            gestureStillSeconds = 7.5f;
            gestureIntervalSeconds = new Vector2(8f, 15f);
            nodDurationSeconds = new Vector2(0.65f, 0.95f);
            listeningTiltDurationSeconds = new Vector2(1.0f, 1.6f);
            weightShiftDurationSeconds = new Vector2(1.15f, 1.8f);
            glanceDurationSeconds = new Vector2(0.8f, 1.25f);
            stretchDurationSeconds = new Vector2(1.6f, 2.5f);
            gestureIntensity = 0.72f;
            idlePostureIntensity = 0.55f;
            expressionDetailIntensity = 0.65f;

            maxBlinkEyeOffsetSeconds = 0.012f;
            focusedBlinkIntervalMultiplier = 1.30f;
            gazeShiftBlinkChance = 0.38f;
            smileRiseSeconds = 0.28f;
            smileFadeSeconds = 1.2f;
            wakeSeconds = 0.85f;
            surpriseRecoverySeconds = 24f;
            surpriseHabituationStrength = 0.55f;
            torsoReactionIntensity = 1f;
            torsoBreathAmplitude = 0.65f;
            shoulderReactionIntensity = 0.55f;
        }

        private void Update()
        {
            var dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.001f, 0.05f);
            _mouse = NativeMouse.GetUnityScreenPosition();

            if (!_mouseInitialized)
            {
                _previousMouse = _mouse;
                _mouseInitialized = true;
            }

            var rawVelocity = (_mouse - _previousMouse) / dt;
            var velocityAlpha = 1f - Mathf.Exp(-dt * 13f);
            _mouseVelocity = Vector2.Lerp(_mouseVelocity, rawVelocity, velocityAlpha);
            _mouseSpeed = _mouseVelocity.magnitude;
            _previousMouse = _mouse;

            if (_mouseSpeed > 18f) _stillSeconds = 0f;
            else _stillSeconds += dt;

            UpdatePetting(dt);
            _surpriseHabituation = Mathf.Max(0f, _surpriseHabituation - dt / Mathf.Max(1f, surpriseRecoverySeconds));
            UpdateSurprise();
            UpdateEmotionalState(dt);
            UpdateIdleTargets();
            UpdateBlinkSchedule();
            UpdateAutonomousGesture();
        }

        private void LateUpdate()
        {
            var dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.001f, 0.05f);
            var now = Time.unscaledTime;

            var center = hitArea != null ? hitArea.GetScreenCenter() : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            var desiredPoint = GetDesiredLookPoint(center);
            var delta = desiredPoint - center;

            var nx = Mathf.Clamp(delta.x / Mathf.Max(lookDistancePixels, 1f), -1f, 1f);
            var ny = Mathf.Clamp(delta.y / Mathf.Max(lookDistancePixels, 1f), -1f, 1f);

            var velocityLeadX = Mathf.Clamp(_mouseVelocity.x / 5200f, -0.09f, 0.09f);
            var velocityLeadY = Mathf.Clamp(_mouseVelocity.y / 5200f, -0.08f, 0.08f);

            var desiredEyeX = Mathf.Clamp(nx + velocityLeadX + _microSaccade.x, -1f, 1f);
            var desiredEyeY = Mathf.Clamp(ny + velocityLeadY + _microSaccade.y, -1f, 1f);

            var proximity = 1f - Mathf.Clamp01(Vector2.Distance(_mouse, center) / 650f);
            var curiosity = Mathf.SmoothStep(0f, 1f, proximity);

            var desiredFaceX = nx * maxFaceX;
            var desiredFaceY = ny * maxFaceY + curiosity * 1.4f;
            var desiredFaceZ = -nx * maxFaceZ;

            var desiredBodyX = nx * maxBodyX;
            var desiredBodyY = ny * maxBodyY;
            var desiredBodyZ = -nx * maxBodyZ;

            if (dragController != null && dragController.IsDragging)
            {
                var dragTilt = Mathf.Clamp(_mouseVelocity.x / 120f, -13f, 13f);
                desiredFaceZ -= dragTilt * 0.45f;
                desiredBodyZ -= dragTilt;
                desiredBodyX += Mathf.Clamp(_mouseVelocity.x / 420f, -8f, 8f);
                desiredFaceY += Mathf.Clamp(_mouseVelocity.y / 520f, -5f, 5f);
            }

            var idleSway = Mathf.Sin(now * 0.74f) * 0.9f + Mathf.Sin(now * 0.31f + 1.7f) * 0.45f;
            desiredFaceZ += idleSway * 0.55f;
            desiredBodyZ += idleSway;

            var surpriseWeight = _surpriseEmotion;
            var happyWeight = _happyEmotion * (1f - surpriseWeight);
            var sleepyWeight = _sleepyEmotion * (1f - surpriseWeight);

            GetHumanIdlePostureDeltas(
                now,
                out var postureFaceX,
                out var postureFaceY,
                out var postureFaceZ,
                out var postureBodyX,
                out var postureBodyY,
                out var postureBodyZ);

            GetAutonomousGestureDeltas(
                now,
                sleepyWeight,
                out var gestureEyeX,
                out var gestureEyeY,
                out var gestureFaceX,
                out var gestureFaceY,
                out var gestureFaceZ,
                out var gestureBodyX,
                out var gestureBodyY,
                out var gestureBodyZ);

            desiredFaceZ += happyWeight * -4.5f;
            desiredFaceY += surpriseWeight * 3.5f - sleepyWeight * 7.5f;
            desiredFaceZ += surpriseWeight * 5.5f - sleepyWeight * 4f;
            desiredBodyY -= sleepyWeight * 2.5f;

            // Drive the primary torso parameters; X2/Y2/Z2 and bounce belong to physics.
            var dragging = dragController != null && dragController.IsDragging;
            var interaction = dragging ? 0f : torsoReactionIntensity;
            desiredBodyX += nx * happyWeight * 2.8f * interaction;
            desiredBodyZ -= nx * happyWeight * 2.0f * interaction;
            desiredBodyX -= nx * surpriseWeight * 3.0f * interaction;
            desiredBodyY += (happyWeight * 1.3f - surpriseWeight * 2.2f) * interaction;
            desiredBodyY += GetBreathWave(now) * torsoBreathAmplitude * (dragging ? 0f : 1f);

            var shoulderTarget = dragging ? 0f :
                Mathf.Clamp01((surpriseWeight + happyWeight * 0.18f) * shoulderReactionIntensity);
            _shoulderWeight = EaseEmotion(_shoulderWeight, shoulderTarget, 0.07f, 0.45f, dt);
            SetDelta(_shrug, _baseShrug, _shoulderWeight);

            desiredEyeX = Mathf.Clamp(desiredEyeX + gestureEyeX, -1f, 1f);
            desiredEyeY = Mathf.Clamp(desiredEyeY + gestureEyeY, -1f, 1f);
            desiredFaceX += postureFaceX;
            desiredFaceY += postureFaceY;
            desiredFaceZ += postureFaceZ;
            desiredBodyX += postureBodyX;
            desiredBodyY += postureBodyY;
            desiredBodyZ += postureBodyZ;
            desiredFaceX += gestureFaceX;
            desiredFaceY += gestureFaceY;
            desiredFaceZ += gestureFaceZ;
            desiredBodyX += gestureBodyX;
            desiredBodyY += gestureBodyY;
            desiredBodyZ += gestureBodyZ;

            _eyeX = Mathf.SmoothDamp(_eyeX, desiredEyeX, ref _eyeXVelocity, eyeSmoothTime, Mathf.Infinity, dt);
            _eyeY = Mathf.SmoothDamp(_eyeY, desiredEyeY, ref _eyeYVelocity, eyeSmoothTime, Mathf.Infinity, dt);
            _faceX = Mathf.SmoothDamp(_faceX, desiredFaceX, ref _faceXVelocity, faceSmoothTime, Mathf.Infinity, dt);
            _faceY = Mathf.SmoothDamp(_faceY, desiredFaceY, ref _faceYVelocity, faceSmoothTime, Mathf.Infinity, dt);
            _faceZ = Mathf.SmoothDamp(_faceZ, desiredFaceZ, ref _faceZVelocity, faceSmoothTime * 1.12f, Mathf.Infinity, dt);
            _bodyX = Mathf.SmoothDamp(_bodyX, desiredBodyX, ref _bodyXVelocity, bodySmoothTime, Mathf.Infinity, dt);
            _bodyY = Mathf.SmoothDamp(_bodyY, desiredBodyY, ref _bodyYVelocity, bodySmoothTime, Mathf.Infinity, dt);
            _bodyZ = Mathf.SmoothDamp(_bodyZ, desiredBodyZ, ref _bodyZVelocity, bodySmoothTime, Mathf.Infinity, dt);

            SetDelta(_eyeBallX, _baseEyeBallX, _eyeX);
            SetDelta(_eyeBallY, _baseEyeBallY, _eyeY);
            SetDelta(_angleX, _baseAngleX, _faceX);
            SetDelta(_angleY, _baseAngleY, _faceY);
            SetDelta(_angleZ, _baseAngleZ, _faceZ);
            SetDelta(_bodyAngleX, _baseBodyX, _bodyX);
            SetDelta(_bodyAngleY, _baseBodyY, _bodyY);
            SetDelta(_bodyAngleZ, _baseBodyZ, _bodyZ);

            ApplyFaceState(now, happyWeight, surpriseWeight, sleepyWeight, _eyeY);
            ApplyBreathing(now);
        }

        private Vector2 GetDesiredLookPoint(Vector2 center)
        {
            if (_stillSeconds < wanderAfterSeconds) return _mouse;
            return center + _idleLookOffset;
        }

        private void UpdateIdleTargets()
        {
            var now = Time.unscaledTime;

            if (now >= _nextSaccadeTime)
            {
                _microSaccade = Random.insideUnitCircle * Random.Range(0.010f, 0.035f);
                _nextSaccadeTime = now + Random.Range(0.42f, 1.25f);
            }

            if (_stillSeconds < wanderAfterSeconds)
            {
                _idleLookOffset = Vector2.Lerp(_idleLookOffset, Vector2.zero, 0.08f);
                return;
            }

            if (now >= _nextIdleLookTime)
            {
                var horizontal = Random.Range(-120f, 120f);
                var vertical = Random.Range(-65f, 75f);

                if (_stillSeconds > sleepyAfterSeconds)
                {
                    vertical -= Random.Range(25f, 75f);
                    horizontal *= 0.65f;
                }

                _idleLookOffset = new Vector2(horizontal, vertical);
                _nextIdleLookTime = now + Random.Range(1.5f, 4.1f);
            }
        }

        private void UpdatePetting(float dt)
        {
            var onHead = hitArea != null && hitArea.IsScreenPointOverHead(_mouse);
            var absX = Mathf.Abs(_mouseVelocity.x);
            var absY = Mathf.Abs(_mouseVelocity.y);
            var horizontalRatio = absX / Mathf.Max(absX + absY, 1f);

            var validSpeed = _mouseSpeed >= petMinSpeed && _mouseSpeed <= petMaxSpeed;
            var petting = onHead &&
                          !DesktopInteractionState.PointerOverDesktopIcon &&
                          validSpeed &&
                          horizontalRatio >= 0.63f;

            if (petting)
            {
                _petEnergy += (_mouseSpeed / 850f) * horizontalRatio * dt;

                var direction = _mouseVelocity.x > 0f ? 1 : -1;
                if (_lastPetDirection != 0 && direction != _lastPetDirection && absX > 110f)
                {
                    _petEnergy += 0.22f;
                }
                _lastPetDirection = direction;
            }
            else
            {
                _petEnergy = Mathf.Max(0f, _petEnergy - petDecayPerSecond * dt);
                if (!onHead) _lastPetDirection = 0;
            }

            if (_petEnergy >= petThreshold)
            {
                _petEnergy = petThreshold * 0.58f;
                _happyUntil = Time.unscaledTime + happyHoldSeconds;
                _heartUntil = Time.unscaledTime + 0.95f;
            }
        }

        private void UpdateSurprise()
        {
            var now = Time.unscaledTime;
            // A sustained fast cursor is one event, not a new scare each cooldown.
            if (_mouseSpeed < surpriseSpeed * 0.6f) _surpriseArmed = true;
            if (!_surpriseArmed) return;
            if (now - _lastSurpriseAt < surpriseCooldown) return;
            if (_mouseSpeed < surpriseSpeed) return;

            var center = hitArea != null ? hitArea.GetScreenCenter() : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            if (Vector2.Distance(_mouse, center) > surpriseDistance) return;

            if (dragController != null && dragController.IsDragging) return;

            _surpriseArmed = false;
            var intensity = Mathf.InverseLerp(surpriseSpeed, surpriseSpeed * 2f, _mouseSpeed);
            _surpriseAmplitude = Mathf.Lerp(0.65f, 1f, intensity) *
                                 (1f - surpriseHabituationStrength * _surpriseHabituation);
            _surpriseHabituation = Mathf.Clamp01(_surpriseHabituation + 0.28f);
            _surpriseStartedAt = now;
            _lastSurpriseAt = now;
            ScheduleEventBlink(now + surpriseDuration + Random.Range(0.09f, 0.24f));
        }

        private float GetSurpriseWeight(float now)
        {
            var t = (now - _surpriseStartedAt) / Mathf.Max(surpriseDuration, 0.01f);
            if (t < 0f || t >= 1f) return 0f;

            if (t < 0.14f) return _surpriseAmplitude * Mathf.SmoothStep(0f, 1f, t / 0.14f);
            return _surpriseAmplitude * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.14f) / 0.86f));
        }

        private void UpdateEmotionalState(float dt)
        {
            var now = Time.unscaledTime;
            _happyEmotion = EaseEmotion(_happyEmotion, GetHappyWeight(now), smileRiseSeconds, smileFadeSeconds, dt);
            _surpriseEmotion = EaseEmotion(_surpriseEmotion, GetSurpriseWeight(now), 0.035f, 0.26f, dt);
            _sleepyEmotion = EaseEmotion(_sleepyEmotion, GetSleepyWeight(), 2f, wakeSeconds, dt);

            // Mouth, eyes and blush settle at different speeds. Surprise temporarily wins.
            var smile = _happyEmotion * (1f - _surpriseEmotion);
            _smileEyes = EaseEmotion(_smileEyes, smile, 0.14f, 0.35f, dt);
            _smileCheeks = EaseEmotion(_smileCheeks, smile, 0.5f, 1.6f, dt);
            _heartWeight = EaseEmotion(_heartWeight, now < _heartUntil ? smile : 0f, 0.18f, 0.45f, dt);
        }

        private static float EaseEmotion(float current, float target, float rise, float fall, float dt)
        {
            var tau = Mathf.Max(0.01f, target > current ? rise : fall);
            return Mathf.Lerp(current, target, 1f - Mathf.Exp(-Mathf.Max(0f, dt) / tau));
        }

        private float GetHappyWeight(float now)
        {
            var hold = now < _happyUntil ? 1f : 0f;
            var pet = Mathf.Clamp01(_petEnergy / Mathf.Max(petThreshold, 0.01f));
            return Mathf.Max(hold, pet * 0.72f);
        }

        private float GetSleepyWeight()
        {
            if (_stillSeconds <= sleepyAfterSeconds) return 0f;
            return Mathf.InverseLerp(sleepyAfterSeconds, verySleepyAfterSeconds, _stillSeconds);
        }

        private void UpdateBlinkSchedule()
        {
            var now = Time.unscaledTime;

            if (_pendingEventBlinkAt >= 0f && now >= _pendingEventBlinkAt && !IsBlinkActive(now))
            {
                _pendingEventBlinkAt = -999f;
                BeginBlink(now, true);
                return;
            }

            if (now < _nextBlinkAt || IsBlinkActive(now)) return;

            BeginBlink(now, false);
        }

        private void BeginBlink(float now, bool eventBlink)
        {
            _blinkStartedAt = now;
            _blinkCount = !eventBlink && Random.value < doubleBlinkChance ? 2 : 1;
            _blinkCloseSeconds = Random.Range(0.040f, 0.068f);
            _blinkOpenSeconds = Random.Range(0.080f, 0.135f);
            _blinkGapSeconds = Random.Range(0.055f, 0.105f);
            _blinkRightEyeOffsetSeconds = Random.Range(-maxBlinkEyeOffsetSeconds, maxBlinkEyeOffsetSeconds);

            // Blinks are less frequent while the character is actively tracking the user.
            var focus = Mathf.InverseLerp(55f, 520f, _mouseSpeed);
            var interval = Random.Range(blinkIntervalSeconds.x, blinkIntervalSeconds.y);
            _nextBlinkAt = now + interval * Mathf.Lerp(1f, focusedBlinkIntervalMultiplier, focus);
        }

        private void ScheduleEventBlink(float when)
        {
            if (when > Time.unscaledTime)
            {
                _pendingEventBlinkAt = Mathf.Min(_pendingEventBlinkAt < 0f ? when : _pendingEventBlinkAt, when);
            }
        }

        private bool IsBlinkActive(float now)
        {
            return now >= _blinkStartedAt && now < _blinkStartedAt + GetBlinkDuration() + Mathf.Abs(_blinkRightEyeOffsetSeconds) + 0.12f;
        }

        private float GetBlinkDuration()
        {
            var singleDuration = _blinkCloseSeconds + _blinkOpenSeconds;
            return _blinkCount * singleDuration + (_blinkCount - 1) * _blinkGapSeconds;
        }

        private void UpdateAutonomousGesture()
        {
            var now = Time.unscaledTime;
            var isDragging = dragController != null && dragController.IsDragging;
            var isReacting = _happyEmotion > 0.12f || _surpriseEmotion > 0.05f;

            // Intentional cursor movement and explicit reactions always take precedence.
            if (_stillSeconds < gestureStillSeconds || isDragging || isReacting)
            {
                _gestureStartedAt = -999f;
                _gestureWasBlocked = true;
                return;
            }

            if (_gestureWasBlocked)
            {
                _gestureWasBlocked = false;
                _nextGestureAt = now + Random.Range(gestureIntervalSeconds.x, gestureIntervalSeconds.y);
            }

            if (now - _gestureStartedAt < _gestureDuration) return;
            if (now < _nextGestureAt) return;

            // Everyday gestures are weighted: an obvious stretch should be much rarer than a nod or glance.
            _gestureKind = ChooseGestureKind();
            _gestureDirection = Random.value < 0.5f ? -1f : 1f;
            _gestureDuration = GetGestureDuration(_gestureKind);
            _gestureStartedAt = now;
            _nextGestureAt = now + _gestureDuration + Random.Range(gestureIntervalSeconds.x, gestureIntervalSeconds.y);

            if (_gestureKind == 3 && Random.value < gazeShiftBlinkChance)
            {
                ScheduleEventBlink(now + Random.Range(0.10f, 0.25f));
            }
        }

        private int ChooseGestureKind()
        {
            var choice = Random.value;
            if (choice < 0.26f) return 0; // Nod.
            if (choice < 0.53f) return 1; // Listening tilt.
            if (choice < 0.80f) return 2; // Weight shift.
            if (choice < 0.96f) return 3; // Looking aside.
            return 4; // Stretch.
        }

        private float GetGestureDuration(int gestureKind)
        {
            Vector2 range;
            switch (gestureKind)
            {
                case 0: range = nodDurationSeconds; break;
                case 1: range = listeningTiltDurationSeconds; break;
                case 2: range = weightShiftDurationSeconds; break;
                case 3: range = glanceDurationSeconds; break;
                default: range = stretchDurationSeconds; break;
            }

            return Random.Range(Mathf.Min(range.x, range.y), Mathf.Max(range.x, range.y));
        }

        private void GetAutonomousGestureDeltas(
            float now,
            float sleepyWeight,
            out float eyeX,
            out float eyeY,
            out float faceX,
            out float faceY,
            out float faceZ,
            out float bodyX,
            out float bodyY,
            out float bodyZ)
        {
            eyeX = 0f;
            eyeY = 0f;
            faceX = 0f;
            faceY = 0f;
            faceZ = 0f;
            bodyX = 0f;
            bodyY = 0f;
            bodyZ = 0f;

            var elapsed = now - _gestureStartedAt;
            if (elapsed >= 0f && elapsed < _gestureDuration)
            {
                var t = elapsed / Mathf.Max(_gestureDuration, 0.01f);
                var envelope = Mathf.Sin(t * Mathf.PI);
                var strength = gestureIntensity;

                switch (_gestureKind)
                {
                    case 0: // A gentle two-part nod.
                        var nod = Mathf.Sin(t * Mathf.PI * 2.2f) * envelope;
                        faceY += nod * 3.6f * strength;
                        bodyY += nod * 1.1f * strength;
                        break;
                    case 1: // Listen with a slight head tilt.
                        faceZ += _gestureDirection * envelope * 3.8f * strength;
                        bodyZ += _gestureDirection * envelope * 1.7f * strength;
                        faceX += _gestureDirection * envelope * 0.8f * strength;
                        break;
                    case 2: // A short, curious shift of weight.
                        var sway = Mathf.Sin(t * Mathf.PI * 2f) * envelope;
                        faceX += _gestureDirection * sway * 2.5f * strength;
                        faceZ -= _gestureDirection * sway * 1.3f * strength;
                        bodyX += _gestureDirection * sway * 1.7f * strength;
                        bodyZ -= _gestureDirection * sway * 2.0f * strength;
                        break;
                    case 3: // Eyes move first, then the face follows and returns.
                        var glance = Mathf.Sin(t * Mathf.PI);
                        eyeX += _gestureDirection * glance * 0.42f * strength;
                        eyeY += glance * 0.06f * strength;
                        faceX += _gestureDirection * glance * 2.6f * strength;
                        faceZ -= _gestureDirection * glance * 1.7f * strength;
                        bodyX += _gestureDirection * glance * 0.8f * strength;
                        break;
                    default: // A restrained stretch: chest up, shoulders settle back down.
                        faceY += envelope * 2.1f * strength;
                        faceZ += _gestureDirection * envelope * 1.4f * strength;
                        bodyY += envelope * 1.7f * strength;
                        bodyZ += _gestureDirection * envelope * 1.8f * strength;
                        break;
                }
            }

            // Long inactivity adds a slow drowsy nod without moving the desktop anchor.
            if (enableSleepyNod && sleepyWeight > 0f &&
                (dragController == null || !dragController.IsDragging))
            {
                var sleepyNod = Mathf.Sin(now * 1.25f) * sleepyWeight;
                faceY -= (0.8f + sleepyNod * 1.8f) * sleepyWeight;
                bodyY -= (0.3f + sleepyNod * 0.7f) * sleepyWeight;
            }
        }

        private void GetHumanIdlePostureDeltas(
            float now,
            out float faceX,
            out float faceY,
            out float faceZ,
            out float bodyX,
            out float bodyY,
            out float bodyZ)
        {
            faceX = 0f;
            faceY = 0f;
            faceZ = 0f;
            bodyX = 0f;
            bodyY = 0f;
            bodyZ = 0f;

            if (idlePostureIntensity <= 0f || (dragController != null && dragController.IsDragging)) return;

            // Layered Perlin noise prevents the obvious loop produced by pure sine waves.
            // It is deliberately small: the model should look settled, not continuously animated.
            var calm = Mathf.InverseLerp(260f, 18f, _mouseSpeed) * idlePostureIntensity *
                       (1f - Mathf.Max(_happyEmotion, _surpriseEmotion));
            var slow = SignedNoise(_motionSeed, now * 0.105f);
            var medium = SignedNoise(_motionSeed + 31.7f, now * 0.29f);
            var quick = SignedNoise(_motionSeed + 82.4f, now * 0.63f);

            faceX = (slow * 0.75f + medium * 0.30f) * calm;
            faceY = (medium * 0.65f + quick * 0.16f) * calm;
            faceZ = (slow * 1.10f + medium * 0.42f) * calm;
            bodyX = (slow * 0.45f + medium * 0.20f) * calm;
            bodyY = (medium * 0.26f + quick * 0.08f) * calm;
            bodyZ = (slow * 0.72f + medium * 0.30f) * calm;
        }

        private static float SignedNoise(float x, float y)
        {
            return Mathf.PerlinNoise(x, y) * 2f - 1f;
        }

        private float GetBlinkWeight(float now)
        {
            if (_blinkStartedAt < 0f) return 0f;

            var singleDuration = _blinkCloseSeconds + _blinkOpenSeconds;
            var totalDuration = GetBlinkDuration();
            var elapsed = now - _blinkStartedAt;

            if (elapsed < 0f || elapsed >= totalDuration) return 0f;

            for (var i = 0; i < _blinkCount; i++)
            {
                var start = i * (singleDuration + _blinkGapSeconds);
                var local = elapsed - start;
                if (local < 0f || local >= singleDuration) continue;

                if (local < _blinkCloseSeconds)
                {
                    var t = local / _blinkCloseSeconds;
                    return Mathf.SmoothStep(0f, 1f, t);
                }
                else
                {
                    var t = (local - _blinkCloseSeconds) / _blinkOpenSeconds;
                    return 1f - Mathf.SmoothStep(0f, 1f, t);
                }
            }

            return 0f;
        }

        private void ApplyFaceState(float now, float happy, float surprise, float sleepy, float eyeVertical)
        {
            var blink = GetBlinkWeight(now);
            GetGestureExpressionWeights(now, out var interested, out var thoughtful, out var relaxed);
            var dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.001f, 0.05f);
            var priority = (dragController != null && dragController.IsDragging) ? 0f : 1f - Mathf.Max(happy, surprise);
            _gestureExpression.x = EaseEmotion(_gestureExpression.x, interested * priority, 0.16f, 0.40f, dt);
            _gestureExpression.y = EaseEmotion(_gestureExpression.y, thoughtful * priority, 0.22f, 0.55f, dt);
            _gestureExpression.z = EaseEmotion(_gestureExpression.z, relaxed * priority, 0.30f, 0.70f, dt);
            interested = _gestureExpression.x * expressionDetailIntensity;
            thoughtful = _gestureExpression.y * expressionDetailIntensity;
            relaxed = _gestureExpression.z * expressionDetailIntensity;

            SetDelta(_eyeLSmile, _baseEyeLSmile, _smileEyes * (1f - surprise) * 0.95f + relaxed * 0.12f);
            SetDelta(_eyeRSmile, _baseEyeRSmile, _smileEyes * (1f - surprise) * 0.95f + relaxed * 0.12f);
            SetDelta(_mouthForm, _baseMouthForm,
                happy * 0.78f + relaxed * 0.16f - thoughtful * 0.10f - surprise * 0.10f + sleepy * 0.10f);
            SetDelta(_mouthOpen, _baseMouthOpen, happy * 0.10f + surprise * 0.82f + interested * 0.05f);
            SetDelta(_cheek, _baseCheek, _smileCheeks * 0.48f + relaxed * 0.10f);
            SetDelta(_cheek2, _baseCheek2, _smileCheeks * 0.24f + relaxed * 0.16f);
            SetDelta(_heart, _baseHeart, _heartWeight * (1f - surprise) * 0.85f);
            SetDelta(_sweat, _baseSweat, surprise * 0.35f);
            SetDelta(_browLY, _baseBrowLY, surprise * 0.28f + interested * 0.18f - thoughtful * 0.08f - sleepy * 0.10f);
            SetDelta(_browRY, _baseBrowRY, surprise * 0.28f + interested * 0.11f - thoughtful * 0.13f - sleepy * 0.10f);
            SetDelta(_browLForm, _baseBrowLForm, interested * 0.13f - thoughtful * 0.18f);
            SetDelta(_browRForm, _baseBrowRForm, interested * 0.08f - thoughtful * 0.22f);

            SetDelta(_edamame, _baseEdamame, -surprise * 0.9f);
            SetDelta(_edamame2, _baseEdamame2, surprise * 0.9f);

            // Eyelids follow vertical gaze a little, and each eye closes on its own timing.
            ApplyEyeOpen(_eyeLOpen, _baseEyeLOpen, blink, surprise, sleepy, eyeVertical * 0.05f);
            ApplyEyeOpen(_eyeROpen, _baseEyeROpen, GetBlinkWeight(now - _blinkRightEyeOffsetSeconds), surprise, sleepy, eyeVertical * 0.05f);
        }

        private void GetGestureExpressionWeights(float now, out float interested, out float thoughtful, out float relaxed)
        {
            interested = 0f;
            thoughtful = 0f;
            relaxed = 0f;

            var elapsed = now - _gestureStartedAt;
            if (elapsed < 0f || elapsed >= _gestureDuration) return;

            var t = elapsed / Mathf.Max(_gestureDuration, 0.01f);
            var envelope = Mathf.Sin(t * Mathf.PI);
            switch (_gestureKind)
            {
                case 1: // Listening tilt.
                    interested = envelope;
                    break;
                case 2: // Weight shift.
                    relaxed = envelope;
                    break;
                case 3: // Looking aside.
                    thoughtful = envelope;
                    break;
                case 4: // Stretch.
                    relaxed = envelope * 0.8f;
                    break;
            }
        }

        private static void ApplyEyeOpen(CubismParameter parameter, float baseValue, float blink, float surprise, float sleepy, float extra)
        {
            if (parameter == null) return;

            var alertValue = baseValue + surprise * 0.22f + extra;
            var sleepyValue = alertValue - sleepy * 0.30f;
            var closed = parameter.MinimumValue;
            parameter.Value = Mathf.Clamp(Mathf.Lerp(sleepyValue, closed, blink), parameter.MinimumValue, parameter.MaximumValue);
        }

        private void ApplyBreathing(float now)
        {
            if (_breath == null) return;

            var span = Mathf.Max(0.0001f, _breath.MaximumValue - _breath.MinimumValue);
            var wave = GetBreathWave(now);
            var value = _baseBreath + wave * span * 0.09f;
            _breath.Value = Mathf.Clamp(value, _breath.MinimumValue, _breath.MaximumValue);
        }

        private static float GetBreathWave(float now)
        {
            return Mathf.Sin(now * 1.55f) * 0.5f + Mathf.Sin(now * 0.77f + 0.9f) * 0.18f;
        }

        private void ResolveParameters()
        {
            _angleX = Find("ParamAngleX");
            _angleY = Find("ParamAngleY");
            _angleZ = Find("ParamAngleZ");
            _bodyAngleX = Find("ParamBodyAngleX");
            _bodyAngleY = Find("ParamBodyAngleY");
            _bodyAngleZ = Find("ParamBodyAngleZ");
            _eyeBallX = Find("ParamEyeBallX");
            _eyeBallY = Find("ParamEyeBallY");
            _eyeLOpen = Find("ParamEyeLOpen");
            _eyeROpen = Find("ParamEyeROpen");
            _eyeLSmile = Find("ParamEyeLSmile");
            _eyeRSmile = Find("ParamEyeRSmile");
            _mouthForm = Find("ParamMouthForm");
            _mouthOpen = Find("ParamMouthOpenY");
            _cheek = Find("ParamCheek");
            _cheek2 = Find("ParamCheek2");
            _heart = Find("ParamHeart");
            _sweat = Find("ParamSweat");
            _edamame = Find("ParamEdamame");
            _edamame2 = Find("ParamEdamame2");
            _browLY = Find("ParamBrowLY");
            _browRY = Find("ParamBrowRY");
            _browLForm = Find("ParamBrowLForm");
            _browRForm = Find("ParamBrowRForm");
            _breath = Find("ParamBreath");
            _shrug = Find("ParamShrug");
        }

        private CubismParameter Find(string parameterId)
        {
            if (modelRoot == null) return null;

            var direct = modelRoot.Find("Parameters/" + parameterId);
            if (direct != null)
            {
                var parameter = direct.GetComponent<CubismParameter>();
                if (parameter != null) return parameter;
            }

            var parameters = modelRoot.GetComponentsInChildren<CubismParameter>(true);
            for (var i = 0; i < parameters.Length; i++)
            {
                var parameter = parameters[i];
                if (parameter == null) continue;
                if (parameter.Id == parameterId || parameter.name == parameterId) return parameter;
            }
            return null;
        }

        private void CaptureBaseValues()
        {
            _baseAngleX = GetValue(_angleX);
            _baseAngleY = GetValue(_angleY);
            _baseAngleZ = GetValue(_angleZ);
            _baseBodyX = GetValue(_bodyAngleX);
            _baseBodyY = GetValue(_bodyAngleY);
            _baseBodyZ = GetValue(_bodyAngleZ);
            _baseEyeBallX = GetValue(_eyeBallX);
            _baseEyeBallY = GetValue(_eyeBallY);
            _baseEyeLOpen = GetValue(_eyeLOpen);
            _baseEyeROpen = GetValue(_eyeROpen);
            _baseEyeLSmile = GetValue(_eyeLSmile);
            _baseEyeRSmile = GetValue(_eyeRSmile);
            _baseMouthForm = GetValue(_mouthForm);
            _baseMouthOpen = GetValue(_mouthOpen);
            _baseCheek = GetValue(_cheek);
            _baseCheek2 = GetValue(_cheek2);
            _baseHeart = GetValue(_heart);
            _baseSweat = GetValue(_sweat);
            _baseEdamame = GetValue(_edamame);
            _baseEdamame2 = GetValue(_edamame2);
            _baseBrowLY = GetValue(_browLY);
            _baseBrowRY = GetValue(_browRY);
            _baseBrowLForm = GetValue(_browLForm);
            _baseBrowRForm = GetValue(_browRForm);
            _baseBreath = GetValue(_breath);
            _baseShrug = GetValue(_shrug);
        }

        private static float GetValue(CubismParameter parameter)
        {
            return parameter != null ? parameter.Value : 0f;
        }

        private static void SetDelta(CubismParameter parameter, float baseValue, float delta)
        {
            if (parameter == null) return;
            parameter.Value = Mathf.Clamp(baseValue + delta, parameter.MinimumValue, parameter.MaximumValue);
        }
    }
}
