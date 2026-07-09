using UnityEngine;
using UnityEngine.UI;

public class FogManager : MonoBehaviour
{
    public Image darknessImage;

    [Header("Position (0.5 is Center)")]
    [Range(0, 1f)] public float centerX = 0.5f;
    [Range(0, 1f)] public float centerY = 0.5f;

    [Header("Settings")]
    [Range(0, 1f)] public float viewRadius = 0.2f;
    [Range(0, 0.5f)] public float smoothness = 0.05f;

    private Material fogMat;

    void Start()
    {
        if (darknessImage != null)
            fogMat = darknessImage.material;
    }

    void Update()
    {
        if (fogMat == null) return;

        // 쉐이더의 _Center 변수에 우리가 설정한 슬라이더 값 전달
        fogMat.SetVector("_Center", new Vector4(centerX, centerY, 0, 0));
        fogMat.SetFloat("_Radius", viewRadius);
        fogMat.SetFloat("_Smoothness", smoothness);
    }
}