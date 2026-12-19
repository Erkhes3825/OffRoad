
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class RaceUIManager : MonoBehaviour
{
    [Header("プレイヤー車両")]
    [SerializeField] private RealisticOffroadCar playerCar;

    [Header("スピードメーター")]
    [SerializeField] private TMP_Text speedText;
    [SerializeField] private Image speedGauge;
    [SerializeField] private float maxDisplaySpeed = 240f;

    [Header("ブースト")]
    [SerializeField] private TMP_Text boostText;

    [Header("車両状態")]
    [SerializeField] private TMP_Text statusText;

    [Header("UIカラー")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField]
    private Color boostColor =
        new Color(1f, 0.65f, 0.1f);
    [SerializeField]
    private Color warningColor =
        new Color(1f, 0.3f, 0.2f);

    private void Update()
    {
        if (playerCar == null)
            return;

        UpdateSpeedometer();
       //UpdateBoost();
        //UpdateCarStatus();
    }

    // スピードメーター更新
    private void UpdateSpeedometer()
    {
        float speed = playerCar.GetComponent<Rigidbody>()
    .linearVelocity.magnitude * 3.6f;

        if (speedText != null)
        {
            speedText.text = speed.ToString("000");
        }

        if (speedGauge != null)
        {
            speedGauge.fillAmount = Mathf.Clamp01(
                speed / Mathf.Max(1f, maxDisplaySpeed)
            );
            /*
            speedGauge.color = playerCar.IsBoosting
                ? boostColor
                : normalColor;*/
        }
    }
    /*
    // ブースト表示更新
    private void UpdateBoost()
    {
        if (boostText == null)
            return;

        if (playerCar.IsBoosting)
        {
            boostText.text = "BOOST ACTIVE";
            boostText.color = boostColor;
        }
        else
        {
            boostText.text = "BOOST READY";
            boostText.color = normalColor;
        }
    }

    // 車両状態更新
    private void UpdateCarStatus()
    {
        if (statusText == null)
            return;

        if (!playerCar.IsGrounded)
        {
            statusText.text = "AIRBORNE";
            statusText.color = boostColor;
        }
        else if (playerCar.IsInMud)
        {
            statusText.text = "LOW GRIP - MUD";
            statusText.color = warningColor;
        }
        else
        {
            statusText.text = "ON TRACK";
            statusText.color = normalColor;
        }
    }
    */
}
