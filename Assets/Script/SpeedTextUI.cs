using UnityEngine;
using TMPro;

[RequireComponent(typeof(TextMeshProUGUI))]
public class SpeedTextUI : MonoBehaviour
{
    [SerializeField] private Rigidbody playerRigidbody;

    private TextMeshProUGUI speedText;

    private void Awake()
    {
        speedText = GetComponent<TextMeshProUGUI>();
    }

    private void LateUpdate()
    {
        if (playerRigidbody == null)
            return;

        float speedKmh =
            playerRigidbody.linearVelocity.magnitude * 3.6f;

        speedText.text = speedKmh.ToString("000");
    }
}