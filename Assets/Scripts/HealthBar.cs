using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    [SerializeField] private Image fill;
    public void SetValue(int current, int maximum)
    {
        if (fill == null) return;
        float ratio = maximum > 0 ? Mathf.Clamp01((float)current / maximum) : 0f;
        fill.fillAmount = ratio;
        fill.color = Color.Lerp(new Color(1f, 0.18f, 0.12f), new Color(0.12f, 1f, 0.58f), ratio);
    }
    private void LateUpdate()
    {
        if (Camera.main != null) transform.rotation = Camera.main.transform.rotation;
    }
}
