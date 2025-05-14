using System.Collections;
using System.Collections.Generic;
using UnityEngine.Rendering;
using Rewired;
using UnityEngine;

public class FirstPersonCamera : MonoBehaviour
{
	public GameObject targetPosition;
	public AudioSource waterSoundEffects;
	public float sensitivity = 2.0f;
	public float noiseAmount = 0.5f;
	public float bobbingAmount = 0.05f;
	public float speedBobRateIncrease = 2f;
	public float speedBobStrenghtIncrease = 2.5f;
	private float timer = 0f;
	public float angleClamp = 65.0f;
	public float currentShakeValue = 0f;
	private float shakeDecreaseRate = 0.01f;

	public float delayPerFootstep = 0.15f;
	public bool canPlayFootStep = true;

	private Rigidbody PlayerPhysics;
	[SerializeField]
	public float rotationX = 0.0f, rotationY = 0.0f;
	private Vector2 noiseValue = Vector2.zero;
	private Vector2 movementTilt = Vector2.zero;
	private Vector2 targetMovementTilt = Vector2.zero;
	public float tiltMultiplier = 2f;
	public float tiltTransitionTime = 10f;
	private float noiseYPosition;
	public PlayerManager pm;
	private Player player;
	private float waterHeight;
	public float waterFogDistance = 15f;
	public Vector3 rotationOffset = Vector3.zero; //this is used to controle the camera rotation from other objects
	private float fogOriginalDistance;
	private Color fogOriginalColor;
	public bool isActive = false;
	public bool isInteracting = false;
	public Camera[] childCameras;
	public Camera myCamera;
	
	[HideInInspector]
	public Vector3 lastStepPosition;
	[HideInInspector]
	public float lastStepYRotation;
	[HideInInspector]
	float lastTimerSin = 0;
	
	public float cameraDistanceMultiplier = 0.95f;

	public Camera spaceCamera;

	float fogStartDistance;

	void Start()
	{
		if (!myCamera) myCamera = GetComponent<Camera>();
		if (!myCamera) myCamera = GetComponentInChildren<Camera>();
		if (myCamera.targetTexture)
        {
			myCamera.targetTexture.Release();
			myCamera.targetTexture.width = Mathf.RoundToInt(Screen.width * Settings.Instance.renderScale);
			myCamera.targetTexture.height = Mathf.RoundToInt(Screen.height * Settings.Instance.renderScale);
		}
		
		childCameras = GetComponentsInChildren<Camera>();
		if (Settings.Instance.fov < 40f) Settings.Instance.fov = 50f; //gambs pra garantir que n�o exploda
		originalFov = Settings.Instance.fov;
		SetFov();
		Cursor.lockState = CursorLockMode.Locked;
		Cursor.visible = false;
		GameObject PlayerBody = GameManager.Instance.player.gameObject;
		PlayerPhysics = PlayerBody.GetComponent<Rigidbody>();
		if(!pm) pm = GameManager.Instance.player;
		
		fogStartDistance = RenderSettings.fogStartDistance;
		fogOriginalDistance = RenderSettings.fogEndDistance;
		fogOriginalColor = RenderSettings.fogColor;
		//resetMouseOrientation(pm.transform);
		rotationX = transform.eulerAngles.y;
		transform.parent = null;
		isActive = true;
		isInteracting = false;
		lastStepPosition = this.transform.position;
		lastStepYRotation = rotationX;
		Update();
		LateUpdate();
		isActive = false;

	}

	public float originalFov;
	public float heightDivider = 50f;
	public float distanceDivider = 70f;
	public void SetFov(float _target = 0)
    {
		if (_target == 0) _target = originalFov;
		foreach (Camera camera in childCameras)
		{
			//if (camera.gameObject.name != "EquipmentCamera") camera.fieldOfView = _target;
			camera.fieldOfView = _target;
		}
	}

	public void SetHealthEffects(float healthAmount)
    {
		//todo
	}
	public void SetShakeAmount(float _amount)
	{
		currentShakeValue = _amount;
	}
	public void AddShakeAmount(float _amount)
    {
		currentShakeValue += _amount;
    }

	public Transform attachedVehicle = null;

	public void SetMouseOrientation (Transform _targetLook = null)
    {
		float tempMouseX = rotationX;
		rotationY = 0;
		rotationX = 0;
		if (_targetLook != null)
		{
			attachedVehicle = _targetLook;
			rotationX = _targetLook.eulerAngles.y;
		}
    }

	public void ResetMouseOrientation(Transform _targetLook = null)
	{
		float tempMouseX = rotationX;
		rotationY = 0;
		rotationX = 0;
		attachedVehicle = null;
		if (_targetLook != null)
		{
			rotationX = _targetLook.eulerAngles.y;
		}
	}

	private void Awake()
	{
		player = ReInput.players.GetPlayer(0);
	}


	public void UpdatePostEffects()
	{
	}

	public void AddRecoil(float _amount)
    {
		//mouseY += _amount;
    }

	public void ForceUpdate()
    {
		Update();
    }

	private float lastForwardMovement = 0;
	private float lastRecoilY = 0;
	private float lastRecoilX = 0;
	private float lastHorizontal = 0f;
	private float lastVertical = 0f;
	private void Update()
	{
		if(rotationX > 360) rotationX -= 360;
		if (rotationX < -360) rotationX += 360;
		//if (isInteracting) return;
		rotationX -= noiseValue.x;
		rotationY -= noiseValue.y;
		rotationY -= movementTilt.y;

		noiseValue.x = (Mathf.PerlinNoise(Time.unscaledTime / 15, Time.time / 16)-0.5f) * noiseAmount*0.3f * Settings.Instance.headbobbing;
		noiseValue.y = (Mathf.PerlinNoise(Time.time / 9, Time.unscaledTime / 11)-0.5f) * noiseAmount * Settings.Instance.headbobbing;
		
		//float forwardMovement = player.GetAxis("Vertical");
		float vertical = player.GetAxis("VerticalLook");
		float horizontal = player.GetAxis("HorizontalLook");
		
        if (Settings.Instance.invertControllerY)
        {
			vertical *= -1f;
		}
		float deadzonedivider = 5f;
		if (isActive)
        {
			if (Mathf.Abs(vertical) <= Settings.Instance.controllerDeadzone.y / deadzonedivider) {
				vertical = 0f;
			} else
            {
				vertical -= Mathf.Sign(vertical)* Settings.Instance.controllerDeadzone.y / deadzonedivider; //reapply the deadzone so it will still be smooth
            }
			if (Mathf.Abs(horizontal) <= Settings.Instance.controllerDeadzone.x / deadzonedivider) { 
				horizontal = 0f; 
			} else
            {
				horizontal -= Mathf.Sign(horizontal) * Settings.Instance.controllerDeadzone.x / deadzonedivider;
			}

			if(Mathf.Abs(horizontal) < Mathf.Abs(lastHorizontal))
            {
				horizontal = (horizontal + lastHorizontal) / 2f;
			} else
            {
				horizontal = (horizontal + lastHorizontal * 4) / 5f;
			}
			if(Mathf.Abs(vertical) < Mathf.Abs(lastHorizontal))
            {
				vertical = (vertical + lastVertical) / 2f;
			} else
            {
				vertical = (vertical + lastVertical * 4) / 5f;
			}
			float multiplier = 1f;
            if (Settings.Instance.dialog_slowdown && Time.timeScale <= 0.8f)
            {
				multiplier = 0f;
			}

			rotationX += horizontal * Settings.Instance.controllerSensitivity.x * Time.deltaTime * 100f * multiplier; //this is only for controller
			rotationY -= vertical * Settings.Instance.controllerSensitivity.y * Time.deltaTime * 100f * multiplier; //this is only for controller
			lastHorizontal = horizontal;
			lastVertical = vertical;
			rotationX += Input.GetAxis("Mouse X") * Settings.Instance.mouseSensitivity.x * multiplier; //uses mouse raw input 
			rotationY -= Input.GetAxis("Mouse Y") * Settings.Instance.mouseSensitivity.y * multiplier; //uses mouse raw input 


			if (attachedVehicle != null)
            {
				//calculate max angle here
			}
			
		}

		//TILT CALCULATION
		Vector3 cameraForward = Vector3.Cross(transform.right, Vector3.up);
		Vector3 bodySpeed = pm.pRigidBody.linearVelocity;
		bodySpeed.y = 0f;
		float walkSpeed = bodySpeed.magnitude;
		float forwardMovement = 0f;
		if (walkSpeed > 0f)
		{
			bodySpeed.y = 0f;
			Vector3 cameraDirNor = cameraForward.normalized;
			Vector3 bodyDirNor = bodySpeed.normalized;
			//Debug.DrawRay(transform.position, cameraDirNor * 5f, Color.blue, 0.25f);
			//Debug.DrawRay(transform.position, bodyDirNor * 5f, Color.yellow, 0.25f);
			float direction = 1f;
			forwardMovement = Vector3.Dot(cameraDirNor, bodyDirNor);
			if (Mathf.Abs(forwardMovement) < 0.05f) forwardMovement = 0f;
			if (forwardMovement < 0f)
			{
				walkSpeed *= 0.5f;
				direction = -1f;
			}
			forwardMovement = walkSpeed * direction;
			//forwardMovement *= 0.5f;
		}
		float tempTiltiMultiplier = tiltMultiplier;
		if (pm.pMovement.isRunning) tempTiltiMultiplier *= 1.25f;
		if (pm.pMovement.isStunned) forwardMovement *= -2f;
		//if (!pm.pMovement.isOnGround) forwardMovement -= 0.5f;
		if (pm.pMovement.isSliding) forwardMovement += 0.75f;
		if (pm.isSleeping) forwardMovement = 20f;
		if (!pm.pMovement.isOnGround) forwardMovement *= -1f;
		if(pm.isUnderwater) forwardMovement = 0f;
		//forwardMovement *= Mathf.Min(walkSpeed, 1f);
		forwardMovement = (lastForwardMovement*3f + forwardMovement) / 4f;
		targetMovementTilt.y = forwardMovement * tempTiltiMultiplier * Settings.Instance.headbobbing;
		float tiltMoveSpeed = 0.05f;
		movementTilt.y =  Mathf.MoveTowards(movementTilt.y, targetMovementTilt.y, tiltMoveSpeed);
		/*float maxTiltMovementPerFrame = 0.025f;
		if (movementTilt.y < lastForwardMovement) maxTiltMovementPerFrame *= -1f;
		if (Mathf.Abs(movementTilt.y - lastForwardMovement) > Mathf.Abs(maxTiltMovementPerFrame) ) {
			movementTilt.y = movementTilt.y + maxTiltMovementPerFrame;
		}*/
		lastForwardMovement = forwardMovement;
		//END OF TILT

		rotationX += noiseValue.x;
		rotationY += noiseValue.y;
		rotationY += movementTilt.y;


		rotationY = Mathf.Clamp(rotationY, -angleClamp, angleClamp);

	}

	public float waterOffset = 0.15f;

	private bool lastUnderwaterStatus = false;


	void ResetRotateStepDelay ()
    {
		rotateStepDelay = false;
	}

	int maxFootstepCountValue = 10;
	int canPlayFootStepCount = 10;
	bool wasWalking = false;
	bool rotateStepDelay = false;
    public void FixedUpdate()
    {
		//if (!isActive) return;
		if ((pm.pMovement.isOnGround || pm.pMovement.wasOnGround || pm.pMovement.forceFootStep) && !pm.pMovement.isSliding && !pm.isOnVehicle && !pm.pMovement.forceOnAir)
		{
			float speed = Mathf.Abs(PlayerPhysics.linearVelocity.x) + Mathf.Abs(PlayerPhysics.linearVelocity.y) + Mathf.Abs(PlayerPhysics.linearVelocity.z);
			if (pm.isUnderwater) speed *= 3.0f;
			if (pm.pMovement.isRunning) speed *= 0.75f;
			float rotationDiff = Mathf.Abs( Mathf.DeltaAngle(lastStepYRotation, rotationX) );
			//Debug.Log(rotationDiff + " is the last diff");
			if (rotationDiff > 80 && !rotateStepDelay)
			{
				rotateStepDelay = true;
				lastStepYRotation = rotationX;
				pm.PlayFootStep();
				canPlayFootStepCount = maxFootstepCountValue;
				canPlayFootStep = false;
				Invoke(nameof(ResetRotateStepDelay), 0.3f);
			}
			float positionTest = (transform.position - lastStepPosition).magnitude / (110f + speed*10f);
			if (positionTest > 0.8f && canPlayFootStep)
			{
				pm.PlayFootStep();
				canPlayFootStepCount = maxFootstepCountValue;
			}
			timer = positionTest * 350f;
			float timerSin = (Mathf.Sin(timer) + lastTimerSin) / 2f;
			lastTimerSin = timerSin;

            if (speed > 0.15f)
            {
				wasWalking = true;
				if (timerSin < -0.85f && canPlayFootStep)
				{
					pm.PlayFootStep();
					canPlayFootStep = false;

				}
				else if (timerSin > 0.8f && !canPlayFootStep)
				{
					canPlayFootStep = true;
				}
			} else
            {
				if (wasWalking && canPlayFootStep)
				{
					pm.PlayFootStep();
					canPlayFootStepCount = maxFootstepCountValue;
				}
				wasWalking = false;
			}
			float targetBobAmount = bobbingAmount;
			if (pm.isUnderwater) targetBobAmount *= 0.5f;
			noiseYPosition = noiseYPosition * 0.5f + ((timerSin * targetBobAmount * (PlayerPhysics.linearVelocity.magnitude / speedBobStrenghtIncrease)) * 0.1f) * 0.5f * Settings.Instance.headbobbing;
		} else
        {
			canPlayFootStepCount--;
			if(canPlayFootStepCount < 0)
            {
				canPlayFootStep = true;
			}
		}
		currentShakeValue = Mathf.Max(currentShakeValue- shakeDecreaseRate, 0f);
		CalculateShakePos();
		
	}
	bool calcShake = true;
	void CalculateShakePos()
    {
		calcShake = !calcShake;
		if (!calcShake) return;
		if (currentShakeValue > 0f)
		{
			float shakeX = Random.Range(-currentShakeValue, currentShakeValue);
			float shakeY = Random.Range(-currentShakeValue, currentShakeValue);
			float shakeZ = Random.Range(-currentShakeValue, currentShakeValue);
			shakeAmount = new Vector3(shakeX, shakeY, shakeZ);
		}
		else
		{
			shakeAmount = Vector3.zero;
		}
	}

	public void UpdateLastStepPosition ()
    {
		lastStepPosition = this.transform.position;
		lastStepYRotation = rotationX;
		//Debug.Log(lastStepYRotation + " is the last rotation");
	}
	private Vector3 shakeAmount = Vector3.zero;
	private float lastYPos;
    public void LateUpdate()
    {
		if (isInteracting) return;
		UpdateCameraPosition();
	}

	public void ApplyRotationOffset()
    {
		rotationY += rotationOffset.x;
		rotationX += rotationOffset.y;
	}

	public void UpdateCameraPosition()
    {
		Vector3 crouchModifier = Vector3.zero;
		if(pm.pMovement.isCrouching) crouchModifier.y = -0.5f;
		Vector3 targetPos = targetPosition.transform.position + new Vector3(0f, noiseYPosition, 0f) + shakeAmount;
		targetPos += crouchModifier;
		if (!pm.isOnPlatform)
		{
			targetPos.y = (targetPos.y + lastYPos) / 2f;
		}
		transform.position = targetPos;
		transform.eulerAngles = new Vector3(rotationY, rotationX, 0) + rotationOffset;
		lastYPos = targetPos.y;
	}

}