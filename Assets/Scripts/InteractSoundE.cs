using UnityEngine;

public class InteractSoundE : MonoBehaviour
{
    public AudioSource audioSource;
    public float interactDistance = 3f;

    Transform playerCamera;

    void Start()
    {
        playerCamera = Camera.main.transform;
    }

    void Update()
    {
        float distance = Vector3.Distance(playerCamera.position, transform.position);

        if (distance <= interactDistance && Input.GetKeyDown(KeyCode.E))
        {
            audioSource.Play();
        }
    }
}

