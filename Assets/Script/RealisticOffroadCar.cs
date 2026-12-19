using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class RealisticOffroadCar : MonoBehaviour
{
	[Header("見た目のタイヤモデル（0:前左, 1:前右, 2:後左, 3:後右）")]
	public Transform[] wheelMeshes;

	[Header("サスペンション設定")]
	public float restLength = 0.8f;        // サスペンションの自然長
	public float springTravel = 0.3f;      // 最大伸縮幅
	public float springStiffness = 30000f; // バネの硬さ
	public float damperStiffness = 3500f;  // ダンパーの強さ
	public float wheelRadius = 0.5f;       // タイヤの半径

	[Header("エンジン・駆動設定")]
	public float motorTorque = 35000f;
	public float brakeTorque = 30000f;
	public float maxSpeed = 35f;
	public float maxSteerAngle = 28f;
	public float frontGrip = 0.85f;
	public float rearGrip = 0.75f;

	[Header("安定化")]
	public Vector3 centerOfMassOffset = new Vector3(0f, -0.35f, 0f);
	public float antiRollForce = 8000f;

	private Rigidbody rb;
	private Vector3[] localAttachPoints = new Vector3[4]; // 自動計算する取り付け位置
	private float[] lastSpringLength = new float[4];
	private float[] wheelSpinAngle = new float[4];
	private float currentSteerInput;
	private bool isInitialized = false;

	void Start()
	{
		rb = GetComponent<Rigidbody>();
		rb.centerOfMass = centerOfMassOffset;

		if (wheelMeshes != null && wheelMeshes.Length >= 4)
		{
			for (int i = 0; i < 4; i++)
			{
				if (wheelMeshes[i] == null) continue;
				// タイヤの初期位置から、自然長（restLength）だけ真上をサスペンション支点として自動登録
				Vector3 wheelLocalPos = transform.InverseTransformPoint(wheelMeshes[i].position);
				localAttachPoints[i] = wheelLocalPos + Vector3.up * restLength;
				lastSpringLength[i] = restLength;
			}
			isInitialized = true;
		}
	}

	void Update()
	{
		if (Input.GetKeyDown(KeyCode.R))
		{
			transform.position += Vector3.up * 1.5f;
			transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
			rb.linearVelocity = Vector3.zero;
			rb.angularVelocity = Vector3.zero;
		}
	}

	void FixedUpdate()
	{
		if (!isInitialized) return;

		float accelInput = Input.GetAxis("Vertical");
		float targetSteer = Input.GetAxis("Horizontal");
		currentSteerInput = Mathf.Lerp(currentSteerInput, targetSteer, 8f * Time.fixedDeltaTime);

		float[] compressions = new float[4];

		for (int i = 0; i < 4; i++)
		{
			if (wheelMeshes[i] == null) continue;

			// 自動計算されたローカル支点をワールド座標に変換
			Vector3 attachWorldPos = transform.TransformPoint(localAttachPoints[i]);
			bool isFront = (i == 0 || i == 1);

			float steerAngle = isFront ? currentSteerInput * maxSteerAngle : 0f;
			Quaternion wheelRotation = transform.rotation * Quaternion.Euler(0f, steerAngle, 0f);
			Vector3 wheelForward = wheelRotation * Vector3.forward;
			Vector3 wheelRight = wheelRotation * Vector3.right;

			float maxLength = restLength + springTravel;

			// Sceneビューでサスペンションのビームを可視化
			Debug.DrawRay(attachWorldPos, -transform.up * (maxLength + wheelRadius), Color.green);

			if (Physics.Raycast(attachWorldPos, -transform.up, out RaycastHit hit, maxLength + wheelRadius))
			{
				float currentLength = Mathf.Clamp(hit.distance - wheelRadius, restLength - springTravel, maxLength);
				float springVelocity = (lastSpringLength[i] - currentLength) / Time.fixedDeltaTime;
				float springForce = springStiffness * (restLength - currentLength);
				float damperForce = damperStiffness * springVelocity;
				float totalUpForce = Mathf.Max(0f, springForce + damperForce);

				lastSpringLength[i] = currentLength;
				compressions[i] = (restLength - currentLength) / springTravel;

				rb.AddForceAtPosition(transform.up * totalUpForce, attachWorldPos);

				Vector3 tireWorldVel = rb.GetPointVelocity(hit.point);

				// 横グリップ
				float steeringVel = Vector3.Dot(wheelRight, tireWorldVel);
				float grip = isFront ? frontGrip : rearGrip;
				if (!isFront && Input.GetKey(KeyCode.Space)) grip *= 0.25f;

				float desiredVelChange = -steeringVel * grip;
				float desiredAccel = desiredVelChange / Time.fixedDeltaTime;
				rb.AddForceAtPosition(wheelRight * (rb.mass * 0.25f) * desiredAccel, hit.point);

				// 駆動・ブレーキ
				float forwardSpeed = Vector3.Dot(wheelForward, tireWorldVel);
				if (Mathf.Abs(accelInput) > 0.05f)
				{
					bool isBraking = (accelInput > 0 && forwardSpeed < -1f) || (accelInput < 0 && forwardSpeed > 1f);
					if (isBraking)
					{
						rb.AddForceAtPosition(-wheelForward * Mathf.Sign(forwardSpeed) * brakeTorque * 0.25f, hit.point);
					}
					else if (Mathf.Abs(forwardSpeed) < maxSpeed)
					{
						rb.AddForceAtPosition(wheelForward * accelInput * motorTorque * 0.25f, hit.point);
					}
				}
				else
				{
					rb.AddForceAtPosition(-wheelForward * forwardSpeed * 120f, hit.point);
				}

				UpdateWheelVisual(i, attachWorldPos - transform.up * currentLength, steerAngle, forwardSpeed);
			}
			else
			{
				lastSpringLength[i] = maxLength;
				compressions[i] = -1f;
				UpdateWheelVisual(i, attachWorldPos - transform.up * maxLength, steerAngle, 0f);
			}
		}

		ApplyAntiRoll(0, 1, compressions);
		ApplyAntiRoll(2, 3, compressions);
	}

	void ApplyAntiRoll(int leftIdx, int rightIdx, float[] compressions)
	{
		float travelDiff = compressions[leftIdx] - compressions[rightIdx];
		float rollForce = travelDiff * antiRollForce;

		if (compressions[leftIdx] > -0.99f)
			rb.AddForceAtPosition(transform.up * -rollForce, transform.TransformPoint(localAttachPoints[leftIdx]));
		if (compressions[rightIdx] > -0.99f)
			rb.AddForceAtPosition(transform.up * rollForce, transform.TransformPoint(localAttachPoints[rightIdx]));
	}

	void UpdateWheelVisual(int index, Vector3 targetPos, float steerAngle, float forwardSpeed)
	{
		Transform mesh = wheelMeshes[index];
		mesh.position = targetPos;

		float spinDelta = (forwardSpeed / (2f * Mathf.PI * wheelRadius)) * 360f * Time.fixedDeltaTime;
		wheelSpinAngle[index] = (wheelSpinAngle[index] + spinDelta) % 360f;

		mesh.localRotation = Quaternion.Euler(wheelSpinAngle[index], steerAngle, 0f);
	}
}