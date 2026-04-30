using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class CameraScript : MonoBehaviour
{
    [Header("Grab Settings")]
    public GameObject grabbedObject;      // Currently grabbed bone
    public Transform grabPos;             // Position in front of camera
    public float grabRange = 5f;           // Grab distance
    public LayerMask grabbableMask;        // Bone layer

    [Header("UI")]
    public GameObject infoPanel;           // UI panel
    public TextMeshProUGUI infoText;       // UI text

    void Start()
    {
        // Make sure UI is hidden at start
        if (infoPanel != null)
            infoPanel.SetActive(false);
    }

    void Update()
    {
        RaycastHit hit;

        // PRESS E TO GRAB
        if (Input.GetKeyDown(KeyCode.E))
        {
            if (Physics.Raycast(transform.position, transform.forward, out hit, grabRange, grabbableMask))
            {
                if (hit.transform.CompareTag("Grabbable"))
                {
                    grabbedObject = hit.transform.gameObject;

                    Rigidbody rb = grabbedObject.GetComponent<Rigidbody>();
                    if (rb != null)
                    {
                        rb.useGravity = false;
                        rb.isKinematic = true;
                    }

                    // SHOW BONE INFO
                    BoneInfo boneInfo = grabbedObject.GetComponent<BoneInfo>();
                    if (boneInfo != null)
                    {
                        infoPanel.SetActive(true);
                        infoText.text = boneInfo.boneDescription;
                    }
                }
            }
        }

        // PRESS Q TO RELEASE
        if (Input.GetKeyDown(KeyCode.Q))
        {
            ReleaseObject();
        }

        // MOVE GRABBED OBJECT
        if (grabbedObject != null)
        {
            grabbedObject.transform.position = grabPos.position;
            grabbedObject.transform.rotation = grabPos.rotation;
        }
    }

    void ReleaseObject()
    {
        if (grabbedObject == null) return;

        Rigidbody rb = grabbedObject.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.useGravity = true;
            rb.isKinematic = false;
        }

        if (infoPanel != null)
            infoPanel.SetActive(false);

        grabbedObject = null;
    }
}




