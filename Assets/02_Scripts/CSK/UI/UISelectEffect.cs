using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class UISelectEffect : MonoBehaviour, ISelectHandler, IDeselectHandler
{
    [Header("변경할 텍스트")]
    [SerializeField] private TextMeshProUGUI _targetText; 

    [Header("설정값")]
    [SerializeField] private float _selectedSize = 45f;
    [SerializeField] private float _defaultSize = 35f;
    [SerializeField] private Color _selectedColor = Color.magenta;
    [SerializeField] private Color _defaultColor = Color.black;

    private void Awake()
    {
        // 시작 시 기본값으로 초기화
        if (_targetText != null)
        {
            _targetText.fontSize = _defaultSize;
            _targetText.color = _defaultColor;
        }
    }

    // 방향키로 선택되었을 때 호출
    public void OnSelect(BaseEventData eventData)
    {
        if (_targetText != null)
        {
            _targetText.transform.localScale = Vector3.one * 1.2f;
            _targetText.color = _selectedColor;
        }
    }

    // 다른 곳으로 이동해서 선택 해제될 때 호출
    public void OnDeselect(BaseEventData eventData)
    {
        if (_targetText != null)
        {
            _targetText.transform.localScale = Vector3.one;
            _targetText.color = _defaultColor;
        }
    }

    // 패널이 꺼질 때를 대비해 초기화
    private void OnDisable()
    {
        if (_targetText != null)
        {
            _targetText.fontSize = _defaultSize;
            _targetText.color = _defaultColor;
        }
    }
}