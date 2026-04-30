using UnityEngine;
using System.Collections.Generic;

public class SkeletonBone : MonoBehaviour
{
    [Header("Bone Information")]
    public string boneName = "Bone";
    public BoneType boneType = BoneType.Generic;

    [Header("Joint Connection")]
    [Tooltip("Parent bone this bone is connected to (e.g., upper arm for forearm)")]
    public SkeletonBone connectedParentBone;

    [Tooltip("Child bones connected to this bone")]
    public List<SkeletonBone> connectedChildBones = new List<SkeletonBone>();

    [Tooltip("For ROOT bones (no parent): Manually set which end is the joint (0=one end, 1=other end)")]
    [Range(0f, 1f)]
    public float rootJointPosition = 0f;

    [Tooltip("Automatically calculate and position rotation origin at connection point")]
    public bool autoPositionJoint = true;

    [Tooltip("Which end of THIS bone to use as joint (0 = start/bottom, 1 = end/top)")]
    [Range(0f, 1f)]
    public float jointPositionOnThisBone = 0f;

    [Tooltip("Offset from calculated joint position")]
    public Vector3 jointOffset = Vector3.zero;

    [Header("Rotation Origin (Joint Position)")]
    [Tooltip("The pivot point for rotation. Auto-created if Auto Position Joint is enabled.")]
    public Transform rotationOrigin;

    [Tooltip("Show the rotation origin as a gizmo in Scene view")]
    public bool showRotationOriginGizmo = true;

    [Tooltip("Size of the gizmo sphere")]
    public float gizmoSize = 0.1f;

    [Header("Rotation Constraints")]
    public bool useRotationLimits = true;

    [Header("X-Axis Rotation (Red Line)")]
    public bool allowXRotation = true;
    public float minXRotation = -90f;
    public float maxXRotation = 90f;

    [Header("Y-Axis Rotation (Green Line)")]
    public bool allowYRotation = true;
    public float minYRotation = -90f;
    public float maxYRotation = 90f;

    [Header("Z-Axis Rotation (Blue Line)")]
    public bool allowZRotation = true;
    public float minZRotation = -90f;
    public float maxZRotation = 90f;

    [Header("Material Settings")]
    [Tooltip("Assign your custom material here. Colors will be applied to this material when grabbed.")]
    public Material customMaterial;

    [Tooltip("Color tint when bone is grabbed (multiplied with material)")]
    public Color grabbedTint = new Color(0.5f, 1f, 0.5f, 1f);

    [Tooltip("Enable material color change on grab")]
    public bool changeMaterialOnGrab = true;

    [Header("Physics Settings")]
    [Tooltip("Disable collisions while rotating to prevent glitching")]
    public bool disableCollisionWhileGrabbed = true;

    private Material materialInstance;
    private Color originalColor;
    private Quaternion initialRotation;
    private bool isGrabbed = false;
    private Renderer boneRenderer;
    private GameObject jointObject;
    private Collider boneCollider;
    private List<Collider> allColliders = new List<Collider>();
    private Rigidbody rb;

    void Awake()
    {
        boneRenderer = GetComponent<Renderer>();
        boneCollider = GetComponent<Collider>();
        rb = GetComponent<Rigidbody>();

        // Get all colliders in case there are multiple
        allColliders.AddRange(GetComponents<Collider>());

        // Setup rigidbody for physics
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
    }

    void Start()
    {
        // Setup joint and rotation origin
        SetupJoint();

        if (rotationOrigin != null)
        {
            initialRotation = rotationOrigin.localRotation;
        }

        // Setup material
        if (boneRenderer != null && customMaterial != null)
        {
            materialInstance = new Material(customMaterial);
            boneRenderer.material = materialInstance;
            originalColor = materialInstance.color;
        }
        else if (boneRenderer != null)
        {
            materialInstance = boneRenderer.material;
            originalColor = materialInstance.color;
        }

        // Set preset limits based on bone type
        SetBoneLimits();

        // Setup joint connections
        SetupJointConnections();
    }

    void SetupJoint()
    {
        if (autoPositionJoint && connectedParentBone != null)
        {
            // Has parent - calculate joint at connection point
            Vector3 jointPos = CalculateJointPosition();

            // Check if joint already exists
            Transform existingJoint = transform.parent;

            // Check if parent is already a joint object (not the parent bone itself)
            bool parentIsJoint = existingJoint != null &&
                                 existingJoint.name.StartsWith("Joint_") &&
                                 existingJoint.parent == connectedParentBone.transform;

            if (parentIsJoint)
            {
                // Joint already set up correctly
                rotationOrigin = existingJoint;
                rotationOrigin.position = jointPos;
                Debug.Log($"[{boneName}] Using existing joint: {rotationOrigin.name}");
            }
            else
            {
                // Need to create joint
                jointObject = new GameObject("Joint_" + boneName);
                rotationOrigin = jointObject.transform;
                rotationOrigin.position = jointPos;
                rotationOrigin.rotation = transform.rotation;

                // Store current world transform
                Vector3 worldPos = transform.position;
                Quaternion worldRot = transform.rotation;

                // Reparent: Parent → Joint → This Bone
                rotationOrigin.SetParent(connectedParentBone.transform, true);
                transform.SetParent(rotationOrigin, true);

                // Restore world transform to prevent movement
                transform.position = worldPos;
                transform.rotation = worldRot;

                Debug.Log($"[{boneName}] Created new joint at: {jointPos}");
            }
        }
        else
        {
            // ROOT BONE or manual mode - use this bone's transform as pivot
            // Don't create joint object, just rotate around a calculated point
            rotationOrigin = transform;

            if (connectedChildBones.Count > 0 && connectedChildBones[0] != null)
            {
                Debug.Log($"[{boneName}] ROOT BONE - Using self as origin, will rotate around calculated shoulder point");
            }
            else
            {
                Debug.Log($"[{boneName}] Using self as rotation origin (center of bone)");
            }
        }
    }

    Vector3 CalculateJointPosition()
    {
        // Get bounds of this bone and parent
        Bounds thisBounds = GetBoneBounds();
        Bounds parentBounds = connectedParentBone.GetBoneBounds();

        // Find the closest points between the two bones
        Vector3 thisClosest = thisBounds.ClosestPoint(connectedParentBone.transform.position);
        Vector3 parentClosest = parentBounds.ClosestPoint(transform.position);

        // Joint position is between the two closest points
        Vector3 jointPos = Vector3.Lerp(thisClosest, parentClosest, 0.5f);

        // If using joint position ratio, adjust along this bone's axis
        if (jointPositionOnThisBone > 0.01f)
        {
            Vector3 boneDirection = (thisBounds.center - connectedParentBone.transform.position).normalized;
            float boneLength = Vector3.Distance(thisClosest, thisBounds.center);
            jointPos = thisClosest + boneDirection * (boneLength * jointPositionOnThisBone);
        }

        // Apply offset
        jointPos += jointOffset;

        Debug.Log($"[{boneName}] Joint calculated - This closest: {thisClosest}, Parent closest: {parentClosest}, Final: {jointPos}");

        return jointPos;
    }

    Vector3 CalculateRootJointPosition()
    {
        // For root bones with no parent, position joint at one end
        Bounds bounds = GetBoneBounds();

        Vector3 jointPos;

        if (connectedChildBones.Count > 0 && connectedChildBones[0] != null)
        {
            // Position joint at the end closest to first child
            Vector3 childPos = connectedChildBones[0].transform.position;
            jointPos = bounds.ClosestPoint(childPos);
            Debug.Log($"[{boneName}] Root joint - closest to child at: {jointPos}");
        }
        else
        {
            // No child reference, use slider to pick end
            Vector3 min = bounds.min;
            Vector3 max = bounds.max;
            jointPos = Vector3.Lerp(min, max, rootJointPosition);
            Debug.Log($"[{boneName}] Root joint - using slider position: {jointPos}");
        }

        // Apply offset
        jointPos += jointOffset;

        return jointPos;
    }

    Bounds GetBoneBounds()
    {
        Bounds bounds;

        if (boneCollider != null)
        {
            bounds = boneCollider.bounds;
        }
        else if (boneRenderer != null)
        {
            bounds = boneRenderer.bounds;
        }
        else
        {
            // Fallback to position
            bounds = new Bounds(transform.position, Vector3.one * 0.1f);
        }

        Debug.Log($"[{boneName}] Bounds - Center: {bounds.center}, Size: {bounds.size}, Min: {bounds.min}, Max: {bounds.max}");

        return bounds;
    }

    void SetupJointConnections()
    {
        // Add fixed joints to prevent physics interference
        foreach (SkeletonBone childBone in connectedChildBones)
        {
            if (childBone == null) continue;

            // Don't add fixed joint if we're disabling collisions anyway
            if (!disableCollisionWhileGrabbed)
            {
                ConfigurableJoint joint = childBone.GetComponent<ConfigurableJoint>();
                if (joint == null)
                {
                    joint = childBone.gameObject.AddComponent<ConfigurableJoint>();
                    joint.connectedBody = rb;

                    // Lock all motion and rotation
                    joint.xMotion = ConfigurableJointMotion.Locked;
                    joint.yMotion = ConfigurableJointMotion.Locked;
                    joint.zMotion = ConfigurableJointMotion.Locked;
                    joint.angularXMotion = ConfigurableJointMotion.Locked;
                    joint.angularYMotion = ConfigurableJointMotion.Locked;
                    joint.angularZMotion = ConfigurableJointMotion.Locked;
                }
            }
        }
    }

    void SetBoneLimits()
    {
        switch (boneType)
        {
            case BoneType.Humerus:
                // Shoulder - multi-directional
                allowXRotation = true; minXRotation = -180; maxXRotation = 180;
                allowYRotation = true; minYRotation = -90; maxYRotation = 90;
                allowZRotation = true; minZRotation = -45; maxZRotation = 180;
                break;

            case BoneType.Clavicle:
                // Limited movement
                allowXRotation = true; minXRotation = -20; maxXRotation = 20;
                allowYRotation = true; minYRotation = -30; maxYRotation = 30;
                allowZRotation = true; minZRotation = -20; maxZRotation = 20;
                break;

            case BoneType.Radius:
                // Elbow bend (X) + forearm rotation (Y)
                allowXRotation = true; minXRotation = 0; maxXRotation = 145;
                allowYRotation = true; minYRotation = -80; maxYRotation = 80;
                allowZRotation = false; minZRotation = 0; maxZRotation = 0;
                break;

            case BoneType.Ulna:
                // Elbow bend only (X-axis)
                allowXRotation = true; minXRotation = 0; maxXRotation = 145;
                allowYRotation = false; minYRotation = 0; maxYRotation = 0;
                allowZRotation = false; minZRotation = 0; maxZRotation = 0;
                break;

            case BoneType.Hand:
                // Wrist - bend and twist
                allowXRotation = true; minXRotation = -70; maxXRotation = 70;
                allowYRotation = true; minYRotation = -20; maxYRotation = 20;
                allowZRotation = true; minZRotation = -90; maxZRotation = 90;
                break;

            case BoneType.Femur:
                // Hip - multi-directional but limited
                allowXRotation = true; minXRotation = -120; maxXRotation = 30;
                allowYRotation = true; minYRotation = -45; maxYRotation = 45;
                allowZRotation = true; minZRotation = -45; maxZRotation = 45;
                break;

            case BoneType.Tibia:
            case BoneType.Fibula:
                // Knee - bend only (X-axis)
                allowXRotation = true; minXRotation = 0; maxXRotation = 135;
                allowYRotation = false; minYRotation = 0; maxYRotation = 0;
                allowZRotation = false; minZRotation = 0; maxZRotation = 0;
                break;

            case BoneType.Foot:
                // Ankle - up/down and slight side tilt
                allowXRotation = true; minXRotation = -45; maxXRotation = 45;
                allowYRotation = true; minYRotation = -20; maxYRotation = 20;
                allowZRotation = true; minZRotation = -30; maxZRotation = 30;
                break;

            case BoneType.Pelvis:
                // Limited tilt
                allowXRotation = true; minXRotation = -30; maxXRotation = 30;
                allowYRotation = true; minYRotation = -20; maxYRotation = 20;
                allowZRotation = true; minZRotation = -20; maxZRotation = 20;
                break;

            case BoneType.Spine:
            case BoneType.RibCage:
                // Bend and twist
                allowXRotation = true; minXRotation = -30; maxXRotation = 30;
                allowYRotation = true; minYRotation = -40; maxYRotation = 40;
                allowZRotation = true; minZRotation = -25; maxZRotation = 25;
                break;

            case BoneType.FrontalSkull:
                // Neck - nod and turn
                allowXRotation = true; minXRotation = -45; maxXRotation = 45;
                allowYRotation = true; minYRotation = -80; maxYRotation = 80;
                allowZRotation = true; minZRotation = -45; maxZRotation = 45;
                break;

            case BoneType.Mandible:
                // Jaw - opens down only (X-axis)
                allowXRotation = true; minXRotation = 0; maxXRotation = 30;
                allowYRotation = false; minYRotation = 0; maxYRotation = 0;
                allowZRotation = false; minZRotation = 0; maxZRotation = 0;
                break;
        }
    }

    public void RotateBone(float deltaX, float deltaY)
    {
        if (!isGrabbed || rotationOrigin == null) return;

        // Get camera axes for intuitive rotation
        Camera cam = Camera.main;

        // Store current rotation
        Vector3 currentEuler = rotationOrigin.localEulerAngles;
        currentEuler = new Vector3(
            NormalizeAngle(currentEuler.x),
            NormalizeAngle(currentEuler.y),
            NormalizeAngle(currentEuler.z)
        );

        // Apply rotation based on allowed axes
        if (allowYRotation)
        {
            currentEuler.y += deltaX;
        }
        if (allowXRotation)
        {
            currentEuler.x += -deltaY;
        }

        // Apply the rotation
        rotationOrigin.localEulerAngles = currentEuler;

        // Apply limits
        if (useRotationLimits)
        {
            ApplyRotationLimits();
        }
    }

    void ApplyRotationLimits()
    {
        if (rotationOrigin == null) return;

        Vector3 localEuler = rotationOrigin.localEulerAngles;

        // Normalize angles to -180 to 180
        localEuler = new Vector3(
            NormalizeAngle(localEuler.x),
            NormalizeAngle(localEuler.y),
            NormalizeAngle(localEuler.z)
        );

        bool hitLimit = false;

        // Clamp each axis based on settings
        if (allowXRotation)
        {
            float clampedX = Mathf.Clamp(localEuler.x, minXRotation, maxXRotation);
            if (Mathf.Abs(localEuler.x - clampedX) > 0.1f) hitLimit = true;
            localEuler.x = clampedX;
        }
        else
        {
            localEuler.x = 0;
        }

        if (allowYRotation)
        {
            float clampedY = Mathf.Clamp(localEuler.y, minYRotation, maxYRotation);
            if (Mathf.Abs(localEuler.y - clampedY) > 0.1f) hitLimit = true;
            localEuler.y = clampedY;
        }
        else
        {
            localEuler.y = 0;
        }

        if (allowZRotation)
        {
            float clampedZ = Mathf.Clamp(localEuler.z, minZRotation, maxZRotation);
            if (Mathf.Abs(localEuler.z - clampedZ) > 0.1f) hitLimit = true;
            localEuler.z = clampedZ;
        }
        else
        {
            localEuler.z = 0;
        }

        // Apply clamped rotation smoothly to prevent glitching
        rotationOrigin.localRotation = Quaternion.Euler(localEuler);

        // If we hit a limit, provide haptic feedback (optional)
        if (hitLimit)
        {
            Debug.Log($"[{boneName}] Hit rotation limit");
        }
    }

    float NormalizeAngle(float angle)
    {
        while (angle > 180) angle -= 360;
        while (angle < -180) angle += 360;
        return angle;
    }

    public void OnGrab()
    {
        isGrabbed = true;

        // Disable collisions to prevent glitching
        if (disableCollisionWhileGrabbed)
        {
            SetCollidersEnabled(false);

            // Also disable colliders on connected bones
            if (connectedParentBone != null)
            {
                connectedParentBone.SetCollidersEnabled(false);
            }
            foreach (SkeletonBone child in connectedChildBones)
            {
                if (child != null)
                {
                    child.SetCollidersEnabled(false);
                }
            }
        }

        if (changeMaterialOnGrab && materialInstance != null)
        {
            materialInstance.color = originalColor * grabbedTint;
        }

        // Highlight connected bones
        if (connectedParentBone != null && connectedParentBone.changeMaterialOnGrab)
        {
            connectedParentBone.HighlightAsConnected();
        }

        foreach (SkeletonBone child in connectedChildBones)
        {
            if (child != null && child.changeMaterialOnGrab)
            {
                child.HighlightAsConnected();
            }
        }
    }

    public void OnRelease()
    {
        isGrabbed = false;

        // Re-enable collisions
        if (disableCollisionWhileGrabbed)
        {
            SetCollidersEnabled(true);

            // Re-enable on connected bones
            if (connectedParentBone != null)
            {
                connectedParentBone.SetCollidersEnabled(true);
            }
            foreach (SkeletonBone child in connectedChildBones)
            {
                if (child != null)
                {
                    child.SetCollidersEnabled(true);
                }
            }
        }

        if (changeMaterialOnGrab && materialInstance != null)
        {
            materialInstance.color = originalColor;
        }

        // Remove highlight from connected bones
        if (connectedParentBone != null)
        {
            connectedParentBone.RemoveConnectedHighlight();
        }

        foreach (SkeletonBone child in connectedChildBones)
        {
            if (child != null)
            {
                child.RemoveConnectedHighlight();
            }
        }
    }

    void SetCollidersEnabled(bool enabled)
    {
        foreach (Collider col in allColliders)
        {
            if (col != null)
            {
                col.enabled = enabled;
            }
        }
    }

    void HighlightAsConnected()
    {
        if (materialInstance != null)
        {
            materialInstance.color = originalColor * new Color(0.8f, 0.8f, 1f, 1f);
        }
    }

    void RemoveConnectedHighlight()
    {
        if (!isGrabbed && materialInstance != null)
        {
            materialInstance.color = originalColor;
        }
    }

    public void OnHover()
    {
        // No hover effect
    }

    void OnDrawGizmos()
    {
        if (!showRotationOriginGizmo) return;

        // If in editor and auto-position is on, show preview
        if (!Application.isPlaying && autoPositionJoint)
        {
            if (connectedParentBone != null)
            {
                // Show preview for child bones
                Vector3 previewPos = CalculateJointPosition();
                Gizmos.color = Color.magenta;
                Gizmos.DrawWireSphere(previewPos, gizmoSize * 1.5f);

                // Draw line to parent
                Gizmos.color = Color.yellow;
                Gizmos.DrawLine(transform.position, connectedParentBone.transform.position);
            }
            else
            {
                // Show preview for root bone
                Vector3 previewPos = CalculateRootJointPosition();
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(previewPos, gizmoSize * 2f);
                Gizmos.DrawLine(transform.position, previewPos);
            }
        }

        if (rotationOrigin == null) return;

        // Draw rotation origin point
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(rotationOrigin.position, gizmoSize);

        // Draw allowed rotation axes
        if (allowXRotation)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(rotationOrigin.position,
                           rotationOrigin.position + rotationOrigin.right * gizmoSize * 3);
        }

        if (allowYRotation)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(rotationOrigin.position,
                           rotationOrigin.position + rotationOrigin.up * gizmoSize * 3);
        }

        if (allowZRotation)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawLine(rotationOrigin.position,
                           rotationOrigin.position + rotationOrigin.forward * gizmoSize * 3);
        }

        // Draw connection to parent
        if (connectedParentBone != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, connectedParentBone.transform.position);
        }
    }

    void OnDrawGizmosSelected()
    {
        // Show bone bounds when selected
        Bounds bounds = GetBoneBounds();
        Gizmos.color = new Color(1, 1, 0, 0.3f);
        Gizmos.DrawWireCube(bounds.center, bounds.size);

        // Show min and max points
        Gizmos.color = Color.red;
        Gizmos.DrawSphere(bounds.min, gizmoSize * 0.5f);
        Gizmos.color = Color.green;
        Gizmos.DrawSphere(bounds.max, gizmoSize * 0.5f);
    }

    public void ResetRotation()
    {
        if (rotationOrigin != null)
        {
            rotationOrigin.localRotation = initialRotation;
        }
    }

    // Editor helper to recalculate joint position
    [ContextMenu("Recalculate Joint Position")]
    public void RecalculateJointPosition()
    {
        if (autoPositionJoint && connectedParentBone != null)
        {
            Vector3 newPos = CalculateJointPosition();
            if (rotationOrigin != null)
            {
                rotationOrigin.position = newPos;
                Debug.Log($"[{boneName}] Joint repositioned to: {newPos}");
            }
        }
    }
}

public enum BoneType
{
    Generic,

    // Upper Body
    Humerus,        // Upper arm
    Clavicle,       // Shoulder blade/collarbone
    Radius,         // Forearm (thumb side)
    Ulna,           // Forearm (pinky side)
    Hand,           // Wrist/hand

    // Lower Body
    Femur,          // Thigh
    Tibia,          // Shin (main)
    Fibula,         // Shin (side)
    Foot,           // Ankle/foot

    // Core & Head
    Pelvis,         // Hip center
    Spine,          // Spine/back
    RibCage,        // Chest/torso
    FrontalSkull,   // Head
    Mandible        // Jaw
}