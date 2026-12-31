using UnityEngine;
using UnityEngine.Animations.Rigging;
using Unity.Cinemachine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace StarterAssets
{
    [RequireComponent(typeof(CharacterController))]
#if ENABLE_INPUT_SYSTEM
    [RequireComponent(typeof(PlayerInput))]
#endif
    public class PlayerMovement : MonoBehaviour
    {
        [Header("Player Movement")]
        public float MoveSpeed = 2.0f;
        public float SprintSpeed = 5.335f;
        [Range(0.0f, 0.3f)]
        public float RotationSmoothTime = 0.12f;
        public float SpeedChangeRate = 10.0f;

        [Header("Crouch & Roll Mechanics")]
        public float CrouchSpeed = 1.5f;
        public float RollSpeed = 6.0f;
        public float NormalHeight = 1.8f;
        public float CrouchHeight = 0.9f;
        public float RollDuration = 0.8f;

        [Header("Combat & Defense")]
        [Tooltip("0 = Unarmed, 1 = Sword, 2 = Hammer, 3 = Bow")]
        public int CurrentWeapon = 0;
        public bool IsStrafing = false;
        public bool IsBlocking = false;
        public bool PlayerIsAiming = false;
        public bool IsWeaponWheelOpen = false;
        public bool IsRolling => _isRolling;
        public float ComboResetWindow = 1.4f;
        public float InputBufferTime = 0.35f;
        [Tooltip("How fast the player turns to follow the mouse/camera direction while attacking (lower = snappier, higher = heavier)")]
        public float AttackRotationSmoothTime = 0.08f;

        [Header("Animator Combat Layer Reset (On Roll)")]
        public string MeleeLayerName = "Melee Attacks";
        public string MeleeEmptyStateName = "Null";

        [Header("Sword Visual Models (Hand vs Holster)")]
        public GameObject SwordHandMesh;
        public GameObject SwordHolsteredMesh;

        [Header("Hammer Visual Models (Hand vs Holster)")]
        public GameObject HammerHandMesh;
        public GameObject HammerHolsteredMesh;

        [Header("Bow Visual Models (Hand vs Holster)")]
        public GameObject BowHandMesh;
        public GameObject BowHolsteredMesh;

        [Header("Melee Hitboxes")]
        public MeleeWeaponHitbox SwordHitbox;
        public MeleeWeaponHitbox HammerHitbox;
        [Tooltip("Damage multiplier applied to the final hit of a sword or hammer combo")]
        public float FinisherDamageMultiplier = 1.5f;

        [Header("Animation Rigging")]
        [Tooltip("Rig containing the IK constraint for Sword blocking")]
        public Rig BlockRig;
        [Tooltip("Rig containing the IK constraint for Hammer blocking")]
        public Rig HammerBlockRig;
        [Tooltip("Rig 3 containing the chest Multi-Aim and hand Two-Bone IK constraints")]
        public Rig BowRig;
        [Tooltip("How quickly the rig weights blend in and out")]
        public float RigBlendSpeed = 12f;

        [Header("Bow Combat Settings")]
        public GameObject ArrowPrefab;
        public Transform ArrowSpawnPoint;
        public float ArrowLaunchForce = 45f;
        public float BowFireCooldown = 0.4f;
        [Tooltip("Layers the bow crosshair raycast can hit (Enemies, Ground, Obstacles)")]
        public LayerMask AimLayers = ~0;
        private float _bowFireTimer = 0f;

        [Header("Magical Arrow Visuals & Crosshair")]
        public GameObject NockedArrowMesh;
        public GameObject CrosshairUI;

        [Header("Airborne, Gravity & Dual-Check Landing")]
        public float JumpHeight = 1.2f;
        public float Gravity = -15.0f;
        public float JumpTimeout = 0.20f;
        public float FallTimeout = 0.15f;
        public float HardLandingThreshold = -14.0f;
        public float HardLandingLockDuration = 0.85f;

        [Header("Player Grounded & Distance Check")]
        public bool Grounded = true;
        public float GroundDistance = 0f;
        public float GroundedOffset = -0.14f;
        public float GroundedRadius = 0.28f;
        public LayerMask GroundLayers;

        [Header("Cinemachine Camera (Unity 6 / Cinemachine 3)")]
        public GameObject CinemachineCameraTarget;
        public CinemachineCamera FollowCamera;
        public CinemachineCamera AimCamera;
        public int NormalCameraPriority = 10;
        public int AimCameraPriority = 20;
        public float TopClamp = 70.0f;
        public float BottomClamp = -30.0f;
        public float CameraAngleOverride = 0.0f;
        public bool LockCameraPosition = false;

        [Header("Animation")]
        public Animator _animator;
        public float AnimationDampTime = 0.1f;

        // Internals
        private int _previousWeapon = -1;
        private bool _isHardLanding = false;
        private float _hardLandTimer = 0.0f;
        private int _comboStep = 0;
        private float _comboTimer = 0.0f;
        private bool _isAttacking;
        private float _attackDurationTimer = 0.0f;
        private bool _hasBufferedAttack = false;
        private float _bufferTimer = 0.0f;
        private float _wheelCloseIgnoreInputUntil = 0f;

        private float _cinemachineTargetYaw;
        private float _cinemachineTargetPitch;
        private float _speed;
        private float _targetRotation = 0.0f;
        private float _rotationVelocity;
        private float _verticalVelocity;
        private float _terminalVelocity = 53.0f;
        private float _jumpTimeoutDelta;
        private float _fallTimeoutDelta;
        private float _animationBlend;
        private float _landingMomentumCache = 0f;

        private bool _isCrouching;
        private bool _isRolling;
        private float _rollTimer;
        private bool _isDead;

        // Animator IDs
        private int _animIDInputMagnitude;
        private int _animIDInputHorizontal;
        private int _animIDInputVertical;
        private int _animIDIsGrounded;
        private int _animIDGroundDistance;
        private int _animIDVerticalVelocity;
        private int _animIDIsStrafing;
        private int _animIDJump;
        private int _animIDForwardSpeed;
        private int _animIDIsCrouching;
        private int _animIDTakeoffMomentum;
        private int _animIDRoll;
        private int _animIDLandingMomentum;
        private int _animIDWeaponType;
        private int _animIDAttack;
        private int _animIDComboIndex;
        private int _animIDIsBlocking;
        private int _animIDImpactVelocity;
        private int _animIDIsAiming;
        private int _animIDShoot;
        private int _animIDPowerCharger;
        private int _animIDLandHard;
        private int _animIDEquipBow;
        private int _animIDDie;
        private int _animIDIsDead;

#if ENABLE_INPUT_SYSTEM
        private PlayerInput _playerInput;
#endif
        private CharacterController _controller;
        private StarterAssetsInputs _input;
        private PlayerHealth _playerHealth;
        private PlayerAbilities _playerAbilities;
        private GameObject _mainCamera;
        private Camera _mainCameraComponent;

        private const float _threshold = 0.01f;
        private bool _hasAnimator;

        private void Awake()
        {
            if (_mainCamera == null)
            {
                _mainCamera = GameObject.FindGameObjectWithTag("MainCamera");
            }

            if (_mainCamera != null)
            {
                _mainCameraComponent = _mainCamera.GetComponent<Camera>();
            }

            _playerHealth = GetComponent<PlayerHealth>();
            _playerAbilities = GetComponent<PlayerAbilities>();
        }

        private void OnEnable()
        {
            if (_playerHealth == null)
                _playerHealth = GetComponent<PlayerHealth>();

            if (_playerHealth != null)
                _playerHealth.OnDied += HandleDeath;
        }

        private void OnDisable()
        {
            if (_playerHealth != null)
                _playerHealth.OnDied -= HandleDeath;
        }

        private void Start()
        {
            if (CinemachineCameraTarget != null)
            {
                _cinemachineTargetYaw = CinemachineCameraTarget.transform.rotation.eulerAngles.y;
                _cinemachineTargetPitch = CinemachineCameraTarget.transform.rotation.eulerAngles.x;
            }

            if (_animator == null)
            {
                _animator = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();
            }
            _hasAnimator = _animator != null;

            _controller = GetComponent<CharacterController>();
            _input = GetComponent<StarterAssetsInputs>();

            if (_playerHealth == null)
                _playerHealth = GetComponent<PlayerHealth>();

            if (_playerAbilities == null)
                _playerAbilities = GetComponent<PlayerAbilities>();

#if ENABLE_INPUT_SYSTEM
            _playerInput = GetComponent<PlayerInput>();
#endif

            AssignAnimationIDs();

            _jumpTimeoutDelta = JumpTimeout;
            _fallTimeoutDelta = FallTimeout;

            // Initialize Rig weights
            if (BlockRig != null) BlockRig.weight = 0f;
            if (HammerBlockRig != null) HammerBlockRig.weight = 0f;
            if (BowRig != null) BowRig.weight = 0f;

            // Keep both virtual cameras active for clean blend evaluations
            if (FollowCamera != null) FollowCamera.Priority.Value = NormalCameraPriority;
            if (AimCamera != null) AimCamera.Priority.Value = NormalCameraPriority - 1;

            // Ensure arrow visuals and crosshair start hidden
            if (NockedArrowMesh != null) NockedArrowMesh.SetActive(false);
            if (CrosshairUI != null) CrosshairUI.SetActive(false);

            ApplyWeaponChange(CurrentWeapon);
        }

        private void Update()
        {
            _hasAnimator = _animator != null;

            if (_isDead)
            {
                GroundedCheck();
                JumpAndGravity();
                if (_controller != null)
                {
                    _controller.Move(new Vector3(0.0f, _verticalVelocity, 0.0f) * Time.deltaTime);
                }
                return;
            }

            UpdateHardLandingLock();
            // HandleWeaponSwitch(); // Disabled: weapons are now switched via WeaponWheelManager
            HandleDefenseInput();
            HandleBowCombat();
            HandleComboCombat();
            HandleActionInputs();
            GroundedCheck();
            JumpAndGravity();
            Move();
            AdjustColliderHeight();
        }

        private void LateUpdate()
        {
            CameraRotation();
            UpdateRigWeights();
        }

        private void UpdateRigWeights()
        {
            if (BlockRig != null)
            {
                float targetSwordWeight = (!_isDead && IsBlocking && CurrentWeapon == 1) ? 1.0f : 0.0f;
                BlockRig.weight = Mathf.MoveTowards(BlockRig.weight, targetSwordWeight, Time.deltaTime * RigBlendSpeed);
            }

            if (HammerBlockRig != null)
            {
                float targetHammerWeight = (!_isDead && IsBlocking && CurrentWeapon == 2) ? 1.0f : 0.0f;
                HammerBlockRig.weight = Mathf.MoveTowards(HammerBlockRig.weight, targetHammerWeight, Time.deltaTime * RigBlendSpeed);
            }

            if (BowRig != null)
            {
                float targetBowWeight = (!_isDead && PlayerIsAiming && CurrentWeapon == 3) ? 1.0f : 0.0f;
                BowRig.weight = Mathf.MoveTowards(BowRig.weight, targetBowWeight, Time.deltaTime * RigBlendSpeed);
            }
        }

        private void UpdateWeaponVisuals()
        {
            bool isSwordEquipped = (CurrentWeapon == 1);
            if (SwordHandMesh != null) SwordHandMesh.SetActive(isSwordEquipped);
            if (SwordHolsteredMesh != null) SwordHolsteredMesh.SetActive(!isSwordEquipped);

            bool isHammerEquipped = (CurrentWeapon == 2);
            if (HammerHandMesh != null) HammerHandMesh.SetActive(isHammerEquipped);
            if (HammerHolsteredMesh != null) HammerHolsteredMesh.SetActive(!isHammerEquipped);

            bool isBowEquipped = (CurrentWeapon == 3);
            if (BowHandMesh != null) BowHandMesh.SetActive(isBowEquipped);
            if (BowHolsteredMesh != null) BowHolsteredMesh.SetActive(!isBowEquipped);
        }

        private void AssignAnimationIDs()
        {
            _animIDInputMagnitude = Animator.StringToHash("InputMagnitude");
            _animIDInputHorizontal = Animator.StringToHash("InputHorizontal");
            _animIDInputVertical = Animator.StringToHash("InputVertical");
            _animIDIsGrounded = Animator.StringToHash("IsGrounded");
            _animIDGroundDistance = Animator.StringToHash("GroundDistance");
            _animIDVerticalVelocity = Animator.StringToHash("VerticalVelocity");
            _animIDIsStrafing = Animator.StringToHash("IsStrafing");
            _animIDJump = Animator.StringToHash("Jump");
            _animIDForwardSpeed = Animator.StringToHash("ForwardSpeed");
            _animIDIsCrouching = Animator.StringToHash("IsCrouching");
            _animIDTakeoffMomentum = Animator.StringToHash("TakeoffMomentum");
            _animIDRoll = Animator.StringToHash("Roll");
            _animIDLandingMomentum = Animator.StringToHash("LandingMomentum");
            _animIDWeaponType = Animator.StringToHash("WeaponType");
            _animIDAttack = Animator.StringToHash("Attack");
            _animIDComboIndex = Animator.StringToHash("ComboIndex");
            _animIDIsBlocking = Animator.StringToHash("IsBlocking");
            _animIDImpactVelocity = Animator.StringToHash("ImpactVelocity");
            _animIDIsAiming = Animator.StringToHash("IsAiming");
            _animIDShoot = Animator.StringToHash("Shoot");
            _animIDPowerCharger = Animator.StringToHash("PowerCharger");
            _animIDLandHard = Animator.StringToHash("LandHard");
            _animIDEquipBow = Animator.StringToHash("EquipBow");
            _animIDDie = Animator.StringToHash("Die");
            _animIDIsDead = Animator.StringToHash("IsDead");
        }

        private void UpdateHardLandingLock()
        {
            if (_isHardLanding)
            {
                _hardLandTimer -= Time.deltaTime;
                if (_hardLandTimer <= 0f) _isHardLanding = false;
            }
        }

        // Called by WeaponWheelManager when opening or closing the radial wheel
        public void SetWeaponWheelOpen(bool isOpen)
        {
            IsWeaponWheelOpen = isOpen;
            if (!isOpen)
            {
                // Ignore the LMB click that selected a weapon for 0.15s so it doesn't trigger a swing/shot
                _wheelCloseIgnoreInputUntil = Time.unscaledTime + 0.15f;
                _hasBufferedAttack = false;
            }
        }

        private void HandleWeaponSwitch()
        {
            if (_input == null || _isAttacking || _isRolling || _isHardLanding) return;

            int requestedWeapon = CurrentWeapon;

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (Keyboard.current.digit0Key.wasPressedThisFrame) requestedWeapon = 0;
                if (Keyboard.current.digit1Key.wasPressedThisFrame) requestedWeapon = 1;
                if (Keyboard.current.digit2Key.wasPressedThisFrame) requestedWeapon = 2;
                if (Keyboard.current.digit3Key.wasPressedThisFrame) requestedWeapon = 3;
            }
#else
            if (Input.GetKeyDown(KeyCode.Alpha0)) requestedWeapon = 0;
            if (Input.GetKeyDown(KeyCode.Alpha1)) requestedWeapon = 1;
            if (Input.GetKeyDown(KeyCode.Alpha2)) requestedWeapon = 2;
            if (Input.GetKeyDown(KeyCode.Alpha3)) requestedWeapon = 3;
#endif

            if (requestedWeapon != _previousWeapon)
            {
                ApplyWeaponChange(requestedWeapon);
            }
        }

        public void ApplyWeaponChange(int newWeapon)
        {
            AnimEvent_DisableWeaponHitbox();

            CurrentWeapon = newWeapon;
            _previousWeapon = CurrentWeapon;

            UpdateWeaponVisuals();

            if (CurrentWeapon != 3)
            {
                if (PlayerIsAiming)
                {
                    PlayerIsAiming = false;
                    IsStrafing = false;
                    if (AimCamera != null) AimCamera.Priority.Value = NormalCameraPriority - 1;
                }
                if (BowRig != null) BowRig.weight = 0f;
                if (NockedArrowMesh != null) NockedArrowMesh.SetActive(false);
                if (CrosshairUI != null) CrosshairUI.SetActive(false);
            }

            if (_hasAnimator)
            {
                _animator.SetInteger(_animIDWeaponType, CurrentWeapon);
                _animator.SetBool(_animIDEquipBow, CurrentWeapon == 3);
                _animator.SetBool(_animIDIsAiming, PlayerIsAiming);
            }
        }

        private void HandleDefenseInput()
        {
            if (_input == null || _isRolling || _isAttacking || _isHardLanding || CurrentWeapon == 3 || IsWeaponWheelOpen)
            {
                if (IsBlocking)
                {
                    IsBlocking = false;
                    if (_hasAnimator) _animator.SetBool(_animIDIsBlocking, false);
                }
                return;
            }

            bool rightClickHold = false;
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.rightButton.isPressed) rightClickHold = true;
#else
            if (Input.GetMouseButton(1)) rightClickHold = true;
#endif

            IsBlocking = rightClickHold;

            if (IsBlocking && _isCrouching)
            {
                _isCrouching = false;
                if (_hasAnimator) _animator.SetBool(_animIDIsCrouching, false);
            }

            if (_hasAnimator)
            {
                _animator.SetBool(_animIDIsBlocking, IsBlocking);
            }
        }

        private void HandleBowCombat()
        {
            if (_bowFireTimer > 0f)
            {
                _bowFireTimer -= Time.deltaTime;
            }

            if (CurrentWeapon != 3 || _input == null || _isRolling || _isHardLanding || IsWeaponWheelOpen)
            {
                if (PlayerIsAiming)
                {
                    PlayerIsAiming = false;
                    IsStrafing = false;
                    if (AimCamera != null) AimCamera.Priority.Value = NormalCameraPriority - 1;
                    if (_hasAnimator) _animator.SetBool(_animIDIsAiming, false);
                }

                if (NockedArrowMesh != null && NockedArrowMesh.activeSelf) NockedArrowMesh.SetActive(false);
                if (CrosshairUI != null && CrosshairUI.activeSelf) CrosshairUI.SetActive(false);
                return;
            }

            bool rmbHeld = false;
            bool lmbPressed = false;

#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                rmbHeld = Mouse.current.rightButton.isPressed;
                lmbPressed = Mouse.current.leftButton.wasPressedThisFrame;
            }
#else
            rmbHeld = Input.GetMouseButton(1);
            lmbPressed = Input.GetMouseButtonDown(0);
#endif

            PlayerIsAiming = rmbHeld && Grounded;
            IsStrafing = PlayerIsAiming;

            if (AimCamera != null)
            {
                AimCamera.Priority.Value = PlayerIsAiming ? AimCameraPriority : NormalCameraPriority - 1;
            }

            if (NockedArrowMesh != null && NockedArrowMesh.activeSelf != PlayerIsAiming)
            {
                NockedArrowMesh.SetActive(PlayerIsAiming);
            }

            if (CrosshairUI != null && CrosshairUI.activeSelf != PlayerIsAiming)
            {
                CrosshairUI.SetActive(PlayerIsAiming);
            }

            if (PlayerIsAiming && _isCrouching)
            {
                _isCrouching = false;
                if (_hasAnimator) _animator.SetBool(_animIDIsCrouching, false);
            }

            if (_hasAnimator)
            {
                _animator.SetBool(_animIDIsAiming, PlayerIsAiming);
            }

            bool canShootStamina = _playerHealth == null || _playerHealth.CanPerformStaminaAction;
            if (PlayerIsAiming && lmbPressed && _bowFireTimer <= 0f && Time.unscaledTime >= _wheelCloseIgnoreInputUntil && canShootStamina)
            {
                _bowFireTimer = BowFireCooldown;

                if (_playerHealth != null)
                {
                    _playerHealth.ConsumeStamina(_playerHealth.BowShotCost);
                }

                if (_hasAnimator)
                {
                    _animator.ResetTrigger(_animIDShoot);
                    _animator.SetTrigger(_animIDShoot);
                }

                ShootArrow();
            }
        }

        public void ShootArrow()
        {
            if (ArrowPrefab == null || ArrowSpawnPoint == null) return;

            Vector3 targetPoint;
            Camera cam = _mainCameraComponent != null ? _mainCameraComponent : Camera.main;

            if (cam != null)
            {
                Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                if (Physics.Raycast(ray, out RaycastHit hit, 150f, AimLayers, QueryTriggerInteraction.Ignore))
                {
                    targetPoint = hit.point;
                }
                else
                {
                    targetPoint = ray.GetPoint(80f);
                }
            }
            else
            {
                targetPoint = ArrowSpawnPoint.position + transform.forward * 80f;
            }

            Vector3 shootDirection = (targetPoint - ArrowSpawnPoint.position).normalized;
            GameObject arrow = Instantiate(ArrowPrefab, ArrowSpawnPoint.position, Quaternion.LookRotation(shootDirection));

            ArrowProjectile projectile = arrow.GetComponent<ArrowProjectile>();
            if (projectile != null)
            {
                projectile.OwnerRoot = gameObject;

                if (_playerAbilities != null)
                {
                    projectile.Damage *= _playerAbilities.CurrentDamageMultiplier;
                }
            }

            Rigidbody rb = arrow.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.AddForce(shootDirection * ArrowLaunchForce, ForceMode.Impulse);
            }
        }

        private void HandleComboCombat()
        {
            if (_comboStep > 0)
            {
                _comboTimer -= Time.deltaTime;
                if (_comboTimer <= 0.0f)
                {
                    _comboStep = 0;
                    _isAttacking = false;
                    AnimEvent_DisableWeaponHitbox();
                    if (_hasAnimator) _animator.SetInteger(_animIDComboIndex, 0);
                }
            }

            if (_isAttacking)
            {
                _attackDurationTimer -= Time.deltaTime;
                if (_attackDurationTimer <= 0.0f)
                {
                    _isAttacking = false;
                    AnimEvent_DisableWeaponHitbox();
                }
            }

            if (_hasBufferedAttack)
            {
                _bufferTimer -= Time.deltaTime;
                if (_bufferTimer <= 0f) _hasBufferedAttack = false;
            }

            if (_input == null || !Grounded || _isRolling || IsBlocking || _isHardLanding || CurrentWeapon == 3 || PlayerIsAiming || IsWeaponWheelOpen || Time.unscaledTime < _wheelCloseIgnoreInputUntil) return;

            bool attackClicked = false;
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) attackClicked = true;
#else
            if (Input.GetMouseButtonDown(0)) attackClicked = true;
#endif

            if (attackClicked)
            {
                _hasBufferedAttack = true;
                _bufferTimer = InputBufferTime;
            }

            if (_hasBufferedAttack && (!_isAttacking || _attackDurationTimer <= 0.25f))
            {
                if (_playerHealth != null && !_playerHealth.CanPerformStaminaAction)
                {
                    _hasBufferedAttack = false;
                    return;
                }

                int maxComboHits = (CurrentWeapon == 2) ? 2 : 3;

                if (_comboStep >= maxComboHits)
                {
                    if (_isAttacking) return;
                    _comboStep = 0;
                }

                _comboStep++;
                _hasBufferedAttack = false;

                bool isFinisher = (_comboStep == maxComboHits);

                if (_playerHealth != null)
                {
                    float attackCost = _playerHealth.GetMeleeAttackCost(CurrentWeapon, isFinisher);
                    _playerHealth.ConsumeStamina(attackCost);
                }

                float attackDuration = isFinisher ? 0.85f : 0.45f;
                float resetWindow = isFinisher ? 1.0f : ComboResetWindow;

                _comboTimer = resetWindow;
                _isAttacking = true;
                _attackDurationTimer = attackDuration;

                if (_isCrouching)
                {
                    _isCrouching = false;
                    if (_hasAnimator) _animator.SetBool(_animIDIsCrouching, false);
                }

                if (_hasAnimator)
                {
                    _animator.SetInteger(_animIDComboIndex, _comboStep);
                    _animator.ResetTrigger(_animIDAttack);
                    _animator.SetTrigger(_animIDAttack);
                }
            }
        }

        private void HandleActionInputs()
        {
            if (_input == null || _isHardLanding) return;

            if (_isRolling)
            {
                _rollTimer -= Time.deltaTime;
                if (_rollTimer <= 0f)
                {
                    _isRolling = false;
                    _jumpTimeoutDelta = JumpTimeout;
                }
            }

            if (IsWeaponWheelOpen) return;

            bool rollPressed = false;
            bool crouchPressed = false;

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                rollPressed = Keyboard.current.qKey.wasPressedThisFrame;
                crouchPressed = Keyboard.current.cKey.wasPressedThisFrame;
            }
#else
            rollPressed = Input.GetKeyDown(KeyCode.Q);
            crouchPressed = Input.GetKeyDown(KeyCode.C);
#endif

            bool isBowAimingActive = (CurrentWeapon == 3 && PlayerIsAiming);
            bool canRollStamina = _playerHealth == null || _playerHealth.CanPerformStaminaAction;

            if (rollPressed && Grounded && !_isRolling && !isBowAimingActive && canRollStamina)
            {
                if (_playerHealth != null)
                {
                    _playerHealth.ConsumeStamina(_playerHealth.RollCost);
                }

                _isRolling = true;
                _rollTimer = RollDuration;

                AnimEvent_DisableWeaponHitbox();

                _isAttacking = false;
                _attackDurationTimer = 0.0f;
                _comboStep = 0;
                _comboTimer = 0.0f;
                _hasBufferedAttack = false;
                IsBlocking = false;
                PlayerIsAiming = false;

                if (_isCrouching)
                {
                    _isCrouching = false;
                    if (_hasAnimator) _animator.SetBool(_animIDIsCrouching, false);
                }

                Vector3 rollInput = new Vector3(_input.move.x, 0.0f, _input.move.y).normalized;
                if (rollInput != Vector3.zero)
                {
                    float cameraYaw = _mainCamera != null ? _mainCamera.transform.eulerAngles.y : transform.eulerAngles.y;
                    _targetRotation = Mathf.Atan2(rollInput.x, rollInput.z) * Mathf.Rad2Deg + cameraYaw;
                }
                else
                {
                    _targetRotation = transform.eulerAngles.y;
                }

                transform.rotation = Quaternion.Euler(0.0f, _targetRotation, 0.0f);

                if (_hasAnimator)
                {
                    _animator.SetBool(_animIDIsBlocking, false);
                    _animator.SetBool(_animIDIsAiming, false);
                    _animator.SetInteger(_animIDComboIndex, 0);
                    _animator.ResetTrigger(_animIDAttack);

                    int meleeLayer = _animator.GetLayerIndex(MeleeLayerName);
                    if (meleeLayer != -1 && !string.IsNullOrEmpty(MeleeEmptyStateName))
                    {
                        _animator.CrossFadeInFixedTime(MeleeEmptyStateName, 0.05f, meleeLayer);
                    }

                    _animator.ResetTrigger(_animIDRoll);
                    _animator.SetTrigger(_animIDRoll);
                }
            }

            if (crouchPressed && Grounded && !_isRolling && !IsBlocking && !_isAttacking && !isBowAimingActive)
            {
                _isCrouching = !_isCrouching;
                if (_hasAnimator) _animator.SetBool(_animIDIsCrouching, _isCrouching);
            }
        }

        private void AdjustColliderHeight()
        {
            if (_controller == null) return;

            float targetHeight = (_isCrouching || _isRolling) && !IsBlocking ? CrouchHeight : NormalHeight;
            float currentHeight = _controller.height;

            if (Mathf.Abs(currentHeight - targetHeight) > 0.005f)
            {
                _controller.height = Mathf.Lerp(currentHeight, targetHeight, Time.deltaTime * 10f);
            }
            else if (currentHeight != targetHeight)
            {
                _controller.height = targetHeight;
            }

            float targetCenterY = (_controller.height / 2f) + _controller.skinWidth;
            if (Mathf.Abs(_controller.center.y - targetCenterY) > 0.001f)
            {
                _controller.center = new Vector3(0f, targetCenterY, 0f);
            }
        }

        private void GroundedCheck()
        {
            Vector3 spherePosition = new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z);
            Grounded = Physics.CheckSphere(spherePosition, GroundedRadius, GroundLayers, QueryTriggerInteraction.Ignore);

            Ray ray = new Ray(transform.position + Vector3.up * 0.2f, Vector3.down);
            if (Physics.Raycast(ray, out RaycastHit hit, 30f, GroundLayers, QueryTriggerInteraction.Ignore))
            {
                GroundDistance = Mathf.Max(0f, hit.distance - 0.2f);
            }
            else
            {
                GroundDistance = 30f;
            }

            if (_hasAnimator)
            {
                _animator.SetBool(_animIDIsGrounded, Grounded);
                _animator.SetFloat(_animIDGroundDistance, GroundDistance);
            }
        }

        private void JumpAndGravity()
        {
            if (Grounded)
            {
                _fallTimeoutDelta = FallTimeout;

                if (_verticalVelocity < 0.0f)
                {
                    if (_verticalVelocity < -2.5f)
                    {
                        if (_hasAnimator) _animator.SetFloat(_animIDImpactVelocity, _verticalVelocity);
                    }

                    if (_verticalVelocity <= HardLandingThreshold)
                    {
                        _isHardLanding = true;
                        _hardLandTimer = HardLandingLockDuration;
                        _isAttacking = false;
                        _comboStep = 0;
                        AnimEvent_DisableWeaponHitbox();

                        if (_hasAnimator)
                        {
                            _animator.ResetTrigger(_animIDLandHard);
                            _animator.SetTrigger(_animIDLandHard);
                        }
                    }

                    _verticalVelocity = -2f;
                }

                bool canJumpStamina = _playerHealth == null || _playerHealth.CanPerformStaminaAction;

                if (_input != null && _input.jump && _jumpTimeoutDelta <= 0.0f && !_isRolling && !_isCrouching && !_isAttacking && !IsBlocking && !PlayerIsAiming && !_isHardLanding && !IsWeaponWheelOpen)
                {
                    if (!canJumpStamina)
                    {
                        _input.jump = false;
                    }
                    else
                    {
                        if (_playerHealth != null)
                        {
                            _playerHealth.ConsumeStamina(_playerHealth.JumpCost);
                        }

                        float currentHorizontalSpeed = new Vector3(_controller.velocity.x, 0.0f, _controller.velocity.z).magnitude;
                        float takeoffValue = currentHorizontalSpeed > 0.1f ? 1f : 0f;

                        if (_hasAnimator)
                        {
                            _animator.SetFloat(_animIDTakeoffMomentum, takeoffValue);
                            _animator.SetBool(_animIDIsGrounded, false);
                            _animator.SetTrigger(_animIDJump);
                        }

                        _verticalVelocity = Mathf.Sqrt(JumpHeight * -2f * Gravity);
                        Grounded = false;
                        _input.jump = false;
                    }
                }

                if (_jumpTimeoutDelta >= 0.0f) _jumpTimeoutDelta -= Time.deltaTime;
            }
            else
            {
                _jumpTimeoutDelta = JumpTimeout;
                if (_fallTimeoutDelta >= 0.0f) _fallTimeoutDelta -= Time.deltaTime;
                else if (_hasAnimator) _animator.SetBool(_animIDIsGrounded, false);

                if (_input != null) _input.jump = false;
            }

            if (_verticalVelocity > -_terminalVelocity)
            {
                _verticalVelocity += Gravity * Time.deltaTime;
            }

            if (_hasAnimator)
            {
                _animator.SetFloat(_animIDVerticalVelocity, _verticalVelocity);
            }
        }

        public void HandleDeath()
        {
            if (_isDead) return;
            _isDead = true;

            Debug.Log("HandleDeath() fired - triggering Die animation.");
            AnimEvent_DisableWeaponHitbox();

            _isAttacking = false;
            _attackDurationTimer = 0f;
            _comboStep = 0;
            _comboTimer = 0f;
            _hasBufferedAttack = false;
            _isRolling = false;
            _isCrouching = false;
            IsBlocking = false;
            PlayerIsAiming = false;
            IsStrafing = false;

            if (AimCamera != null) AimCamera.Priority.Value = NormalCameraPriority - 1;
            if (NockedArrowMesh != null) NockedArrowMesh.SetActive(false);
            if (CrosshairUI != null) CrosshairUI.SetActive(false);

            if (_hasAnimator)
            {
                _animator.SetBool(_animIDIsBlocking, false);
                _animator.SetBool(_animIDIsAiming, false);
                _animator.SetBool(_animIDIsCrouching, false);
                _animator.SetFloat(_animIDInputMagnitude, 0f);
                _animator.SetFloat(_animIDForwardSpeed, 0f);
                _animator.SetInteger(_animIDComboIndex, 0);
                _animator.ResetTrigger(_animIDAttack);
                _animator.ResetTrigger(_animIDRoll);
                _animator.ResetTrigger(_animIDJump);

                // Clear the upper-body melee layer so an active swing doesn't override the death clip
                int meleeLayer = _animator.GetLayerIndex(MeleeLayerName);
                if (meleeLayer != -1 && !string.IsNullOrEmpty(MeleeEmptyStateName))
                {
                    _animator.CrossFadeInFixedTime(MeleeEmptyStateName, 0.1f, meleeLayer);
                }

                _animator.SetBool(_animIDIsDead, true);
                _animator.ResetTrigger(_animIDDie);
                _animator.SetTrigger(_animIDDie);
            }
        }

        public void Revive()
        {
            _isDead = false;
            if (_hasAnimator)
            {
                _animator.SetBool(_animIDIsDead, false);
                _animator.Play("Idle Walk Run Blend", 0, 0f); // Change if your Base Layer locomotion state has a different name
            }
        }

        private void CameraRotation()
        {
            if (CinemachineCameraTarget == null || _input == null) return;

            if (_input.look.sqrMagnitude >= _threshold && !LockCameraPosition && !IsWeaponWheelOpen)
            {
                _cinemachineTargetYaw += _input.look.x;
                _cinemachineTargetPitch += _input.look.y;
            }

            _cinemachineTargetYaw = ClampAngle(_cinemachineTargetYaw, float.MinValue, float.MaxValue);
            _cinemachineTargetPitch = ClampAngle(_cinemachineTargetPitch, BottomClamp, TopClamp);

            CinemachineCameraTarget.transform.rotation = Quaternion.Euler(
                _cinemachineTargetPitch + CameraAngleOverride,
                _cinemachineTargetYaw,
                0.0f
            );
        }

        private void Move()
        {
            if (_input == null || _controller == null) return;

            if (_isAttacking && Grounded && !_isRolling)
            {
                if (_mainCamera != null && !_isHardLanding)
                {
                    float targetYaw = _mainCamera.transform.eulerAngles.y;
                    float smoothRotation = Mathf.SmoothDampAngle(
                        transform.eulerAngles.y,
                        targetYaw,
                        ref _rotationVelocity,
                        AttackRotationSmoothTime
                    );
                    transform.rotation = Quaternion.Euler(0.0f, smoothRotation, 0.0f);
                    _targetRotation = targetYaw;
                }

                if (_hasAnimator)
                {
                    _animationBlend = Mathf.Lerp(_animationBlend, 0f, Time.deltaTime * (1.0f / AnimationDampTime));
                    _animator.SetFloat(_animIDInputMagnitude, _animationBlend);
                    _animator.SetFloat(_animIDForwardSpeed, 0f);
                }

                // Fallback gravity if Animator is on a child object and OnAnimatorMove isn't firing here
                if (_animator == null || _animator.gameObject != gameObject)
                {
                    _controller.Move(new Vector3(0.0f, _verticalVelocity, 0.0f) * Time.deltaTime);
                }
                return;
            }

            bool canSprint = _input.sprint && !IsStrafing && (_playerHealth == null || _playerHealth.CanSprint);

            float targetSpeed = MoveSpeed;

            if (_isHardLanding) targetSpeed = 0.0f;
            else if (_isCrouching) targetSpeed = CrouchSpeed;
            else if (IsBlocking) targetSpeed = _isCrouching ? CrouchSpeed * 0.7f : MoveSpeed * 0.8f;
            else if (PlayerIsAiming) targetSpeed = MoveSpeed * 0.75f;
            else if (canSprint) targetSpeed = SprintSpeed;

            if (_isRolling) targetSpeed = RollSpeed;
            if (_input.move == Vector2.zero && !_isRolling && Grounded) targetSpeed = 0.0f;

            float currentHorizontalSpeed = new Vector3(_controller.velocity.x, 0.0f, _controller.velocity.z).magnitude;
            float speedOffset = 0.1f;
            float inputMagnitude = _input.analogMovement ? _input.move.magnitude : 1f;

            if (_isRolling) inputMagnitude = 1f;

            if (currentHorizontalSpeed < targetSpeed - speedOffset || currentHorizontalSpeed > targetSpeed + speedOffset)
            {
                float currentSpeedChangeRate = Grounded ? SpeedChangeRate : 0.5f;
                _speed = Mathf.Lerp(currentHorizontalSpeed, targetSpeed * inputMagnitude, Time.deltaTime * currentSpeedChangeRate);
                _speed = Mathf.Round(_speed * 1000f) / 1000f;
            }
            else
            {
                _speed = targetSpeed;
            }

            Vector3 inputDirection = new Vector3(_input.move.x, 0.0f, _input.move.y).normalized;

            if (_isRolling && inputDirection == Vector3.zero)
            {
                inputDirection = Vector3.forward;
            }

            if (!_isHardLanding)
            {
                if (_isRolling)
                {
                    transform.rotation = Quaternion.Euler(0.0f, _targetRotation, 0.0f);
                }
                else if (IsStrafing && !IsBlocking)
                {
                    float targetYaw = _mainCamera != null ? _mainCamera.transform.eulerAngles.y : transform.eulerAngles.y;
                    float smoothRotation = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetYaw, ref _rotationVelocity, 0.04f);
                    transform.rotation = Quaternion.Euler(0.0f, smoothRotation, 0.0f);
                    _targetRotation = targetYaw;
                }
                else if (_input.move != Vector2.zero)
                {
                    float cameraYaw = _mainCamera != null ? _mainCamera.transform.eulerAngles.y : 0.0f;
                    _targetRotation = Mathf.Atan2(inputDirection.x, inputDirection.z) * Mathf.Rad2Deg + cameraYaw;
                    float rotation = Mathf.SmoothDampAngle(transform.eulerAngles.y, _targetRotation, ref _rotationVelocity, RotationSmoothTime);
                    transform.rotation = Quaternion.Euler(0.0f, rotation, 0.0f);
                }
            }

            Vector3 movementDirection = Vector3.zero;

            if (IsStrafing && !IsBlocking && !_isRolling)
            {
                Vector3 forward = _mainCamera != null ? _mainCamera.transform.forward : transform.forward;
                Vector3 right = _mainCamera != null ? _mainCamera.transform.right : transform.right;
                forward.y = 0.0f;
                right.y = 0.0f;
                forward.Normalize();
                right.Normalize();
                movementDirection = (forward * _input.move.y + right * _input.move.x).normalized;
            }
            else
            {
                if (!Grounded && _input.move == Vector2.zero)
                {
                    movementDirection = transform.forward;
                }
                else
                {
                    movementDirection = Quaternion.Euler(0.0f, _targetRotation, 0.0f) * Vector3.forward;
                }
            }

            _controller.Move(movementDirection.normalized * (_speed * Time.deltaTime) + new Vector3(0.0f, _verticalVelocity, 0.0f) * Time.deltaTime);

            if (_hasAnimator)
            {
                float normalizedMagnitude = 0f;
                if (_speed > 0.01f)
                {
                    normalizedMagnitude = canSprint ? 1.5f : Mathf.Lerp(0.5f, 1.0f, _speed / MoveSpeed);
                }

                float targetBlendValue = normalizedMagnitude * inputMagnitude;
                if ((_input.move == Vector2.zero && Grounded) || _isHardLanding) targetBlendValue = 0f;

                _animationBlend = Mathf.Lerp(_animationBlend, targetBlendValue, Time.deltaTime * (1.0f / AnimationDampTime));

                if (Grounded)
                {
                    _animator.SetFloat(_animIDInputMagnitude, _animationBlend);
                    _animator.SetFloat(_animIDLandingMomentum, _landingMomentumCache);
                }

                if (!Grounded && _verticalVelocity > 0f)
                {
                    _landingMomentumCache = _animationBlend;
                }

                _animator.SetFloat(_animIDInputHorizontal, _input.move.x, AnimationDampTime, Time.deltaTime);
                _animator.SetFloat(_animIDInputVertical, _input.move.y, AnimationDampTime, Time.deltaTime);

                bool shouldStrafeMotion = IsStrafing && (_input.move.sqrMagnitude > 0.01f);
                _animator.SetBool(_animIDIsStrafing, shouldStrafeMotion);

                _animator.SetFloat(_animIDForwardSpeed, _speed);
            }
        }

        private void OnAnimatorMove()
        {
            if (_hasAnimator && Grounded)
            {
                if (_isAttacking && !_isRolling)
                {
                    Vector3 deltaPosition = _animator.deltaPosition;
                    deltaPosition.y = _verticalVelocity * Time.deltaTime;
                    _controller.Move(deltaPosition);
                }
            }
        }

        // Called by Animation Event at the start of active melee swing frames
        public void AnimEvent_EnableWeaponHitbox()
        {
            if (_isRolling || IsBlocking || _isHardLanding || !_isAttacking) return;

            int maxComboHits = (CurrentWeapon == 2) ? 2 : 3;
            float comboMultiplier = (_comboStep == maxComboHits) ? FinisherDamageMultiplier : 1.0f;
            float aetherMultiplier = _playerAbilities != null ? _playerAbilities.CurrentDamageMultiplier : 1f;
            float multiplier = comboMultiplier * aetherMultiplier;

            if (CurrentWeapon == 1 && SwordHitbox != null)
            {
                SwordHitbox.EnableHitbox(multiplier);
            }
            else if (CurrentWeapon == 2 && HammerHitbox != null)
            {
                HammerHitbox.EnableHitbox(multiplier);
            }
        }

        // Called by Animation Event at the end of active melee swing frames (and as a safety reset)
        public void AnimEvent_DisableWeaponHitbox()
        {
            if (SwordHitbox != null) SwordHitbox.DisableHitbox();
            if (HammerHitbox != null) HammerHitbox.DisableHitbox();
        }

        private static float ClampAngle(float lfAngle, float lfMin, float lfMax)
        {
            if (lfAngle < -360f) lfAngle += 360f;
            if (lfAngle > 360f) lfAngle -= 360f;
            return Mathf.Clamp(lfAngle, lfMin, lfMax);
        }

        private void OnFootstep(AnimationEvent animationEvent) { }
        private void OnLand(AnimationEvent animationEvent) { }
    }
}