using UnityEngine;
using UnityEngine.InputSystem;

public class NPCTrigger : MonoBehaviour
{
    [Header("OPEN 기능 매니져(Shop,Trainer)")]
    [SerializeField] private MonoBehaviour _targetManager;

    [Header("단순 UI 패널 (매니저 없는 UI)")]
    [SerializeField] private GameObject _uiPanel;

    [Header("말풍선 UI")]
    [SerializeField] private GameObject _speechBubble; // NPC 머리 위 Canvas 오브젝트

    private bool _isPlayerNearby = false;
    private IInteractable _interactable;

    void Awake()
    {
        _interactable = _targetManager as IInteractable;
    }

    void Update()
    {
        if (!_isPlayerNearby) return;

        // 상점이나 다른 UI가 켜져 있는지 확인하는 변수
        bool isUIActive = (_interactable != null && _interactable.IsOpened) || 
                          (_uiPanel != null && _uiPanel.activeSelf);

        if (isUIActive) return;

        if (Keyboard.current.upArrowKey.wasPressedThisFrame)
        {
            OpenInteraction();
        }
    }

    private void OpenInteraction()
    {
        _interactable?.Interact();
        if (_uiPanel != null) _uiPanel.SetActive(true);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            _isPlayerNearby = true;

            // 말풍선 켜기
            if (_speechBubble != null)
            {
                _speechBubble.SetActive(true);
            }
        }
    }

    // 3D Collider 이탈 감지
    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            _isPlayerNearby = false;

            // 말풍선 끄기
            if (_speechBubble != null)
            {
                _speechBubble.SetActive(false);
            }

            // 플레이어가 멀어지면 UI 끄기
            _interactable?.Close();
            if (_uiPanel != null) _uiPanel.SetActive(false);
        }
    }
}