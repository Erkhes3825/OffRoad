using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class RealisticOffroadCar : MonoBehaviour
{
	[Header("見た目のタイヤモデル（0:前左, 1:前右, 2:後左, 3:後右）")]
	public Transform[] wheelMeshes;

	[Header("サスペンション設定")]
	public float restLength = 1.2f;        // サスペンションの自然長
	public float springTravel = 0.4f;      // 最大伸縮幅
	public float springStiffness = 65000f; // バネの硬さ
	public float damperStiffness = 7000f;  // ダンパー（揺れ止め）の強さ
	public float wheelRadius = 0.65f;      // タイヤの半径

	[Header("エンジン・駆動設定")]
	public float motorTorque = 60000f;     // 加速力
	public float brakeTorque = 60000f;     // ブレーキ力
	public float maxSpeed = 35f;           // 最高速度 (m/s)
	public float accelSmooth = 3.5f;       // アクセルの立ち上がりの滑らかさ（小さいほどマイルドな発進）
	public float startTorqueRatio = 0.4f;  // 発進直後のパワー割合（0.4 = 40%からスタート）
	public float maxSteerAngle = 28f;      // 最大ハンドル角
	public float frontGrip = 0.55f;        // 前輪の横グリップ (0〜1)
	public float rearGrip = 0.50f;         // 後輪の横グリップ

	[Header("安定化（重心・スタビライザー）")]
	public Vector3 centerOfMassOffset = new Vector3(0f, -0.7f, 0f);
	public float antiRollForce = 30000f;

	private Rigidbody rb;
	private Vector3[] localAttachPoints = new Vector3[4];
	private Quaternion[] initialWheelRotations = new Quaternion[4];
	private float[] lastSpringLength = new float[4];
	private float[] wheelSpinAngle = new float[4];
	private float currentSteerInput;
	private float currentAccelInput;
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

				// タイヤの初期位置から自然長だけ上をサスペンション支点として自動登録
				Vector3 wheelLocalPos = transform.InverseTransformPoint(wheelMeshes[i].position);
				localAttachPoints[i] = wheelLocalPos + Vector3.up * restLength;

				// 元の回転（左タイヤのY:180など）を記憶
				initialWheelRotations[i] = wheelMeshes[i].localRotation;

				lastSpringLength[i] = restLength;
			}
			isInitialized = true;
		}
	}

	void Update()
	{
		// Rキーで横転復帰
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

		// アクセルの立ち上がりを滑らかにする
		float targetAccel = Input.GetAxis("Vertical");
		currentAccelInput = Mathf.Lerp(currentAccelInput, targetAccel, accelSmooth * Time.fixedDeltaTime);
		float accelInput = currentAccelInput;

		// ハンドルの立ち上がりを滑らかにする
		float targetSteer = Input.GetAxis("Horizontal");
		currentSteerInput = Mathf.Lerp(currentSteerInput, targetSteer, 8f * Time.fixedDeltaTime);

		float[] compressions = new float[4];

		for (int i = 0; i < 4; i++)
		{
			if (wheelMeshes[i] == null) continue;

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
				// 1. サスペンション計算（バネ + ダンパー）
				float currentLength = Mathf.Clamp(hit.distance - wheelRadius, restLength - springTravel, maxLength);
				float springVelocity = (lastSpringLength[i] - currentLength) / Time.fixedDeltaTime;
				float springForce = springStiffness * (restLength - currentLength);
				float damperForce = damperStiffness * springVelocity;
				float totalUpForce = Mathf.Max(0f, springForce + damperForce);

				lastSpringLength[i] = currentLength;
				compressions[i] = (restLength - currentLength) / springTravel;

				rb.AddForceAtPosition(transform.up * totalUpForce, attachWorldPos);

				Vector3 tireWorldVel = rb.GetPointVelocity(hit.point);

				// 2. 横方向グリップ（カーブ時の不自然な沈み込みを防ぐため重心高さに加える）
				float steeringVel = Vector3.Dot(wheelRight, tireWorldVel);
				float grip = isFront ? frontGrip : rearGrip;
				if (!isFront && Input.GetKey(KeyCode.Space)) grip *= 0.25f; // Spaceでドリフト

				float desiredVelChange = -steeringVel * grip;
				float desiredAccel = desiredVelChange / Time.fixedDeltaTime;
				Vector3 forcePos = new Vector3(hit.point.x, transform.position.y, hit.point.z);
				rb.AddForceAtPosition(wheelRight * (rb.mass * 0.25f) * desiredAccel, forcePos);

				// 3. 駆動・ブレーキ（4WD）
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
						// 発進直後はパワーを抑え、速度が上がるにつれて100%へ近づく
						float speedRatio = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / maxSpeed);
						float torqueMultiplier = Mathf.Lerp(startTorqueRatio, 1.0f, speedRatio);
						rb.AddForceAtPosition(wheelForward * accelInput * motorTorque * torqueMultiplier * 0.25f, hit.point);
					}
				}
				else
				{
					// エンジンブレーキ・転がり抵抗
					rb.AddForceAtPosition(-wheelForward * forwardSpeed * 120f, hit.point);
				}

				// 見た目のタイヤ位置・回転を更新
				UpdateWheelVisual(i, attachWorldPos - transform.up * currentLength, steerAngle, forwardSpeed);
			}
			else
			{
				// 空中判定
				lastSpringLength[i] = maxLength;
				compressions[i] = -1f;
				UpdateWheelVisual(i, attachWorldPos - transform.up * maxLength, steerAngle, 0f);
			}
		}

		// 4. アンチロールバー（左右の傾きすぎ防止）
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

		// 記憶した初期回転（Y:180など）をベースに、タイヤ回転とステアリングを合成
		mesh.localRotation = initialWheelRotations[index] * Quaternion.Euler(wheelSpinAngle[index], steerAngle, 0f);
	}
}