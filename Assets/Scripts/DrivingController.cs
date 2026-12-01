using System.Collections.Generic;
using Oculus.Interaction;
using Oculus.Interaction.Grab;
using Oculus.Interaction.GrabAPI;
using Oculus.Interaction.HandGrab;
using Oculus.Interaction.Locomotion;
using Oculus.Interaction.Surfaces;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(10000)]
public class DrivingController : MonoBehaviour
{
    [SerializeField] private float forwardSpeed = 5f;

    [SerializeField]
    [Tooltip("Top speed reached while intoxicated, after the ramp duration.")]
    private float intoxicatedMaxSpeed = 12f;

    [SerializeField]
    [Tooltip("Seconds after a PartyScene return before the car reaches its intoxicated top speed.")]
    private float intoxicatedRampDuration = 90f;

    [SerializeField]
    [Tooltip("Turn-speed multiplier reached at full intoxication.")]
    private float intoxicatedTurnSensitivity = 1.6f;

    [SerializeField] private float maxSteerAngle = 90f;
    [SerializeField] private float turnSpeed = 60f;

    [SerializeField]
    [Tooltip("How quickly the car's steering eases toward the wheel angle. Lower is heavier.")]
    private float steerSmoothing = 10f;

    [SerializeField] private float steerSign = 1f;

    [SerializeField]
    [Tooltip("Degrees per second the steering wheel recenters when released.")]
    private float steeringWheelReturnSpeed = 240f;

    [SerializeField]
    [Tooltip("Degrees per second the steering wheel recenters when released while fully intoxicated.")]
    private float intoxicatedSteeringWheelReturnSpeed = 90f;
    [SerializeField] private bool lockPlayerLocomotion = true;

    [Header("Impact Response")]
    [SerializeField]
    [Tooltip("Fraction of forward speed retained immediately after hitting an obstacle.")]
    [Range(0f, 1f)]
    private float impactSlowScale = 0.25f;

    [SerializeField]
    [Tooltip("Seconds over which forward speed recovers after an impact.")]
    private float impactRecoveryDuration = 1.2f;

    [SerializeField]
    [Tooltip("Pushback speed applied along the impact direction, in meters per second.")]
    private float impactBounceSpeed = 2.5f;

    [SerializeField]
    [Tooltip("Seconds the pushback takes to fade out.")]
    private float impactBounceDuration = 0.2f;

    [SerializeField]
    [Tooltip("Minimum seconds between impact reactions so the car doesn't bounce every frame.")]
    private float impactCooldown = 0.4f;

    public UnityEvent onCrash = new UnityEvent();

    private bool crashed;
    private bool wasBlocked;
    private float smoothedSteer;
    private float impactRecoveryTimer;
    private float impactBounceTimer;
    private float impactCooldownTimer;
    private Vector3 impactBounceVelocity;
    private float baseForwardSpeed;
    private bool intoxicated;
    private float intoxicatedElapsed;
    private readonly List<GameObject> hiddenCrashPanels = new List<GameObject>();
    private SteeringWheelTransformer steeringWheel;
    private OVRCameraRig cameraRig;
    private CapsuleCollider playerCapsule;
    private Transform interactionRig;
    private BoxCollider carCollider;
    private Material nightSkybox;
    private Vector3 manualLastDirection;
    private float manualAngle;
    private bool manualActive;
    private OVRInput.Controller manualController;

    private void Awake()
    {
        baseForwardSpeed = forwardSpeed;
        LockPlayerLocomotion();
        DisableTunnelingEffects();
        SetUpCameraAlignment();
        SetUpCarCollision();
        HideCrashPanelsAtStart();

        Transform wheel = FindSteeringWheel();
        if (wheel != null)
        {
            SetUpSteeringWheel(wheel);
        }
        else
        {
            Debug.LogError("[DrivingController] No child named 'SteeringWheel' was found under Car.", this);
        }
    }

    private void Start()
    {
        LockPlayerLocomotion();
        GameAudio.SetCarAudio(intoxicated);
    }

    private void LateUpdate()
    {
        if (cameraRig == null || cameraRig.centerEyeAnchor == null || playerCapsule == null)
        {
            return;
        }

        float capsuleTop = playerCapsule.bounds.max.y;
        float cameraY = cameraRig.centerEyeAnchor.position.y;
        float delta = cameraY - capsuleTop;

        if (Mathf.Abs(delta) < 0.001f)
        {
            return;
        }

        Transform rigRoot = cameraRig.transform;
        rigRoot.position -= Vector3.up * delta;

        if (interactionRig != null && interactionRig != rigRoot)
        {
            interactionRig.position += Vector3.up * delta;
        }
        else
        {
            playerCapsule.transform.position += Vector3.up * delta;
        }
    }

    private void SetUpCameraAlignment()
    {
        cameraRig = UnityEngine.Object.FindAnyObjectByType<OVRCameraRig>(FindObjectsInactive.Include);

        Oculus.Interaction.Locomotion.CharacterController locomotor =
            UnityEngine.Object.FindAnyObjectByType<Oculus.Interaction.Locomotion.CharacterController>(
                FindObjectsInactive.Include);

        if (locomotor != null)
        {
            playerCapsule = locomotor.GetComponent<CapsuleCollider>();
            if (playerCapsule == null)
            {
                playerCapsule = locomotor.GetComponentInChildren<CapsuleCollider>();
            }
        }

        if (playerCapsule == null)
        {
            CapsuleCollider[] capsules =
                UnityEngine.Object.FindObjectsByType<CapsuleCollider>(FindObjectsInactive.Include);

            foreach (CapsuleCollider capsule in capsules)
            {
                if (capsule.gameObject.name.Contains("PlayerController"))
                {
                    playerCapsule = capsule;
                    break;
                }
            }

            if (playerCapsule == null && capsules.Length > 0)
            {
                playerCapsule = capsules[0];
            }
        }

        if (playerCapsule == null || cameraRig == null)
        {
            return;
        }

        Transform candidate = playerCapsule.transform;
        while (candidate.parent != null && candidate.parent != cameraRig.transform)
        {
            candidate = candidate.parent;
        }

        interactionRig = candidate.parent == cameraRig.transform ? candidate : null;
    }

    private void SetUpCarCollision()
    {
        carCollider = GetComponent<BoxCollider>();
        if (carCollider != null)
        {
            return;
        }

        BoxCollider best = null;
        float bestVolume = 0f;

        foreach (BoxCollider candidate in GetComponentsInChildren<BoxCollider>(true))
        {
            if (cameraRig != null && candidate.transform.IsChildOf(cameraRig.transform))
            {
                continue;
            }

            if (IsUnderSteeringWheel(candidate.transform))
            {
                continue;
            }

            Vector3 size = candidate.size;
            float volume = Mathf.Abs(size.x * size.y * size.z);
            if (volume > bestVolume)
            {
                best = candidate;
                bestVolume = volume;
            }
        }

        carCollider = best;
        if (carCollider == null)
        {
            CreateFallbackCarCollider();
        }
    }

    private void CreateFallbackCarCollider()
    {
        bool hasBounds = false;
        Bounds bounds = new Bounds();

        foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
        {
            if (cameraRig != null && renderer.transform.IsChildOf(cameraRig.transform))
            {
                continue;
            }

            if (IsUnderSteeringWheel(renderer.transform))
            {
                continue;
            }

            if (!hasBounds)
            {
                bounds = renderer.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        if (!hasBounds)
        {
            return;
        }

        carCollider = gameObject.AddComponent<BoxCollider>();
        carCollider.center = transform.InverseTransformPoint(bounds.center);

        Vector3 localSize = transform.InverseTransformVector(bounds.size);
        carCollider.size = new Vector3(
            Mathf.Abs(localSize.x),
            Mathf.Abs(localSize.y),
            Mathf.Abs(localSize.z));
    }

    private void HideCrashPanelsAtStart()
    {
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            foreach (Transform candidate in root.GetComponentsInChildren<Transform>(true))
            {
                if (candidate.GetComponentInParent<CrashScreen>(true) != null)
                {
                    continue;
                }

                if (candidate.GetComponentInParent<Canvas>(true) == null)
                {
                    continue;
                }

                string name = candidate.name.ToLowerInvariant();

                if (name.Contains("crash")
                    || name.Contains("game over")
                    || name.Contains("gameover")
                    || name.Contains("wreck"))
                {
                    HidePanel(candidate.gameObject);
                }
            }

            foreach (Image image in root.GetComponentsInChildren<Image>(true))
            {
                if (image.GetComponentInParent<CrashScreen>(true) != null)
                {
                    continue;
                }

                if (!image.isActiveAndEnabled || !IsGrey(image.color))
                {
                    continue;
                }

                Canvas canvas = image.GetComponentInParent<Canvas>();
                HidePanel(canvas != null ? canvas.gameObject : image.gameObject);
            }
        }
    }

    private void HidePanel(GameObject panel)
    {
        if (panel == null || !panel.activeInHierarchy)
        {
            return;
        }

        panel.SetActive(false);

        if (!hiddenCrashPanels.Contains(panel))
        {
            hiddenCrashPanels.Add(panel);
        }
    }

    private static bool IsGrey(Color color)
    {
        return color.a > 0.05f
            && color.r > 0.02f
            && color.r < 0.98f
            && Mathf.Abs(color.r - color.g) < 0.08f
            && Mathf.Abs(color.g - color.b) < 0.08f;
    }

    private void Update()
    {
        if (crashed)
        {
            return;
        }

        impactCooldownTimer = Mathf.Max(0f, impactCooldownTimer - Time.deltaTime);

        float intoxicationRamp = 0f;

        if (intoxicated)
        {
            intoxicatedElapsed += Time.deltaTime;
            intoxicationRamp = intoxicatedRampDuration > 0.01f
                ? Mathf.Clamp01(intoxicatedElapsed / intoxicatedRampDuration)
                : 1f;

            forwardSpeed = Mathf.Lerp(
                baseForwardSpeed,
                Mathf.Max(baseForwardSpeed, intoxicatedMaxSpeed),
                intoxicationRamp);
        }

        if (steeringWheel != null)
        {
            steeringWheel.ReturnSpeed = Mathf.Lerp(
                steeringWheelReturnSpeed,
                intoxicatedSteeringWheelReturnSpeed,
                intoxicationRamp);
        }

        UpdateManualSteering();

        float targetSteer = 0f;

        if (steeringWheel != null)
        {
            float angle = steeringWheel.Angle;
            angle = Mathf.Clamp(angle, -maxSteerAngle, maxSteerAngle);
            targetSteer = angle / Mathf.Max(maxSteerAngle, 1f);
        }

        float steerBlend = steerSmoothing > 0.0001f
            ? 1f - Mathf.Exp(-steerSmoothing * Time.deltaTime)
            : 1f;
        smoothedSteer = Mathf.Lerp(smoothedSteer, targetSteer, steerBlend);

        float turnSensitivity = Mathf.Lerp(
            1f,
            Mathf.Max(1f, intoxicatedTurnSensitivity),
            intoxicationRamp);

        float yawDelta = smoothedSteer * steerSign * turnSpeed * turnSensitivity * Time.deltaTime;
        float speedFactor = GetImpactSpeedFactor();
        Vector3 forwardDelta = transform.forward * (forwardSpeed * speedFactor * Time.deltaTime);
        MoveCar(yawDelta, forwardDelta);
        ApplyImpactBounce();
    }

    private void MoveCar(float yawDelta, Vector3 forwardDelta)
    {
        if (carCollider == null)
        {
            transform.Rotate(Vector3.up, yawDelta, Space.Self);
            transform.position += forwardDelta;
            return;
        }

        if (Mathf.Abs(yawDelta) > 0.0001f)
        {
            Vector3 center = carCollider.transform.TransformPoint(carCollider.center);
            Vector3 halfExtents = GetCarHalfExtents();
            Quaternion targetRotation = carCollider.transform.rotation
                * Quaternion.AngleAxis(yawDelta, Vector3.up);

            if (!OverlapsObstacle(center, halfExtents, targetRotation))
            {
                transform.Rotate(Vector3.up, yawDelta, Space.Self);
            }
        }

        float distance = forwardDelta.magnitude;
        if (distance <= 0.0001f)
        {
            return;
        }

        Vector3 castCenter = carCollider.transform.TransformPoint(carCollider.center);
        Quaternion castRotation = carCollider.transform.rotation;
        Vector3 direction = forwardDelta / distance;
        const float skin = 0.05f;

        RaycastHit[] hits = Physics.BoxCastAll(
            castCenter,
            GetCarHalfExtents(),
            direction,
            castRotation,
            distance + skin,
            ~0,
            QueryTriggerInteraction.Collide);

        float allowedDistance = distance;
        Collider crashCollider = null;

        foreach (RaycastHit hit in hits)
        {
            if (IsIgnoredCollider(hit.collider))
            {
                continue;
            }

            if (!hit.collider.isTrigger && hit.distance < allowedDistance)
            {
                allowedDistance = Mathf.Max(0f, hit.distance - skin);
            }

            if (crashCollider == null && intoxicated && HasTag(hit.collider.transform, "Crash"))
            {
                crashCollider = hit.collider;
            }
        }

        transform.position += direction * allowedDistance;

        bool blocked = allowedDistance < distance - 0.0001f;

        if (blocked && !wasBlocked && crashCollider == null)
        {
            float strength = distance > 0.0001f
                ? 1f - Mathf.Clamp01(allowedDistance / distance)
                : 1f;
            TriggerImpact(direction, strength);
        }

        wasBlocked = blocked;

        if (crashCollider == null && intoxicated)
        {
            crashCollider = FindCrashOverlap(castCenter + direction * allowedDistance, castRotation);
        }

        if (crashCollider != null)
        {
            Debug.LogWarning(
                $"[Crash] Car hit '{crashCollider.name}' under '{crashCollider.transform.root.name}'.",
                crashCollider);
            TriggerCrash();
        }
    }

    private float GetImpactSpeedFactor()
    {
        if (impactRecoveryTimer <= 0f)
        {
            return 1f;
        }

        impactRecoveryTimer = Mathf.Max(0f, impactRecoveryTimer - Time.deltaTime);
        float progress = 1f - Mathf.Clamp01(
            impactRecoveryTimer / Mathf.Max(impactRecoveryDuration, 0.0001f));

        return Mathf.Lerp(impactSlowScale, 1f, progress);
    }

    private void ApplyImpactBounce()
    {
        if (impactBounceTimer <= 0f)
        {
            return;
        }

        impactBounceTimer = Mathf.Max(0f, impactBounceTimer - Time.deltaTime);
        float fade = Mathf.Clamp01(
            impactBounceTimer / Mathf.Max(impactBounceDuration, 0.0001f));

        transform.position += impactBounceVelocity * fade * Time.deltaTime;
    }

    private void TriggerImpact(Vector3 direction, float strength)
    {
        if (impactCooldownTimer > 0f)
        {
            return;
        }

        impactCooldownTimer = impactCooldown;
        impactRecoveryTimer = impactRecoveryDuration;
        impactBounceTimer = impactBounceDuration;

        float scale = Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(strength));
        impactBounceVelocity = -direction.normalized * (impactBounceSpeed * scale);
    }

    private Collider FindCrashOverlap(Vector3 center, Quaternion rotation)
    {
        Collider[] overlaps = Physics.OverlapBox(
            center,
            GetCarHalfExtents(),
            rotation,
            ~0,
            QueryTriggerInteraction.Collide);

        foreach (Collider overlap in overlaps)
        {
            if (IsIgnoredCollider(overlap))
            {
                continue;
            }

            if (HasTag(overlap.transform, "Crash"))
            {
                return overlap;
            }
        }

        return null;
    }

    private bool OverlapsObstacle(Vector3 center, Vector3 halfExtents, Quaternion rotation)
    {
        Collider[] overlaps = Physics.OverlapBox(
            center,
            halfExtents,
            rotation,
            ~0,
            QueryTriggerInteraction.Ignore);

        foreach (Collider overlap in overlaps)
        {
            if (IsIgnoredCollider(overlap))
            {
                continue;
            }

            return true;
        }

        return false;
    }

    public void EnableIntoxicatedSpeedRamp()
    {
        baseForwardSpeed = forwardSpeed;
        intoxicatedElapsed = 0f;
        intoxicated = true;
        ApplyNightLighting();
        GameAudio.SetCarAudio(true);
    }

    private void ApplyNightLighting()
    {
        if (nightSkybox != null)
        {
            return;
        }

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.07f, 0.09f, 0.16f);
        RenderSettings.ambientEquatorColor = new Color(0.03f, 0.04f, 0.07f);
        RenderSettings.ambientGroundColor = new Color(0.01f, 0.012f, 0.02f);
        RenderSettings.ambientIntensity = 1f;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.01f, 0.015f, 0.035f);
        RenderSettings.fogDensity = 0.006f;

        if (RenderSettings.skybox != null)
        {
            nightSkybox = new Material(RenderSettings.skybox);
            nightSkybox.SetFloat("_SunDisk", 0f);
            nightSkybox.SetFloat("_SunSize", 0.02f);
            nightSkybox.SetFloat("_AtmosphereThickness", 0.35f);
            nightSkybox.SetColor("_SkyTint", new Color(0.02f, 0.025f, 0.06f));
            nightSkybox.SetColor("_GroundColor", new Color(0.01f, 0.012f, 0.02f));
            nightSkybox.SetFloat("_Exposure", 0.18f);
            RenderSettings.skybox = nightSkybox;
        }

        foreach (Light sceneLight in FindObjectsByType<Light>(FindObjectsInactive.Include))
        {
            if (sceneLight.type != LightType.Directional)
            {
                continue;
            }

            sceneLight.color = new Color(0.55f, 0.65f, 1f);
            sceneLight.intensity = 0.3f;
            sceneLight.transform.rotation = Quaternion.Euler(30f, -150f, 0f);
        }

        DynamicGI.UpdateEnvironment();
    }

    private void OnDestroy()
    {
        GameAudio.StopCarAudio();

        if (nightSkybox != null)
        {
            Destroy(nightSkybox);
        }
    }

    public void TriggerCrash()
    {
        if (crashed)
        {
            return;
        }

        Transform carRoot = carCollider != null ? carCollider.transform : transform;
        if (!HasTag(carRoot, "Car"))
        {
            return;
        }

        crashed = true;
        forwardSpeed = 0f;
        StopManualSteering();
        BeerDrunkEffect.Instance.DisableIntoxication();
        GameAudio.PlayCrash();
        GameAudio.StopCarAudio();

        CrashScreen crashScreen = CrashScreen.Instance;
        if (crashScreen == null)
        {
            crashScreen = UnityEngine.Object.FindAnyObjectByType<CrashScreen>(
                FindObjectsInactive.Include);
        }

        if (crashScreen != null)
        {
            if (!crashScreen.gameObject.activeSelf)
            {
                crashScreen.gameObject.SetActive(true);
            }

            crashScreen.Show();
        }

        DespawnCarModel();
        HideNeighborhood();

        if (steeringWheel != null)
        {
            steeringWheel.enabled = false;
        }

        foreach (GameObject panel in hiddenCrashPanels)
        {
            if (panel != null)
            {
                panel.SetActive(true);
            }
        }

        onCrash.Invoke();
    }

    private static void HideNeighborhood()
    {
        GameObject neighborhood = GameObject.Find("Neighborhood");
        if (neighborhood == null)
        {
            return;
        }

        foreach (Transform child in neighborhood.transform)
        {
            child.gameObject.SetActive(false);
        }
    }

    private void DespawnCarModel()
    {
        foreach (Renderer carRenderer in GetComponentsInChildren<Renderer>(true))
        {
            if (cameraRig != null && carRenderer.transform.IsChildOf(cameraRig.transform))
            {
                continue;
            }

            carRenderer.enabled = false;
        }
    }

    private static bool HasTag(Transform target, string tag)
    {
        Transform current = target;

        while (current != null)
        {
            if (current.CompareTag(tag))
            {
                return true;
            }

            current = current.parent;
        }

        return false;
    }

    private bool IsIgnoredCollider(Collider collider)
    {
        if (collider == null)
        {
            return true;
        }

        if (collider.transform == transform || collider.transform.IsChildOf(transform))
        {
            return true;
        }

        return collider.gameObject.name == "Plane";
    }

    private Vector3 GetCarHalfExtents()
    {
        Vector3 lossyScale = carCollider.transform.lossyScale;
        Vector3 halfExtents = Vector3.Scale(carCollider.size * 0.5f, lossyScale);

        return new Vector3(
            Mathf.Abs(halfExtents.x),
            Mathf.Abs(halfExtents.y),
            Mathf.Abs(halfExtents.z));
    }

    private static bool IsUnderSteeringWheel(Transform target)
    {
        Transform current = target;
        while (current != null)
        {
            if (current.name == "SteeringWheel")
            {
                return true;
            }

            current = current.parent;
        }

        return false;
    }

    private void UpdateManualSteering()
    {
        if (steeringWheel == null || steeringWheel.IsGrabbed)
        {
            StopManualSteering();
            return;
        }

        bool leftGrip = OVRInput.Get(OVRInput.Button.PrimaryHandTrigger, OVRInput.Controller.LTouch);
        bool rightGrip = OVRInput.Get(OVRInput.Button.PrimaryHandTrigger, OVRInput.Controller.RTouch);

        if (manualActive)
        {
            bool activeGrip = manualController == OVRInput.Controller.LTouch ? leftGrip : rightGrip;
            if (activeGrip)
            {
                UpdateManualSteeringFromController(manualController);
                return;
            }

            manualActive = false;
            steeringWheel.ManualHeld = false;
        }

        if (leftGrip)
        {
            manualController = OVRInput.Controller.LTouch;
        }
        else if (rightGrip)
        {
            manualController = OVRInput.Controller.RTouch;
        }
        else
        {
            return;
        }

        UpdateManualSteeringFromController(manualController);
    }

    private void UpdateManualSteeringFromController(OVRInput.Controller controller)
    {
        Transform trackingSpace = cameraRig != null ? cameraRig.trackingSpace : transform;

        Vector3 controllerPosition = trackingSpace.TransformPoint(
            OVRInput.GetLocalControllerPosition(controller));

        Transform wheelTransform = steeringWheel.transform;
        Vector3 axis = wheelTransform.TransformDirection(Vector3.up).normalized;
        Vector3 offset = controllerPosition - wheelTransform.position;
        offset -= axis * Vector3.Dot(offset, axis);

        if (offset.sqrMagnitude < 0.0001f)
        {
            return;
        }

        Vector3 direction = offset.normalized;

        if (!manualActive)
        {
            manualActive = true;
            manualAngle = steeringWheel.Angle;
            manualLastDirection = direction;
            steeringWheel.ManualHeld = true;
            return;
        }

        float deltaAngle = Vector3.SignedAngle(manualLastDirection, direction, axis);
        manualAngle += deltaAngle;
        manualLastDirection = direction;

        steeringWheel.SetAngle(manualAngle);
    }

    private void StopManualSteering()
    {
        if (!manualActive)
        {
            return;
        }

        manualActive = false;

        if (steeringWheel != null)
        {
            steeringWheel.ManualHeld = false;
        }
    }

    private void LockPlayerLocomotion()
    {
        if (!lockPlayerLocomotion)
        {
            return;
        }

        foreach (FirstPersonLocomotor locomotor in UnityEngine.Object.FindObjectsByType<FirstPersonLocomotor>(
                     FindObjectsInactive.Include))
        {
            locomotor.enabled = false;
        }

        foreach (FlyingLocomotor locomotor in UnityEngine.Object.FindObjectsByType<FlyingLocomotor>(
                     FindObjectsInactive.Include))
        {
            locomotor.enabled = false;
        }

        foreach (PlayerLocomotor locomotor in UnityEngine.Object.FindObjectsByType<PlayerLocomotor>(
                     FindObjectsInactive.Include))
        {
            locomotor.enabled = false;
        }

        foreach (OVRPlayerController controller in UnityEngine.Object.FindObjectsByType<OVRPlayerController>(
                     FindObjectsInactive.Include))
        {
            controller.EnableLinearMovement = false;
            controller.EnableRotation = false;
            controller.enabled = false;
        }

        foreach (StartScreenLocomotionGate gate in UnityEngine.Object.FindObjectsByType<StartScreenLocomotionGate>(
                     FindObjectsInactive.Include))
        {
            gate.enabled = false;
        }
    }

    private static void DisableTunnelingEffects()
    {
        foreach (LocomotionTunneling tunneling in UnityEngine.Object.FindObjectsByType<LocomotionTunneling>(
                     FindObjectsInactive.Include))
        {
            tunneling.enabled = false;
        }

        foreach (WallPenetrationTunneling tunneling in UnityEngine.Object.FindObjectsByType<WallPenetrationTunneling>(
                     FindObjectsInactive.Include))
        {
            tunneling.enabled = false;
        }

        foreach (TunnelingEffect effect in UnityEngine.Object.FindObjectsByType<TunnelingEffect>(
                     FindObjectsInactive.Include))
        {
            effect.enabled = false;

            foreach (MeshRenderer effectRenderer in effect.GetComponentsInChildren<MeshRenderer>(true))
            {
                effectRenderer.enabled = false;
            }
        }
    }

    private Transform FindSteeringWheel()
    {
        Transform best = null;
        int bestDepth = int.MaxValue;

        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (child.name != "SteeringWheel")
            {
                continue;
            }

            int depth = 0;
            Transform current = child;
            while (current != null && current != transform)
            {
                depth++;
                current = current.parent;
            }

            if (depth < bestDepth)
            {
                best = child;
                bestDepth = depth;
            }
        }

        return best;
    }

    private void SetUpSteeringWheel(Transform wheel)
    {
        if (wheel.GetComponentInChildren<Collider>() == null)
        {
            AddWheelColliders(wheel);
        }

        foreach (MeshCollider meshCollider in wheel.GetComponentsInChildren<MeshCollider>(true))
        {
            meshCollider.convex = true;
        }

        Rigidbody body = wheel.GetComponent<Rigidbody>();
        if (body == null)
        {
            body = wheel.gameObject.AddComponent<Rigidbody>();
        }

        body.isKinematic = true;
        body.useGravity = false;

        steeringWheel = wheel.GetComponent<SteeringWheelTransformer>();
        if (steeringWheel == null)
        {
            steeringWheel = wheel.gameObject.AddComponent<SteeringWheelTransformer>();
        }

        steeringWheel.ReturnSpeed = steeringWheelReturnSpeed;

        foreach (MonoBehaviour behaviour in wheel.GetComponents<MonoBehaviour>())
        {
            if (behaviour != steeringWheel && behaviour is ITransformer)
            {
                Destroy(behaviour);
            }
        }

        Grabbable grabbable = wheel.GetComponent<Grabbable>();
        if (grabbable == null)
        {
            grabbable = wheel.gameObject.AddComponent<Grabbable>();
        }

        grabbable.InjectOptionalOneGrabTransformer(steeringWheel);
        grabbable.InjectOptionalTwoGrabTransformer(steeringWheel);

        GrabInteractable grabInteractable = wheel.GetComponent<GrabInteractable>();
        if (grabInteractable == null)
        {
            grabInteractable = wheel.gameObject.AddComponent<GrabInteractable>();
        }

        grabInteractable.InjectAllGrabInteractable(body);
        grabInteractable.InjectOptionalPointableElement(grabbable);

        HandGrabInteractable handGrabInteractable = wheel.GetComponent<HandGrabInteractable>();
        if (handGrabInteractable == null)
        {
            handGrabInteractable = wheel.gameObject.AddComponent<HandGrabInteractable>();
        }

        handGrabInteractable.InjectAllHandGrabInteractable(
            GrabTypeFlags.All,
            body,
            GrabbingRule.DefaultPinchRule,
            GrabbingRule.DefaultPalmRule);

        SteeringWheelHandGrabMovement handGrabMovement = wheel.GetComponent<SteeringWheelHandGrabMovement>();
        if (handGrabMovement == null)
        {
            handGrabMovement = wheel.gameObject.AddComponent<SteeringWheelHandGrabMovement>();
        }

        handGrabInteractable.InjectOptionalMovementProvider(handGrabMovement);

        Collider wheelCollider = wheel.GetComponentInChildren<Collider>();
        if (wheelCollider == null)
        {
            return;
        }

        ColliderSurface colliderSurface = wheel.GetComponent<ColliderSurface>();
        if (colliderSurface == null)
        {
            colliderSurface = wheel.gameObject.AddComponent<ColliderSurface>();
        }

        colliderSurface.InjectAllColliderSurface(wheelCollider);

        RayInteractable rayInteractable = wheel.GetComponent<RayInteractable>();
        if (rayInteractable == null)
        {
            rayInteractable = wheel.gameObject.AddComponent<RayInteractable>();
        }

        rayInteractable.InjectAllRayInteractable(colliderSurface);
        rayInteractable.InjectOptionalPointableElement(grabbable);
    }

    private static void AddWheelColliders(Transform wheel)
    {
        foreach (MeshCollider meshCollider in wheel.GetComponentsInChildren<MeshCollider>(true))
        {
            meshCollider.convex = true;
        }

        if (wheel.GetComponentInChildren<Collider>() != null)
        {
            return;
        }

        bool hasBounds = false;
        Bounds localBounds = new Bounds();

        foreach (MeshFilter meshFilter in wheel.GetComponentsInChildren<MeshFilter>(true))
        {
            if (meshFilter.sharedMesh == null)
            {
                continue;
            }

            Bounds meshBounds = meshFilter.sharedMesh.bounds;
            Vector3 min = meshBounds.min;
            Vector3 max = meshBounds.max;

            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = new Vector3(
                    (i & 1) == 0 ? min.x : max.x,
                    (i & 2) == 0 ? min.y : max.y,
                    (i & 4) == 0 ? min.z : max.z);

                Vector3 worldCorner = meshFilter.transform.TransformPoint(corner);
                Vector3 localCorner = wheel.InverseTransformPoint(worldCorner);

                if (!hasBounds)
                {
                    localBounds = new Bounds(localCorner, Vector3.zero);
                    hasBounds = true;
                }
                else
                {
                    localBounds.Encapsulate(localCorner);
                }
            }
        }

        if (!hasBounds)
        {
            Renderer wheelRenderer = wheel.GetComponentInChildren<Renderer>();
            if (wheelRenderer == null)
            {
                return;
            }

            Bounds worldBounds = wheelRenderer.bounds;
            Vector3 localCenter = wheel.InverseTransformPoint(worldBounds.center);
            Vector3 localSize = wheel.InverseTransformVector(worldBounds.size);

            localBounds = new Bounds(
                localCenter,
                new Vector3(
                    Mathf.Abs(localSize.x),
                    Mathf.Abs(localSize.y),
                    Mathf.Abs(localSize.z)));
            hasBounds = true;
        }

        BoxCollider box = wheel.gameObject.AddComponent<BoxCollider>();
        box.center = localBounds.center;
        box.size = new Vector3(
            Mathf.Max(localBounds.size.x, 0.01f),
            Mathf.Max(localBounds.size.y, 0.01f),
            Mathf.Max(localBounds.size.z, 0.01f));
    }
}
