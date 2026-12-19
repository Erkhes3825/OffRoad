using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class CircularSpeedGauge : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private Rigidbody playerRigidbody;

    [Header("Gauge")]
    [Min(1f)]
    [SerializeField] private float maxDisplaySpeed = 240f;
    [SerializeField] private Color gaugeColor = new Color(1f, 0.616f, 0.196f);

    private Image gaugeImage;

    private void Awake()
    {
        gaugeImage = GetComponent<Image>();
        gaugeImage.type = Image.Type.Filled;
        gaugeImage.fillMethod = Image.FillMethod.Radial360;
        gaugeImage.fillOrigin = (int)Image.Origin360.Bottom;
        gaugeImage.fillClockwise = true;
        gaugeImage.fillAmount = 0f;
        gaugeImage.color = gaugeColor;
        gaugeImage.raycastTarget = false;
        transform.localRotation = Quaternion.Euler(0f, 0f, -45f);
    }

    private void Update()
    {
        if (playerRigidbody == null)
        {
            gaugeImage.fillAmount = 0f;
            return;
        }

#if UNITY_6000_0_OR_NEWER
        float speedKmh = playerRigidbody.linearVelocity.magnitude * 3.6f;
#else
        float speedKmh = playerRigidbody.velocity.magnitude * 3.6f;
#endif

        gaugeImage.fillAmount =
            Mathf.Clamp01(speedKmh / Mathf.Max(1f, maxDisplaySpeed)) * 0.75f;
    }
}
