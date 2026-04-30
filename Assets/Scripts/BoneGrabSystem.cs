using UnityEngine;

public class BoneGrabSystem : MonoBehaviour
{
    [Header("Interaction Settings")]
    public KeyCode grabKey = KeyCode.E;
    public KeyCode cancelKey = KeyCode.Q;
    public float interactionRange = 3f;
    public LayerMask boneLayer;

    [Header("Rotation Settings")]
    public float rotationSpeed = 100f;
    public bool showRotationGizmo = true;

    private Camera playerCamera;
    private SkeletonBone currentGrabbedBone;
    private bool isGrabbing = false;

    void Start()
    {
        playerCamera = Camera.main;
    }

    void Update()
    {
        // Handle grabbing
        if (Input.GetKeyDown(grabKey))
        {
            if (!isGrabbing)
            {
                TryGrabBone();
            }
            else
            {
                ReleaseBone();
            }
        }

        // Handle cancel
        if (Input.GetKeyDown(cancelKey) && isGrabbing)
        {
            ReleaseBone();
        }

        // Handle rotation when grabbing
        if (isGrabbing && currentGrabbedBone != null)
        {
            HandleBoneRotation();
        }

        // Visual feedback
        if (!isGrabbing)
        {
            HighlightBoneUnderCursor();
        }
    }

    void TryGrabBone()
    {
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        RaycastHit hit;

        Debug.Log("=== TRYING TO GRAB BONE ===");
        Debug.Log($"Camera: {playerCamera != null}");
        Debug.Log($"Ray Origin: {ray.origin}, Direction: {ray.direction}");
        Debug.Log($"Interaction Range: {interactionRange}");
        Debug.Log($"Bone Layer Mask: {boneLayer.value}");

        if (Physics.Raycast(ray, out hit, interactionRange, boneLayer))
        {
            Debug.Log($"HIT SOMETHING! Object: {hit.collider.gameObject.name}, Layer: {LayerMask.LayerToName(hit.collider.gameObject.layer)}");

            SkeletonBone bone = hit.collider.GetComponent<SkeletonBone>();
            if (bone != null)
            {
                currentGrabbedBone = bone;
                bone.OnGrab();
                isGrabbing = true;
                Debug.Log($"✓ GRABBED: {bone.boneName}");
            }
            else
            {
                Debug.LogWarning($"✗ Object has no SkeletonBone component!");
            }
        }
        else
        {
            Debug.LogWarning("✗ NO HIT - Check: 1) Are bones in camera view? 2) Do bones have 'Bone' layer? 3) Do bones have colliders?");
        }
    }

    void ReleaseBone()
    {
        if (currentGrabbedBone != null)
        {
            currentGrabbedBone.OnRelease();
            currentGrabbedBone = null;
        }
        isGrabbing = false;
    }

    void HandleBoneRotation()
    {
        // Mouse input for rotation
        float mouseX = Input.GetAxis("Mouse X") * rotationSpeed * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * rotationSpeed * Time.deltaTime;

        // Keyboard alternative (IJKL keys)
        float keyboardX = 0f;
        float keyboardY = 0f;

        if (Input.GetKey(KeyCode.J)) keyboardX = -rotationSpeed * Time.deltaTime; // Left
        if (Input.GetKey(KeyCode.L)) keyboardX = rotationSpeed * Time.deltaTime;  // Right
        if (Input.GetKey(KeyCode.I)) keyboardY = rotationSpeed * Time.deltaTime;  // Up
        if (Input.GetKey(KeyCode.K)) keyboardY = -rotationSpeed * Time.deltaTime; // Down

        float totalX = mouseX + keyboardX;
        float totalY = mouseY + keyboardY;

        // Debug rotation input
        if (Mathf.Abs(totalX) > 0.01f || Mathf.Abs(totalY) > 0.01f)
        {
            Debug.Log($"Rotating: X={totalX:F3}, Y={totalY:F3}");
            currentGrabbedBone.RotateBone(totalX, totalY);
        }
    }

    void HighlightBoneUnderCursor()
    {
        // Hover highlighting removed - bones no longer change color on hover
    }

    void OnGUI()
    {
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = 16;
        style.normal.textColor = Color.white;

        if (isGrabbing && currentGrabbedBone != null)
        {
            GUI.Label(new Rect(10, 10, 400, 30),
                $"✓ GRABBED: {currentGrabbedBone.boneName}", style);

            style.fontSize = 14;
            GUI.Label(new Rect(10, 40, 500, 30),
                "MOVE MOUSE or USE ARROW KEYS to rotate | E or Q to release", style);
        }
        else
        {
            GUI.Label(new Rect(10, 10, 400, 30),
                "Point camera at bone and press E to grab", style);

            // Show raycast debug info
            style.fontSize = 12;
            style.normal.textColor = Color.yellow;
            GUI.Label(new Rect(10, 40, 500, 30),
                $"Camera: {(playerCamera != null ? "OK" : "MISSING!")}", style);
        }
    }
}