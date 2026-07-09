using UnityEngine;
using TMPro;
using System.Collections.Generic;
using System.Reflection;

public class UIWave : MonoBehaviour
{
    [Header("연결할 텍스트")]
    [SerializeField] private TextMeshProUGUI _waveText;
    [SerializeField] private TextMeshProUGUI _statusText;

    [Header("설정")]
    [SerializeField] private float _hideDelay = 2f; // 클리어 후 사라지기 전 대기 시간

    private WaveSpawnManager _manager;
    private bool _isClearingStarted = false; // 종료 로직 중복 실행 방지

    // 리플렉션 필드 정보
    private FieldInfo _currentWaveField;
    private FieldInfo _totalWaveCountField;
    private FieldInfo _aliveMonstersField;
    private FieldInfo _isRunningField;

    private void Start()
    {
        _manager = Object.FindAnyObjectByType<WaveSpawnManager>();

        if (_manager == null)
        {
            enabled = false;
            return;
        }
        // 리플렉션 초기화 코드 전부 삭제 완료!
    }

    private void Update()
    {
        if (_manager == null || _isClearingStarted) return;

        // 데이터 읽기
        int currentWave = _manager.CurrentWave;
        int totalWave = _manager.TotalWaveCount;
        bool isRunning = _manager.IsRunningWaveLoop;
        int monsterCount = _manager.AliveMonsterCount;

        // 모든 웨이브 종료 체크
        if (!isRunning && currentWave > totalWave)
        {
            StartEndSequence(totalWave);
            return;
        }

        // 일반 UI 업데이트
        if (_waveText != null)
        {
            int displayWave = Mathf.Min(currentWave, totalWave);
            _waveText.text = $"WAVE {displayWave} / {totalWave}";
        }

        if (_statusText != null)
        {
            _statusText.text = monsterCount > 0 ? $"ENEMY: {monsterCount}" : "Ready...";
        }
    }

    private void StartEndSequence(int totalWave)
    {
        _isClearingStarted = true;

        // 최종 상태 표시
        if (_waveText != null) _waveText.text = $"WAVE {totalWave} / {totalWave}";
        if (_statusText != null) _statusText.text = "<color=yellow>CLEAR</color>"; 

        // hideDelay(2초) 후에 UI 오브젝트를 비활성화
        Invoke(nameof(HideUI), _hideDelay);
    }

    private void HideUI()
    {
        // 여기서는 이 스크립트가 붙은 오브젝트 자체를 비활성화
        this.gameObject.SetActive(false);
        Debug.Log("Wave UI가 종료되어 사라졌습니다.");
    }
}