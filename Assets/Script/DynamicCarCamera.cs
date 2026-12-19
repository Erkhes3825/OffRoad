using UnityEngine;

public class DynamicCarCamera : MonoBehaviour
{
	[Header("追従ターゲット")]
	public Transform target;       // PlayerCar を指定
	private Rigidbody targetRb;
	private Camera cam;

	[Header("基本カメラ位置（車からの相対距離）")]
	public Vector3 baseOffset = new Vector3(0f, 3.2f, -7.5f);
	public Vector3 lookAtOffset = new Vector3(0f, 1.2f, 2f); // 車の少し前を見る

	[Header("追従の滑らかさ")]
	public float positionSmooth = 8f;  // 位置の追従スピード
	public float rotationSmooth = 6f;  // 回転の追従スピード（小さいほどカーブで遅れて迫力が出る）

	[Header("スピード感の演出（FOV・距離変化）")]
	public float baseFOV = 60f;
	public float maxFOV = 78f;         // 最高速時の視野角
	public float maxSpeedForEffect = 35f; // エフェクトが最大になる速度 (m/s)
	public float speedPullBack = 2.0f; // 最高速時にカメラが後ろへ引く距離

	[Header("地形めり込み防止")]
	public LayerMask groundLayer = ~0; // デフォルトはすべて
	public float minHeightAboveGround = 0.8f;

	private Vector3 currentVelocity;

	void Start()
	{
		cam = GetComponent<Camera>();
		if (target != null)
		{
			targetRb = target.GetComponent<Rigidbody>();
		}
	}

	void FixedUpdate()
	{
		if (target == null) return;

		// 1. 車の現在のスピードを取得
		float speed = 0f;
		if (targetRb != null)
		{
			speed = targetRb.linearVelocity.magnitude;
		}
		float speedRatio = Mathf.Clamp01(speed / maxSpeedForEffect);

		// 2. スピードに応じてカメラを少し後ろへ引く
		Vector3 dynamicOffset = baseOffset + new Vector3(0f, 0.3f * speedRatio, -speedPullBack * speedRatio);

		// バック時はカメラを少し前へ寄せて見やすくする（任意）
		Vector3 desiredPos = target.TransformPoint(dynamicOffset);

		// 3. 地面めり込み防止（車の位置からカメラ位置へRaycast）
		Vector3 rayOrigin = target.position + Vector3.up * 1.5f;
		Vector3 rayDir = desiredPos - rayOrigin;
		float rayDist = rayDir.magnitude;

		if (Physics.Raycast(rayOrigin, rayDir.normalized, out RaycastHit hit, rayDist, groundLayer))
		{
			// 地面や壁に当たった場合、その手前に配置
			desiredPos = hit.point + hit.normal * 0.5f;
		}

		// さらに真下に地面がある場合、一定の高さを保つ
		if (Physics.Raycast(desiredPos + Vector3.up * 2f, Vector3.down, out RaycastHit groundHit, 5f, groundLayer))
		{
			float minY = groundHit.point.y + minHeightAboveGround;
			if (desiredPos.y < minY)
			{
				desiredPos.y = minY;
			}
		}

		// 4. 滑らかにカメラ位置を移動
		transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref currentVelocity, 1f / positionSmooth);

		// 5. 注視点（車の少し前）を滑らかに向く
		Vector3 lookTarget = target.TransformPoint(lookAtOffset);
		Quaternion targetRotation = Quaternion.LookRotation(lookTarget - transform.position);
		transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSmooth * Time.fixedDeltaTime);

		// 6. スピードに応じてFOV（視野角）を滑らかに広げる
		if (cam != null)
		{
			float targetFOV = Mathf.Lerp(baseFOV, maxFOV, speedRatio);
			cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFOV, 5f * Time.fixedDeltaTime);
		}
	}
}