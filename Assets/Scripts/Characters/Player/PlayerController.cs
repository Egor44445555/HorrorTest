using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class PlayerController : MonoBehaviour
{
	public static PlayerController main;

	[Header("Movement Settings")]
	[SerializeField] float speed = 10f;
	[SerializeField] float sensitivity = 70f;
	public float collisionCheckDistance = 0.5f;
	[SerializeField] GameObject cam;
	public bool stuck = false;
	float moveFB, moveLR;
	float rotX, rotY;
	float gravity = -9.8f;
	CharacterController character;

	[Header("Object Pickup Settings")]
	[SerializeField] LayerMask ignorLayerMask;
	[SerializeField] float pickupDistance = 3f;
	[SerializeField] float holdDistance = 1.5f;
	[SerializeField] float maxHoldDistance = 7f;
	[SerializeField] float throwForce = 10f;
	[SerializeField] float pickupSmoothness = 10f;
	[SerializeField] float maxHoldSpeed = 10f;
	GameObject heldObject = null;
	Rigidbody heldObjectRb;	
	bool ignoreFirstFrame = false;
	[HideInInspector] public bool isHolding = false;

	[Header("Camera Shake")]
    CameraShake cameraShake;
	bool activeMouse = false;
	bool hasFocus = true;

	void Awake()
	{
		if (main != null && main != this)
		{
			Destroy(gameObject);
			return;
		}

		main = this;
	}

	void Start()
	{
		character = GetComponent<CharacterController>();
		cameraShake = cam.GetComponent<CameraShake>();
		Cursor.lockState = CursorLockMode.Locked;
		Cursor.visible = false;
	}

	void Update()
	{
		if (UIManager.main.gamePause)
        {
            activeMouse = false;
            ignoreFirstFrame = false;
            return;
        }

		if (!ignoreFirstFrame)
		{
			ignoreFirstFrame = true;
			return;
		}

		if (!stuck)
		{
			HandleMovement();
		}
		
		HandleCameraRotation();		
		FindPickup();
		PickupAndThrow();
	}

	void HandleMovement()
	{
		moveFB = Input.GetAxis("Horizontal") * speed;
		moveLR = Input.GetAxis("Vertical") * speed;

		Vector3 movement = new Vector3(moveFB, gravity, moveLR);
		movement = transform.rotation * movement;
		character.Move(movement * Time.deltaTime);
	}

	void HandleCameraRotation()
	{
		if (cam == null || !hasFocus) return;

		if (Cursor.lockState != CursorLockMode.Locked) return;

		rotX = Input.GetAxisRaw("Mouse X") * sensitivity;
		rotY = Input.GetAxisRaw("Mouse Y") * sensitivity;

		transform.Rotate(0, rotX, 0);

		Vector3 currentRotation = cam.transform.localEulerAngles;

		float pitch = currentRotation.x;

		if (pitch > 180f)
		{
			pitch -= 360f;
		}

		pitch -= rotY;
		pitch = Mathf.Clamp(pitch, -80f, 80f);

		cam.transform.localEulerAngles = new Vector3(
			pitch,
			currentRotation.y,
			currentRotation.z
		);
	}

	void PickupAndThrow()
    {
        if (Input.GetMouseButtonDown(0))
		{
			if (isHolding)
			{
				ThrowObject();
			}
			else
			{
				TryPickup();
			}
		}

		if (Input.GetKeyDown(KeyCode.E))
		{
			if (!isHolding)
			{
				TryPickup();
			}
			else
			{
				DropObject();
			}
		}

        if (Input.GetMouseButtonDown(1) && isHolding)
		{
			DropObject();
		}

        if (isHolding)
        {
            UpdateHeldObjectPosition();
        }
    }

	void TryPickup()
	{
		Ray ray = new Ray(cam.transform.position, cam.transform.forward);
		RaycastHit hit;

		if (Physics.Raycast(ray, out hit, pickupDistance, ~ignorLayerMask))
		{
			GameObject hitObject = hit.collider.gameObject;

			if (hitObject.CompareTag("Pickable") || (hit.collider.transform.parent && hit.collider.transform.parent.CompareTag("Pickable")))
			{
				if (hit.rigidbody != null)
				{
					heldObject = hitObject.CompareTag("Pickable") ? hitObject : hit.collider.transform.parent.gameObject;
					float objectDistance = Vector3.Distance(heldObject.transform.position, transform.position);
					float minDistance = 0.1f;
					TaskItem taskItem = heldObject.GetComponent<TaskItem>();

					heldObjectRb = heldObject.GetComponent<Rigidbody>();					
					heldObjectRb.isKinematic = true;
					heldObjectRb.useGravity = false;
					heldObjectRb.freezeRotation = true;
					
					if (heldObject.GetComponent<Collider>() != null)
					{
						Physics.IgnoreCollision(character, heldObject.GetComponent<Collider>(), true);
					}
					
					holdDistance = objectDistance > minDistance ? objectDistance : minDistance;
					isHolding = true;
					UICursor.main.GrabCursor(false);

					if (QuestMarker.main != null && taskItem.GetTaskTarget() != null)
					{
						QuestMarker.main.SetTarget(taskItem.GetTaskTarget());
					}
				}
			}
		}
	}

	void UpdateHeldObjectPosition()
	{
		if (heldObject != null && heldObjectRb != null)
		{
			Vector3 targetPosition = cam.transform.position + cam.transform.forward * holdDistance;
			
			heldObjectRb.MovePosition(Vector3.Lerp(
				heldObject.transform.position, 
				targetPosition, 
				pickupSmoothness * Time.deltaTime
			));
			
			heldObjectRb.MoveRotation(Quaternion.Lerp(
				heldObject.transform.rotation,
				transform.rotation,
				pickupSmoothness * Time.deltaTime
			));
		}

		if (heldObject == null || Vector3.Distance(heldObject.transform.position, transform.position) > maxHoldDistance)
		{
			DropObject();
		}
	}

	void FindPickup()
    {
		if (cam == null || isHolding)
        {
            return;
        }

        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, pickupDistance, ~ignorLayerMask))
        {
            GameObject hitObject = hit.collider.gameObject;

            if (hitObject.CompareTag("Pickable") || (hit.collider.transform.parent && hit.collider.transform.parent.CompareTag("Pickable")))
            {
                heldObject = hitObject.CompareTag("Pickable") ? hitObject : hit.collider.transform.parent.gameObject;

                if (hit.rigidbody != null && !isHolding)
                {
                    UICursor.main.GrabCursor(true);
                }
            }
            else
            {
                UICursor.main.GrabCursor(false);
            }
        }
        else
        {
            UICursor.main.GrabCursor(false);
        }
    }

	void ThrowObject()
    {
        if (heldObjectRb != null)
        {
            DropObject(true);
        }
    }

	public void DropObject(bool throwing = false)
	{
		if (heldObjectRb == null) return;
		
		heldObjectRb.isKinematic = false;
		heldObjectRb.useGravity = true;
		heldObjectRb.freezeRotation = false;
		
		if (heldObject != null && heldObject.GetComponent<Collider>() != null)
		{
			Physics.IgnoreCollision(character, heldObject.GetComponent<Collider>(), false);
		}

		if (throwing)
        {
            heldObjectRb.AddForce(cam.transform.forward * throwForce, ForceMode.Impulse);    
        }
		
		heldObject = null;
		heldObjectRb = null;
		isHolding = false;

		if (QuestMarker.main != null)
		{
			QuestMarker.main.SetTarget(null);
		}
	}
	
	public GameObject GetCam()
    {
        return cam;
    }
    
    public void StartChase()
    {
        cameraShake.StartChaseShake();
    }
    
    public void EndChase()
    {
        cameraShake.StopShake();
    }

	public void ChangeSensitive(float value)
    {
        sensitivity = value;
    }

	void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Monster"))
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex
            );
        }
    }

	void OnApplicationFocus(bool focus)
    {
		hasFocus = focus;

		rotX = 0;
		rotY = 0;

		if (focus && activeMouse)
		{
			Cursor.lockState = CursorLockMode.Locked;
			Cursor.visible = false;
		}
    }

	void OnDestroy()
    {
        cam = null;
		character = null;

        if (main == this)
        {
            main = null;
        }
    }
}
